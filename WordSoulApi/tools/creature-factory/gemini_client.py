"""Gemini API client wrapper using the official google-genai SDK."""

from __future__ import annotations

from io import BytesIO
import json
from pathlib import Path
import re
from typing import Any, Callable, Dict, List, Optional, Tuple

from PIL import Image

from prompts import VALID_PET_TYPES, VALID_RARITIES, build_data_prompt

DEFAULT_TEXT_MODEL = "gemini-4-hydrogen"
DEFAULT_IMAGE_MODEL = "gemini-nano-banana-2.1"

ASPECT_RATIO_FALLBACKS: Dict[str, List[str]] = {
    "3:1": ["3:1", "21:9", "16:9"],
    "21:9": ["21:9", "16:9"],
    "16:9": ["16:9"],
    "1:1": ["1:1"],
}


def strip_json_fences(raw_text: str) -> str:
    cleaned = raw_text.strip()
    fence_match = re.search(r"```(?:json)?\s*([\s\S]*?)```", cleaned, flags=re.IGNORECASE)
    if fence_match:
        return fence_match.group(1).strip()
    return cleaned


def _normalize_enum(value: Any, allowed: Tuple[str, ...], default: Optional[str]) -> Optional[str]:
    if value is None:
        return default
    raw = str(value).strip()
    if not raw or raw.lower() in {"none", "null"}:
        return default
    lookup = {item.lower(): item for item in allowed}
    if raw.lower() in lookup:
        return lookup[raw.lower()]
    return default


def _truncate_cleanly(text: str, max_len: int) -> str:
    cleaned = re.sub(r"\s+", " ", text).strip()
    if len(cleaned) <= max_len:
        return cleaned
    cut = cleaned[: max_len - 1].rsplit(" ", 1)[0].rstrip(" ,;:-")
    if not cut:
        cut = cleaned[: max_len - 1]
    return cut + "…"


def normalize_creature_line(raw_items: Any) -> List[Dict[str, Any]]:
    if isinstance(raw_items, dict):
        for key in ("creatures", "pets", "items", "line"):
            if isinstance(raw_items.get(key), list):
                raw_items = raw_items[key]
                break

    if not isinstance(raw_items, list) or len(raw_items) == 0:
        raise ValueError("Gemini output must be a non-empty JSON array of creatures.")

    normalized: List[Dict[str, Any]] = []
    default_levels = [1, 12, 24]

    for idx, entry in enumerate(raw_items[:3]):
        if not isinstance(entry, dict):
            raise ValueError(f"Creature item at index {idx} must be a JSON object.")

        name = _truncate_cleanly(str(entry.get("Name") or entry.get("name") or f"Creature{idx + 1}"), 100)
        description = _truncate_cleanly(
            str(entry.get("Description") or entry.get("description") or f"An original {name} creature."),
            300,
        )
        rarity = _normalize_enum(entry.get("Rarity") or entry.get("rarity"), VALID_RARITIES, "Common") or "Common"
        pet_type = _normalize_enum(
            entry.get("PetType") or entry.get("Type") or entry.get("type"),
            VALID_PET_TYPES,
            "Hearth",
        ) or "Hearth"
        secondary = _normalize_enum(
            entry.get("SecondaryType") or entry.get("secondaryType"),
            VALID_PET_TYPES,
            None,
        )
        if secondary == pet_type:
            secondary = None

        base_form = entry.get("BaseForm") if "BaseForm" in entry else entry.get("baseForm")
        next_evo = entry.get("NextEvolution") if "NextEvolution" in entry else entry.get("nextEvolution")
        base_form_str = str(base_form).strip() if base_form is not None and str(base_form).strip().lower() not in {"", "none", "null"} else None
        next_evo_str = str(next_evo).strip() if next_evo is not None and str(next_evo).strip().lower() not in {"", "none", "null"} else None

        visuals_raw = entry.get("VisualInputs") or entry.get("visualInputs") or {}
        if not isinstance(visuals_raw, dict):
            visuals_raw = {}

        visuals = {
            "CONCEPT": str(visuals_raw.get("CONCEPT") or name).strip(),
            "STAGE_SCALE": str(visuals_raw.get("STAGE_SCALE") or f"Stage {idx + 1} creature proportions").strip(),
            "BODY_SHAPE": str(visuals_raw.get("BODY_SHAPE") or "Balanced charming body in three-quarter pose").strip(),
            "KEY_FEATURES": str(visuals_raw.get("KEY_FEATURES") or "Distinct silhouette and elemental motifs").strip(),
            "COLOR_PALETTE": str(visuals_raw.get("COLOR_PALETTE") or "Warm harmonious fantasy palette").strip(),
            "ELEMENT_VFX": (
                None
                if visuals_raw.get("ELEMENT_VFX") is None
                or str(visuals_raw.get("ELEMENT_VFX")).strip().lower() in {"", "none", "null"}
                else str(visuals_raw.get("ELEMENT_VFX")).strip()
            ),
            "PERSONALITY": str(visuals_raw.get("PERSONALITY") or "Friendly curious expression with minimalist dark dot eyes").strip(),
            "IDLE_ACTION": str(visuals_raw.get("IDLE_ACTION") or "Gentle rhythmic breathing bounce and soft tail sway").strip(),
        }

        req_level = entry.get("RequiredLevel") or entry.get("requiredLevel")
        if not isinstance(req_level, int) or req_level < 1:
            req_level = default_levels[idx] if idx < len(default_levels) else (idx + 1) * 10

        normalized.append(
            {
                "Name": name,
                "Description": description,
                "Rarity": rarity,
                "PetType": pet_type,
                "SecondaryType": secondary,
                "BaseForm": base_form_str,
                "NextEvolution": next_evo_str,
                "RequiredLevel": req_level,
                "VisualInputs": visuals,
            }
        )

    # Guarantee WordSoul PetCatalogIntegrityPolicy:
    # Stage 1 is always root (BaseForm = None); every subsequent stage MUST point BaseForm to Stage 1 root!
    stage1_name = normalized[0]["Name"]
    for idx, item in enumerate(normalized):
        if idx == 0:
            item["BaseForm"] = None
        else:
            item["BaseForm"] = stage1_name

        if idx < len(normalized) - 1:
            item["NextEvolution"] = normalized[idx + 1]["Name"]
        else:
            item["NextEvolution"] = None

    return normalized


