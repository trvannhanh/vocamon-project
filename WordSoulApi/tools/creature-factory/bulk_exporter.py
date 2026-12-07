"""Transforms a Creature Factory manifest into a WordSoul POST /api/pets/bulk-import JSON array."""

from __future__ import annotations

import json
from pathlib import Path
import re
from typing import Any, Dict, List, Optional


def _slug(value: str) -> str:
    return re.sub(r"[^a-z0-9]+", "-", value.strip().lower()).strip("-") or "pet"


def build_bulk_import_payload(
    manifest: Dict[str, Any],
    *,
    default_license: str = "WORDSOUL_AI_GEMINI",
    default_attribution: str = "WordSoul Creature Factory (Gemini)",
    default_source: str = "CREATURE_FACTORY_AI",
) -> List[Dict[str, Any]]:
    creatures: List[Dict[str, Any]] = manifest.get("creatures") or []
    assets_by_stage: Dict[str, Any] = manifest.get("assets") or {}
    settings: Dict[str, Any] = manifest.get("settings") or {}

    sprite_frame_count = int(settings.get("spriteFrameCount") or 6)
    sprite_frame_size = int(settings.get("spriteFrameSize") or 128)
    sprite_fps = float(settings.get("spriteFps") or 6.0)

    # First pass: compute deterministic tempKey for every creature in the line
    name_to_temp_key: Dict[str, str] = {}
    temp_keys: List[str] = []
    for idx, creature in enumerate(creatures):
        name = str(creature.get("Name") or f"Creature {idx + 1}").strip()
        tk = f"{_slug(name)}-s{idx + 1}"
        temp_keys.append(tk)
        name_to_temp_key[name.lower()] = tk

    default_levels = [1, 12, 24]
    rows: List[Dict[str, Any]] = []

    for idx, creature in enumerate(creatures):
        name = str(creature.get("Name") or f"Creature {idx + 1}").strip()
        description = str(creature.get("Description") or "").strip()
        rarity = str(creature.get("Rarity") or "Common").strip()
        pet_type = str(creature.get("PetType") or "Hearth").strip()
        secondary_type = creature.get("SecondaryType")
        if secondary_type is not None:
            secondary_type = str(secondary_type).strip() or None

        base_form_name = creature.get("BaseForm")
        next_evo_name = creature.get("NextEvolution")

        base_form_key: Optional[str] = None
        if base_form_name:
            base_form_key = name_to_temp_key.get(str(base_form_name).strip().lower())
            if base_form_key == temp_keys[idx]:
                base_form_key = None

        next_evo_key: Optional[str] = None
        if next_evo_name:
            next_evo_key = name_to_temp_key.get(str(next_evo_name).strip().lower())
            if next_evo_key == temp_keys[idx]:
                next_evo_key = None

        req_level = creature.get("RequiredLevel")
        if not isinstance(req_level, int) or req_level < 1:
            req_level = default_levels[idx] if idx < len(default_levels) else (idx + 1) * 10

        stage_assets = assets_by_stage.get(str(idx)) or {}
        full_info = stage_assets.get("full") or {}
        portrait_info = stage_assets.get("portrait") or {}
        sprite_info = stage_assets.get("sprite") or {}

        image_url = full_info.get("cloudinaryUrl") or "/assets/pet-default.svg"
        avatar_url = portrait_info.get("cloudinaryUrl")
        idle_url = sprite_info.get("cloudinaryUrl")

        row: Dict[str, Any] = {
            "tempKey": temp_keys[idx],
            "name": name,
            "description": description,
            "rarity": rarity,
            "type": pet_type,
            "secondaryType": secondary_type,
            "requiredLevel": req_level,
            "order": creature.get("Order"),
            "isActive": True,
            "baseFormKey": base_form_key,
            "nextEvolutionKey": next_evo_key,
            "imageUrl": image_url,
            "imageSource": default_source,
            "imageLicense": default_license,
            "imageAttribution": default_attribution,
            "imageRightsCleared": True,
        }

        if avatar_url:
            row["avatarUrl"] = avatar_url

        if idle_url:
            row["idleSpriteUrl"] = idle_url
            row["idleSpriteFrameCount"] = int(sprite_info.get("frameCount") or sprite_frame_count)
            row["idleSpriteFrameWidth"] = int(sprite_info.get("frameWidth") or sprite_frame_size)
            row["idleSpriteFrameHeight"] = int(sprite_info.get("frameHeight") or sprite_frame_size)
            row["idleSpriteFps"] = float(sprite_info.get("fps") or sprite_fps)

        rows.append(row)

    return rows


def write_bulk_import_json(manifest: Dict[str, Any], output_path: Path) -> List[Dict[str, Any]]:
    payload = build_bulk_import_payload(manifest)
    output_path.parent.mkdir(parents=True, exist_ok=True)
    output_path.write_text(json.dumps(payload, ensure_ascii=False, indent=2), encoding="utf-8")
    return payload
