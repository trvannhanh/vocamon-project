"""Core orchestration pipeline for the WordSoul Creature Factory."""

from __future__ import annotations

from datetime import datetime, timezone
import importlib.util
import json
import os
from pathlib import Path
import re
import sys
from typing import Any, Dict, List, Optional

from bulk_exporter import write_bulk_import_json
from cloudinary_uploader import CloudinaryAssetUploader, sanitize_slug
from gemini_client import DEFAULT_IMAGE_MODEL, DEFAULT_TEXT_MODEL, GeminiCreatureClient, normalize_creature_line
from image_processing import (
    crop_upper_head_reference,
    normalize_sprite_grid_2x2_to_pingpong_6x1,
    normalize_sprite_sheet_6x1,
    normalize_square_asset,
    remove_background_image,
    sha256_file,
)
from prompts import (
    build_full_image_prompt,
    build_portrait_image_prompt,
    build_sprite_sheet_prompt,
    get_default_templates,
)

FACTORY_ROOT = Path(__file__).resolve().parent
OUTPUTS_DIR = FACTORY_ROOT / "outputs"
STYLE_REFS_DIR = FACTORY_ROOT / "style_refs"
FULL_STYLE_BOARD = STYLE_REFS_DIR / "full_style_board.png"
PORTRAIT_STYLE_BOARD = STYLE_REFS_DIR / "portrait_style_board.png"


def utc_now_iso() -> str:
    return datetime.now(timezone.utc).isoformat()


def emit_event(event: str, **payload: Any) -> None:
    record = {"event": event, "timestamp": utc_now_iso(), **payload}
    sys.stdout.write(json.dumps(record, ensure_ascii=False) + "\n")
    sys.stdout.flush()


def load_env_file() -> None:
    env_path = FACTORY_ROOT / ".env"
    if not env_path.exists():
        return
    try:
        from dotenv import load_dotenv

        load_dotenv(env_path, override=False)
    except ImportError:
        # Minimal parser fallback when python-dotenv is not installed yet
        for raw_line in env_path.read_text(encoding="utf-8").splitlines():
            line = raw_line.strip()
            if not line or line.startswith("#") or "=" not in line:
                continue
            k, v = line.split("=", 1)
            k = k.strip()
            v = v.strip().strip('"').strip("'")
            if k and k not in os.environ:
                os.environ[k] = v


def _module_available(module_name: str) -> bool:
    try:
        return importlib.util.find_spec(module_name) is not None
    except ModuleNotFoundError:
        return False


def check_environment() -> Dict[str, Any]:
    load_env_file()
    packages = {
        "google-genai": _module_available("google.genai"),
        "pillow": _module_available("PIL"),
        "rembg": _module_available("rembg"),
        "onnxruntime": _module_available("onnxruntime"),
        "cloudinary": _module_available("cloudinary"),
        "python-dotenv": _module_available("dotenv"),
    }
    env_keys = {
        "GEMINI_API_KEY": bool(os.environ.get("GEMINI_API_KEY", "").strip()),
        "CLOUDINARY_CLOUD_NAME": bool(os.environ.get("CLOUDINARY_CLOUD_NAME", "").strip()),
        "CLOUDINARY_API_KEY": bool(os.environ.get("CLOUDINARY_API_KEY", "").strip()),
        "CLOUDINARY_API_SECRET": bool(os.environ.get("CLOUDINARY_API_SECRET", "").strip()),
    }
    return {
        "pythonVersion": sys.version.split()[0],
        "pythonExecutable": sys.executable,
        "packages": packages,
        "allPackagesReady": all(packages.values()),
        "env": env_keys,
        "geminiReady": packages["google-genai"] and env_keys["GEMINI_API_KEY"],
        "cloudinaryReady": packages["cloudinary"]
        and env_keys["CLOUDINARY_CLOUD_NAME"]
        and env_keys["CLOUDINARY_API_KEY"]
        and env_keys["CLOUDINARY_API_SECRET"],
        "rembgReady": packages["rembg"] and packages["onnxruntime"],
        "styleRefsReady": FULL_STYLE_BOARD.exists() and PORTRAIT_STYLE_BOARD.exists(),
        "defaults": {
            "textModel": os.environ.get("GEMINI_TEXT_MODEL", DEFAULT_TEXT_MODEL).strip() or DEFAULT_TEXT_MODEL,
            "imageModel": os.environ.get("GEMINI_IMAGE_MODEL", DEFAULT_IMAGE_MODEL).strip() or DEFAULT_IMAGE_MODEL,
            "cloudinaryFolder": os.environ.get("CLOUDINARY_FOLDER", "pets/factory").strip() or "pets/factory",
            "useStyleRefs": FULL_STYLE_BOARD.exists(),
            "useEvolutionChainRef": True,
            "spriteMode": "pingpong_2x2",
            "spriteAspectRatio": "21:9",
            "spriteFrameSize": 128,
            "spriteFrameCount": 6,
            "spriteFps": 6,
            "fullImageSize": 512,
            "portraitImageSize": 256,
        },
        "defaultTemplates": get_default_templates(),
    }