class GeminiCreatureClient:
    def __init__(
        self,
        api_key: str,
        text_model: str = DEFAULT_TEXT_MODEL,
        image_model: str = DEFAULT_IMAGE_MODEL,
        log_fn: Optional[Callable[[str], None]] = None,
    ) -> None:
        if not api_key or not api_key.strip():
            raise ValueError("GEMINI_API_KEY is missing. Set it in tools/creature-factory/.env or pass via UI.")
        try:
            from google import genai
            from google.genai import types
        except ImportError as exc:
            raise RuntimeError(
                "google-genai is not installed. Run: pip install -r WordSoulApi/tools/creature-factory/requirements.txt"
            ) from exc

        self._genai = genai
        self._types = types
        self._client = genai.Client(api_key=api_key.strip())
        self.text_model = (text_model or DEFAULT_TEXT_MODEL).strip()
        self.image_model = (image_model or DEFAULT_IMAGE_MODEL).strip()
        self._log = log_fn or (lambda _msg: None)

    def generate_creature_line(
        self,
        request_text: str,
        data_prompt_override: Optional[str] = None,
        *,
        preferred_type: Optional[str] = None,
        stage_count: int = 3,
        existing_names: Optional[List[str]] = None,
        evolution_arc: Optional[str] = None,
    ) -> List[Dict[str, Any]]:
        prompt = build_data_prompt(
            request_text,
            data_prompt_override,
            preferred_type=preferred_type,
            stage_count=stage_count,
            existing_names=existing_names,
            evolution_arc=evolution_arc,
        )
        self._log(f"Calling Gemini text model '{self.text_model}' to design creature line...")
        response = self._client.models.generate_content(
            model=self.text_model,
            contents=prompt,
            config=self._types.GenerateContentConfig(
                response_mime_type="application/json",
                temperature=0.8,
            ),
        )
        raw_text = getattr(response, "text", None) or ""
        if not raw_text.strip():
            raise RuntimeError("Gemini text model returned an empty response.")

        parsed = json.loads(strip_json_fences(raw_text))
        return normalize_creature_line(parsed)

    def generate_image(
        self,
        prompt: str,
        aspect_ratio: str = "1:1",
        reference_image_path: Optional[Path] = None,
        reference_image_paths: Optional[List[Path]] = None,
        output_path: Optional[Path] = None,
        max_ref_dim: int = 512,
    ) -> Tuple[bytes, str]:
        ref_list: List[Path] = []
        if reference_image_paths:
            ref_list.extend(p for p in reference_image_paths if p is not None and p.exists())
        elif reference_image_path is not None and reference_image_path.exists():
            ref_list.append(reference_image_path)

        candidates = ASPECT_RATIO_FALLBACKS.get(aspect_ratio, [aspect_ratio, "16:9", "1:1"])
        last_error: Optional[Exception] = None

        for idx, ratio in enumerate(candidates):
            try:
                if idx > 0:
                    self._log(f"Retrying image generation with fallback aspect ratio '{ratio}'...")
                image_bytes = self._generate_image_once(
                    prompt=prompt,
                    aspect_ratio=ratio,
                    reference_image_paths=ref_list,
                    max_ref_dim=max_ref_dim,
                )
                if output_path is not None:
                    output_path.parent.mkdir(parents=True, exist_ok=True)
                    output_path.write_bytes(image_bytes)
                return image_bytes, ratio
            except Exception as exc:
                last_error = exc
                msg = str(exc).lower()
                if idx < len(candidates) - 1 and ("aspect" in msg or "invalid_argument" in msg or "400" in msg):
                    self._log(f"Aspect ratio '{ratio}' rejected by '{self.image_model}': {exc}")
                    continue
                raise

        raise RuntimeError(f"Failed to generate image after fallbacks: {last_error}")

    @staticmethod
    def _load_compact_reference(path: Path, max_dim: int = 512) -> Image.Image:
        with Image.open(path) as src:
            rgba = src.convert("RGBA")
            # Flatten onto pure white so transparent PNGs never turn black in model preprocessing
            bg = Image.new("RGBA", rgba.size, (255, 255, 255, 255))
            bg.paste(rgba, (0, 0), rgba)
            rgb = bg.convert("RGB")
            if max(rgb.width, rgb.height) > max_dim:
                rgb.thumbnail((max_dim, max_dim), Image.Resampling.LANCZOS)
            return rgb

    def _generate_image_once(
        self,
        prompt: str,
        aspect_ratio: str,
        reference_image_paths: List[Path],
        max_ref_dim: int = 512,
    ) -> bytes:
        contents: List[Any] = []
        opened_refs: List[Image.Image] = []
        try:
            for ref_path in reference_image_paths:
                compact = self._load_compact_reference(ref_path, max_dim=max_ref_dim)
                opened_refs.append(compact)
                contents.append(compact)
            contents.append(prompt)

            image_config = None
            if hasattr(self._types, "ImageConfig"):
                image_config = self._types.ImageConfig(aspect_ratio=aspect_ratio)

            config_kwargs: Dict[str, Any] = {
                "response_modalities": ["IMAGE"],
            }
            if image_config is not None:
                config_kwargs["image_config"] = image_config

            response = self._client.models.generate_content(
                model=self.image_model,
                contents=contents,
                config=self._types.GenerateContentConfig(**config_kwargs),
            )
        finally:
            for ref_img in opened_refs:
                ref_img.close()

        image_bytes = self._extract_image_bytes(response)
        if not image_bytes:
            raise RuntimeError(f"Gemini image model '{self.image_model}' returned no image data.")
        return image_bytes

    @staticmethod
    def _extract_image_bytes(response: Any) -> Optional[bytes]:
        # Standard google-genai response.candidates[0].content.parts
        candidates = getattr(response, "candidates", None) or []
        for candidate in candidates:
            content = getattr(candidate, "content", None)
            parts = getattr(content, "parts", None) or []
            for part in parts:
                inline = getattr(part, "inline_data", None)
                if inline is not None and getattr(inline, "data", None):
                    data = inline.data
                    if isinstance(data, (bytes, bytearray)):
                        return bytes(data)
                    if isinstance(data, str):
                        import base64

                        return base64.b64decode(data)

        # Fallback: response.parts directly on newer google-genai helpers
        parts = getattr(response, "parts", None) or []
        for part in parts:
            inline = getattr(part, "inline_data", None)
            if inline is not None and getattr(inline, "data", None):
                data = inline.data
                if isinstance(data, (bytes, bytearray)):
                    return bytes(data)
            if hasattr(part, "as_image"):
                try:
                    pil_img = part.as_image()
                    buf = BytesIO()
                    pil_img.save(buf, format="PNG")
                    return buf.getvalue()
                except Exception:
                    pass
        return None