def make_run_id(request_text: str) -> str:
    stamp = datetime.now(timezone.utc).strftime("%Y%m%d-%H%M%S")
    slug = re.sub(r"[^a-z0-9]+", "-", request_text.strip().lower()).strip("-")[:24] or "line"
    return f"{stamp}-{slug}"


def run_dir_for(run_id: str) -> Path:
    if not re.fullmatch(r"[A-Za-z0-9_-]+", run_id):
        raise ValueError(f"Invalid runId '{run_id}'.")
    return OUTPUTS_DIR / run_id


def manifest_path_for(run_id: str) -> Path:
    return run_dir_for(run_id) / "manifest.json"


def load_manifest(run_id: str) -> Dict[str, Any]:
    path = manifest_path_for(run_id)
    if not path.exists():
        raise FileNotFoundError(f"Run '{run_id}' does not exist.")
    return json.loads(path.read_text(encoding="utf-8"))


def save_manifest(run_id: str, manifest: Dict[str, Any]) -> None:
    manifest["updatedAtUtc"] = utc_now_iso()
    path = manifest_path_for(run_id)
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")


def _rel_path(run_dir: Path, file_path: Path) -> str:
    return file_path.relative_to(run_dir).as_posix()


def step_generate_data(
    *,
    request_text: str = "",
    run_id: Optional[str] = None,
    settings: Optional[Dict[str, Any]] = None,
    templates: Optional[Dict[str, str]] = None,
    gemini_api_key: Optional[str] = None,
) -> Dict[str, Any]:
    load_env_file()
    eff_settings = {
        "textModel": os.environ.get("GEMINI_TEXT_MODEL", DEFAULT_TEXT_MODEL),
        "imageModel": os.environ.get("GEMINI_IMAGE_MODEL", DEFAULT_IMAGE_MODEL),
        "preferredType": None,
        "stageCount": 3,
        "useStyleRefs": FULL_STYLE_BOARD.exists(),
        "useEvolutionChainRef": True,
        "spriteMode": "pingpong_2x2",
        "spriteAspectRatio": "21:9",
        "spriteFrameCount": 6,
        "spriteFrameSize": 128,
        "spriteFps": 6,
        "fullImageSize": 512,
        "portraitImageSize": 256,
        "useRembg": True,
        "uploadToCloudinary": True,
        "cloudinaryFolder": os.environ.get("CLOUDINARY_FOLDER", "pets/factory"),
        **(settings or {}),
    }

    cleaned_request = (request_text or "").strip()
    preferred_type = eff_settings.get("preferredType")
    evolution_arc = eff_settings.get("evolutionArc")
    stage_count = int(eff_settings.get("stageCount") or 3)
    existing_names = eff_settings.get("existingNames") or []
    display_request = cleaned_request or (
        f"[Auto-Ideate · {stage_count} stages"
        + (f" · {preferred_type}]" if preferred_type else "]")
    )

    slug_seed = cleaned_request or f"auto-{preferred_type or 'random'}"
    resolved_run_id = run_id or make_run_id(slug_seed)
    rdir = run_dir_for(resolved_run_id)
    rdir.mkdir(parents=True, exist_ok=True)

    # Keep manifest compact (do not dump hundreds of existingNames into manifest.json)
    manifest_settings = {k: v for k, v in eff_settings.items() if k != "existingNames"}

    manifest: Dict[str, Any] = {
        "runId": resolved_run_id,
        "status": "generating_data",
        "requestText": display_request,
        "autoIdeate": not bool(cleaned_request),
        "createdAtUtc": utc_now_iso(),
        "updatedAtUtc": utc_now_iso(),
        "settings": manifest_settings,
        "templates": templates or {},
        "creatures": [],
        "assets": {},
        "bulkImportFile": None,
        "error": None,
    }
    save_manifest(resolved_run_id, manifest)
    emit_event(
        "progress",
        runId=resolved_run_id,
        stage="data",
        percent=10,
        message=(
            "Auto-ideating a brand-new creature line via Gemini..."
            if not cleaned_request
            else "Generating creature evolution line JSON via Gemini..."
        ),
    )

    api_key = (gemini_api_key or os.environ.get("GEMINI_API_KEY", "")).strip()
    client = GeminiCreatureClient(
        api_key=api_key,
        text_model=str(eff_settings["textModel"]),
        image_model=str(eff_settings["imageModel"]),
        log_fn=lambda msg: emit_event("log", runId=resolved_run_id, message=msg),
    )

    try:
        creatures = client.generate_creature_line(
            request_text=cleaned_request,
            data_prompt_override=(templates or {}).get("dataPrompt"),
            preferred_type=str(preferred_type).strip() if preferred_type else None,
            stage_count=stage_count,
            existing_names=[str(n) for n in existing_names] if isinstance(existing_names, list) else None,
            evolution_arc=str(evolution_arc).strip() if evolution_arc else None,
        )
        manifest["creatures"] = creatures
        manifest["status"] = "data_ready"
        (rdir / "creatures.json").write_text(json.dumps(creatures, ensure_ascii=False, indent=2), encoding="utf-8")
        save_manifest(resolved_run_id, manifest)
        emit_event(
            "progress",
            runId=resolved_run_id,
            stage="data",
            percent=100,
            message=f"Generated {len(creatures)} creature stage(s): {', '.join(c['Name'] for c in creatures)}",
        )
        return manifest
    except Exception as exc:
        manifest["status"] = "failed"
        manifest["error"] = str(exc)
        save_manifest(resolved_run_id, manifest)
        raise


def step_generate_assets(
    *,
    run_id: str,
    stage_index: Optional[int] = None,
    asset_type: str = "all",
    settings_override: Optional[Dict[str, Any]] = None,
    templates_override: Optional[Dict[str, str]] = None,
    gemini_api_key: Optional[str] = None,
) -> Dict[str, Any]:
    load_env_file()
    manifest = load_manifest(run_id)
    rdir = run_dir_for(run_id)

    if settings_override:
        manifest["settings"] = {**(manifest.get("settings") or {}), **settings_override}
    if templates_override:
        manifest["templates"] = {**(manifest.get("templates") or {}), **templates_override}

    creatures = normalize_creature_line(manifest.get("creatures") or [])
    manifest["creatures"] = creatures
    settings = manifest["settings"]
    templates = manifest.get("templates") or {}

    use_rembg = bool(settings.get("useRembg", True))
    use_style_refs = bool(settings.get("useStyleRefs", True))
    use_evo_chain_ref = bool(settings.get("useEvolutionChainRef", True))
    sprite_mode = str(settings.get("spriteMode") or "pingpong_2x2")
    full_size = int(settings.get("fullImageSize") or 512)
    portrait_size = int(settings.get("portraitImageSize") or 256)
    sprite_ratio = str(settings.get("spriteAspectRatio") or "21:9")
    sprite_frames = int(settings.get("spriteFrameCount") or 6)
    sprite_size = int(settings.get("spriteFrameSize") or 128)
    sprite_fps = float(settings.get("spriteFps") or 6.0)

    api_key = (gemini_api_key or os.environ.get("GEMINI_API_KEY", "")).strip()
    client = GeminiCreatureClient(
        api_key=api_key,
        text_model=str(settings.get("textModel") or DEFAULT_TEXT_MODEL),
        image_model=str(settings.get("imageModel") or DEFAULT_IMAGE_MODEL),
        log_fn=lambda msg: emit_event("log", runId=run_id, message=msg),
    )

    indices = [stage_index] if stage_index is not None else list(range(len(creatures)))
    valid_types = ("full", "portrait", "sprite") if asset_type == "all" else (asset_type,)

    manifest["status"] = "generating_assets"
    manifest["error"] = None
    save_manifest(run_id, manifest)

    total_tasks = len(indices) * len(valid_types)
    completed = 0

    try:
        for idx in indices:
            if idx < 0 or idx >= len(creatures):
                raise IndexError(f"Stage index {idx} out of range (0..{len(creatures) - 1}).")

            creature = creatures[idx]
            name = creature["Name"]
            c_slug = sanitize_slug(name)
            stage_key = str(idx)
            stage_dir = rdir / f"stage_{idx + 1}_{c_slug}"
            raw_dir = stage_dir / "raw"
            clean_dir = stage_dir / "transparent"
            raw_dir.mkdir(parents=True, exist_ok=True)
            clean_dir.mkdir(parents=True, exist_ok=True)

            stage_assets = manifest.setdefault("assets", {}).setdefault(stage_key, {})

            # 1. FULL BODY (1:1, optional Style Board + Previous Stage Evolution Ref)
            if "full" in valid_types:
                full_refs: List[Path] = []
                has_style_ref = False
                has_evo_ref = False
                prev_stage_name: Optional[str] = None

                if use_style_refs and FULL_STYLE_BOARD.exists():
                    full_refs.append(FULL_STYLE_BOARD)
                    has_style_ref = True

                if use_evo_chain_ref and idx > 0:
                    prev_assets = (manifest.get("assets") or {}).get(str(idx - 1)) or {}
                    prev_full_rel = (prev_assets.get("full") or {}).get("transparentFile") or (prev_assets.get("full") or {}).get("rawFile")
                    if prev_full_rel and (rdir / prev_full_rel).exists():
                        full_refs.append(rdir / prev_full_rel)
                        has_evo_ref = True
                        prev_stage_name = creatures[idx - 1]["Name"]

                ref_note = (
                    f" ({len(full_refs)} ref: "
                    + " + ".join(
                        (["style board"] if has_style_ref else [])
                        + ([f"evo from {prev_stage_name}"] if has_evo_ref else [])
                    )
                    + ")"
                    if full_refs
                    else ""
                )
                emit_event("progress", runId=run_id, stage="assets", percent=int(completed * 100 / max(1, total_tasks)), message=f"[Stage {idx + 1}: {name}] Generating Full Body (1:1){ref_note}...")
                full_prompt = build_full_image_prompt(
                    creature,
                    templates.get("fullPrompt"),
                    has_style_ref=has_style_ref,
                    has_evolution_ref=has_evo_ref,
                    prev_stage_name=prev_stage_name,
                )
                raw_full = raw_dir / f"{c_slug}_full_raw.png"
                nobg_full = clean_dir / f"{c_slug}_full_nobg.png"
                final_full = clean_dir / f"{c_slug}_base.png"

                _, used_ratio = client.generate_image(
                    full_prompt,
                    aspect_ratio="1:1",
                    reference_image_paths=full_refs if full_refs else None,
                    output_path=raw_full,
                )
                emit_event("log", runId=run_id, message=f"[{name}] Removing background & despeckling Full Body ({'rembg' if use_rembg else 'flood-fill'})...")
                remove_background_image(raw_full, nobg_full, use_rembg=use_rembg)
                w, h = normalize_square_asset(nobg_full, final_full, target_size=full_size, anchor="bottom")

                stage_assets["full"] = {
                    **(stage_assets.get("full") or {}),
                    "prompt": full_prompt,
                    "aspectRatio": used_ratio,
                    "refCount": len(full_refs),
                    "rawFile": _rel_path(rdir, raw_full),
                    "transparentFile": _rel_path(rdir, final_full),
                    "width": w,
                    "height": h,
                    "sha256": sha256_file(final_full),
                    "cloudinaryUrl": None,
                    "updatedAtUtc": utc_now_iso(),
                }
                completed += 1
                save_manifest(run_id, manifest)

            # Resolve Full Body reference path for Portrait & Sprite Sheet
            full_ref_rel = (stage_assets.get("full") or {}).get("transparentFile") or (stage_assets.get("full") or {}).get("rawFile")
            full_ref_path = (rdir / full_ref_rel) if full_ref_rel else None
            if ("portrait" in valid_types or "sprite" in valid_types) and (full_ref_path is None or not full_ref_path.exists()):
                raise RuntimeError(f"Full body reference image is required before generating Portrait/Sprite for Stage {idx + 1} ({name}).")

            # 2. PORTRAIT / UI ICON (1:1, ref = Pre-cropped Head Region + single 1:1 Portrait Style Ref)
            if "portrait" in valid_types:
                head_crop_ref = raw_dir / f"{c_slug}_head_crop_ref.png"
                crop_upper_head_reference(full_ref_path, head_crop_ref, top_fraction=0.56)  # type: ignore[arg-type]

                portrait_refs: List[Path] = [head_crop_ref]
                has_portrait_style = False
                if use_style_refs and PORTRAIT_STYLE_BOARD.exists():
                    portrait_refs.append(PORTRAIT_STYLE_BOARD)
                    has_portrait_style = True

                emit_event("progress", runId=run_id, stage="assets", percent=int(completed * 100 / max(1, total_tasks)), message=f"[Stage {idx + 1}: {name}] Generating Portrait / UI Icon (head-crop ref + {'1:1 style icon' if has_portrait_style else 'no style ref'})...")
                portrait_prompt = build_portrait_image_prompt(
                    creature,
                    templates.get("portraitPrompt"),
                    has_style_ref=has_portrait_style,
                )
                raw_portrait = raw_dir / f"{c_slug}_portrait_raw.png"
                nobg_portrait = clean_dir / f"{c_slug}_portrait_nobg.png"
                final_portrait = clean_dir / f"{c_slug}_avatar.png"

                _, used_ratio = client.generate_image(
                    portrait_prompt,
                    aspect_ratio="1:1",
                    reference_image_paths=portrait_refs,
                    output_path=raw_portrait,
                )
                emit_event("log", runId=run_id, message=f"[{name}] Removing background & despeckling Portrait...")
                remove_background_image(raw_portrait, nobg_portrait, use_rembg=use_rembg)
                w, h = normalize_square_asset(nobg_portrait, final_portrait, target_size=portrait_size, anchor="center")

                stage_assets["portrait"] = {
                    **(stage_assets.get("portrait") or {}),
                    "prompt": portrait_prompt,
                    "aspectRatio": used_ratio,
                    "rawFile": _rel_path(rdir, raw_portrait),
                    "transparentFile": _rel_path(rdir, final_portrait),
                    "width": w,
                    "height": h,
                    "sha256": sha256_file(final_portrait),
                    "cloudinaryUrl": None,
                    "updatedAtUtc": utc_now_iso(),
                }
                completed += 1
                save_manifest(run_id, manifest)

            # 3. IDLE SPRITE SHEET (2x2 Grid -> 6-Frame Ping-Pong OR 6-Frame Horizontal, ref = Stage Full only)
            if "sprite" in valid_types:
                is_pingpong = sprite_mode != "horizontal_6"
                req_ratio = "1:1" if is_pingpong else sprite_ratio
                sprite_tpl_override = templates.get("spritePrompt") if is_pingpong else templates.get("spriteHorizontalPrompt")
                emit_event(
                    "progress",
                    runId=run_id,
                    stage="assets",
                    percent=int(completed * 100 / max(1, total_tasks)),
                    message=(
                        f"[Stage {idx + 1}: {name}] Generating 2x2 Grid Sprite (1:1 -> 6-frame Ping-Pong)..."
                        if is_pingpong
                        else f"[Stage {idx + 1}: {name}] Generating 6-Frame Horizontal Sprite Sheet ({req_ratio})..."
                    ),
                )
                sprite_prompt = build_sprite_sheet_prompt(
                    creature,
                    sprite_tpl_override,
                    sprite_mode="pingpong_2x2" if is_pingpong else "horizontal_6",
                )
                raw_sprite = raw_dir / f"{c_slug}_sprite_raw.png"
                nobg_sprite = clean_dir / f"{c_slug}_sprite_nobg.png"
                final_sprite = clean_dir / f"{c_slug}_idle_6x1.png"

                _, used_ratio = client.generate_image(
                    sprite_prompt,
                    aspect_ratio=req_ratio,
                    reference_image_paths=[full_ref_path],  # type: ignore[list-item]
                    output_path=raw_sprite,
                )
                emit_event("log", runId=run_id, message=f"[{name}] Removing background, despeckling & aligning Center-of-Mass into 6:1 strip...")
                remove_background_image(raw_sprite, nobg_sprite, use_rembg=use_rembg)
                if is_pingpong:
                    strip_w, strip_h, frames = normalize_sprite_grid_2x2_to_pingpong_6x1(
                        nobg_sprite,
                        final_sprite,
                        frame_size=sprite_size,
                    )
                else:
                    strip_w, strip_h, frames = normalize_sprite_sheet_6x1(
                        nobg_sprite,
                        final_sprite,
                        frame_count=sprite_frames,
                        frame_size=sprite_size,
                    )

                stage_assets["sprite"] = {
                    **(stage_assets.get("sprite") or {}),
                    "prompt": sprite_prompt,
                    "spriteMode": "pingpong_2x2" if is_pingpong else "horizontal_6",
                    "aspectRatio": used_ratio,
                    "rawFile": _rel_path(rdir, raw_sprite),
                    "transparentFile": _rel_path(rdir, final_sprite),
                    "width": strip_w,
                    "height": strip_h,
                    "frameCount": frames,
                    "frameWidth": sprite_size,
                    "frameHeight": sprite_size,
                    "fps": sprite_fps,
                    "sha256": sha256_file(final_sprite),
                    "cloudinaryUrl": None,
                    "updatedAtUtc": utc_now_iso(),
                }
                completed += 1
                save_manifest(run_id, manifest)

        manifest["status"] = "assets_ready"
        save_manifest(run_id, manifest)
        emit_event("progress", runId=run_id, stage="assets", percent=100, message="All requested transparent visual assets are ready.")
        return manifest
    except Exception as exc:
        manifest["status"] = "failed"
        manifest["error"] = str(exc)
        save_manifest(run_id, manifest)
        raise


def step_upload_and_export(
    *,
    run_id: str,
    skip_cloudinary: bool = False,
    cloudinary_cloud_name: Optional[str] = None,
    cloudinary_api_key: Optional[str] = None,
    cloudinary_api_secret: Optional[str] = None,
) -> Dict[str, Any]:
    load_env_file()
    manifest = load_manifest(run_id)
    rdir = run_dir_for(run_id)
    creatures = manifest.get("creatures") or []
    settings = manifest.get("settings") or {}
    assets_map = manifest.get("assets") or {}

    manifest["status"] = "uploading"
    manifest["error"] = None
    save_manifest(run_id, manifest)

    try:
        if not skip_cloudinary:
            uploader = CloudinaryAssetUploader(
                cloud_name=cloudinary_cloud_name or os.environ.get("CLOUDINARY_CLOUD_NAME", ""),
                api_key=cloudinary_api_key or os.environ.get("CLOUDINARY_API_KEY", ""),
                api_secret=cloudinary_api_secret or os.environ.get("CLOUDINARY_API_SECRET", ""),
                base_folder=str(settings.get("cloudinaryFolder") or os.environ.get("CLOUDINARY_FOLDER", "pets/factory")),
            )

            slot_pairs = [("full", "base"), ("portrait", "avatar"), ("sprite", "idle")]
            total = len(creatures) * len(slot_pairs)
            done = 0

            for idx, creature in enumerate(creatures):
                name = creature["Name"]
                c_slug = sanitize_slug(name)
                stage_assets = assets_map.get(str(idx)) or {}

                for key, suffix in slot_pairs:
                    asset = stage_assets.get(key)
                    if not asset or not asset.get("transparentFile"):
                        done += 1
                        continue
                    local_file = rdir / asset["transparentFile"]
                    if not local_file.exists():
                        done += 1
                        continue

                    emit_event(
                        "progress",
                        runId=run_id,
                        stage="upload",
                        percent=int(done * 100 / max(1, total)),
                        message=f"Uploading [{name}] {suffix} PNG to Cloudinary...",
                    )
                    uploaded = uploader.upload_png(
                        local_file,
                        run_slug=run_id,
                        creature_slug=c_slug,
                        slot_suffix=suffix,
                    )
                    asset["cloudinaryUrl"] = uploaded["url"]
                    asset["cloudinaryPublicId"] = uploaded["publicId"]
                    asset["sizeBytes"] = uploaded["bytes"]
                    asset["sha256"] = uploaded["sha256"]
                    done += 1
                    save_manifest(run_id, manifest)

        bulk_file = rdir / "bulk-import-pets.json"
        write_bulk_import_json(manifest, bulk_file)
        manifest["bulkImportFile"] = _rel_path(rdir, bulk_file)
        manifest["status"] = "completed"
        save_manifest(run_id, manifest)

        emit_event(
            "progress",
            runId=run_id,
            stage="upload",
            percent=100,
            message=f"Exported bulk import file: {bulk_file.name}",
            bulkImportFile=manifest["bulkImportFile"],
        )
        return manifest
    except Exception as exc:
        manifest["status"] = "failed"
        manifest["error"] = str(exc)
        save_manifest(run_id, manifest)
        raise
