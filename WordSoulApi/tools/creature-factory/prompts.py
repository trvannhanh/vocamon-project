"""Prompt templates and builders for the WordSoul Creature Factory pipeline."""

from __future__ import annotations

from typing import Any, Dict, Optional

VALID_PET_TYPES = (
    "Hearth",
    "Flora",
    "Tide",
    "Ember",
    "Gale",
    "Aether",
    "Forge",
    "Pulse",
    "Umbra",
    "Chrono",
)

VALID_RARITIES = (
    "Common",
    "Uncommon",
    "Rare",
    "Epic",
    "Legendary",
)

CREATURE_DATA_PROMPT_TEMPLATE = """You are a Lead Creature Designer and Game Data Architect for an original monster-taming RPG.
Your task is to design an original evolution line of virtual creatures (1 to 3 stages) and output ONLY a valid JSON array. Do NOT mention or copy any existing trademarked franchises.

### 1. ELEMENT SYSTEM (Choose 1 Primary `PetType`, and optionally 1 `SecondaryType` from this exact list):
- Hearth (0): Warmth, home, daily habits, comfort, cozy companionship.
- Flora (1): Forests, leaves, blossoms, herbs, ecology, natural flavors.
- Tide (2): Rivers, oceans, rain, flow of information, communication.
- Ember (3): Hearth-fire, energy, willpower, passion, competitive spirit.
- Gale (4): Wind, atmosphere, speed, travel, freedom.
- Aether (5): Intellect, science, academia, linguistics, logic, runes.
- Forge (6): Technology, clockwork, crafting, finance, mechanical discipline.
- Pulse (7): Art, rhythm, music, creativity, delicate emotion.
- Umbra (8): Mystery, shadows, hidden corners, riddles, illusions.
- Chrono (9): Time, ancient laws, apex trials, legends.

### 2. RARITY TIERS:
"Common", "Uncommon", "Rare", "Epic", "Legendary"

### 3. DESIGN RULES:
- Silhouettes must be bold, clean, and instantly readable.
- Maintain shared visual motifs across evolutions, scaling from Stage 1 (tiny/chibi) -> Stage 2 (agile/mid-sized) -> Stage 3 (large/imposing yet charming).
- Keep visual descriptions concrete and concise.
- IMPORTANT: Each creature's `Description` MUST be under 280 characters (hard database limit is 300 characters) and `Name` under 100 characters.

### 4. OUTPUT JSON SCHEMA:
[
  {
    "Name": "Original creative name",
    "Description": "2-3 sentences of engaging lore in Vietnamese describing its habitat, behavior, and element(s) (strictly <= 280 characters).",
    "Rarity": "Common | Uncommon | Rare | Epic | Legendary",
    "PetType": "Hearth | Flora | Tide | Ember | Gale | Aether | Forge | Pulse | Umbra | Chrono",
    "SecondaryType": "Optional string from the list above, or null",
    "BaseForm": "Name of Stage 1 creature (null if this IS Stage 1)",
    "NextEvolution": "Name of next stage creature (null if final stage)",
    "VisualInputs": {
      "CONCEPT": "Core species & archetype in English",
      "STAGE_SCALE": "Proportion guide matching evolution stage",
      "BODY_SHAPE": "Anatomy and dynamic neutral pose",
      "KEY_FEATURES": "3-4 distinct visual traits",
      "COLOR_PALETTE": "3-4 specific harmonious colors",
      "ELEMENT_VFX": "Very subtle integrated element detail, or null if none",
      "PERSONALITY": "Facial expression & vibe (minimalist dark dot eyes style)",
      "IDLE_ACTION": "1-2 gentle rhythmic in-place motions suitable for a 6-frame looping sprite sheet (e.g., breathing bounce, ear twitching, tail swaying; no walking forward or leaving center)"
    }
  }
]

### TASK:
Generate 1 complete evolution line based on the following request:
{REQUEST}"""

FULL_IMAGE_PROMPT_TEMPLATE = (
    "Official stylized 2D monster-taming creature design illustration of a {CONCEPT}, {STAGE_SCALE}. "
    "{BODY_SHAPE}, featuring {KEY_FEATURES}. Color palette: {COLOR_PALETTE}. "
    "{VFX_CLAUSE}Expression and personality: {PERSONALITY}. "
    "Full body shot in a dynamic three-quarter view, completely visible from head to toe with a clean bold silhouette. "
    "Art style: polished modern 2D game character illustration, thin clean colored lineart matching the body tones, "
    "smooth cel-shading blended with soft airbrushed gradients, gentle plush volume, soft warm top-left lighting with subtle rim highlights, "
    "charming minimalist eyes. Centered composition, completely isolated on a pure solid white background, "
    "no ground shadow, no background scenery, no text, no watermark, no UI."
)

PORTRAIT_IMAGE_PROMPT_TEMPLATE = (
    "Simplified 2D game UI bust icon of the exact same {CONCEPT} from the reference image, "
    "showing only the head and a tiny tapered neck/shoulders cleanly cropped with a neat slightly curved bottom edge. "
    "Three-quarter view facing right, strictly preserving recognizable traits: {KEY_FEATURES}, {COLOR_PALETTE}. "
    "Expression: {PERSONALITY}. "
    "Art style: cute clean vector-style 2D game icon, uniform bold dark brown outer outlines, "
    "crisp flat two-tone cel-shading with minimal detail and no soft airbrush gradients, optimized for small icon readability. "
    "Centered composition with clean padding, completely isolated on a pure solid white background, "
    "no borders, no circular frames, no drop shadows, no text, no watermark."
)

SPRITE_SHEET_PROMPT_TEMPLATE = (
    "Horizontal 2D game idle animation sprite sheet of the exact same {CONCEPT} from the reference image, "
    "arranged in a single straight horizontal row of 6 evenly spaced full-body frames from left to right. "
    "Seamless 6-frame looping idle cycle performing {IDLE_ACTION}: "
    "Frame 1 neutral resting pose; Frame 2 slight gentle anticipation/squash; Frame 3 rising into mid-motion; "
    "Frame 4 peak of the rhythmic motion; Frame 5 easing downward; "
    "Frame 6 smoothly returning almost to the exact neutral pose of Frame 1 for a seamless loop. "
    "Every frame strictly maintains identical creature scale, proportions, facing direction, and alignment on the exact same horizontal baseline. "
    "Preserve identical design details ({KEY_FEATURES}), colors ({COLOR_PALETTE}), thin clean colored lineart, "
    "and smooth cel-shaded 2D illustration style with zero morphing across all frames. "
    "Isolated on a pure solid white background, no grid lines, no boxes, no divider borders, "
    "no frame numbers, no ground shadows, no text."
)


def get_default_templates() -> Dict[str, str]:
    return {
        "dataPrompt": CREATURE_DATA_PROMPT_TEMPLATE,
        "fullPrompt": FULL_IMAGE_PROMPT_TEMPLATE,
        "portraitPrompt": PORTRAIT_IMAGE_PROMPT_TEMPLATE,
        "spritePrompt": SPRITE_SHEET_PROMPT_TEMPLATE,
    }


def _clean_text(value: Any, fallback: str = "") -> str:
    if value is None:
        return fallback
    text = str(value).strip()
    return text if text else fallback


def build_vfx_clause(element_vfx: Any) -> str:
    cleaned = _clean_text(element_vfx)
    if not cleaned or cleaned.lower() in {"none", "null", "n/a"}:
        return ""
    cleaned = cleaned.rstrip(".")
    return f"Subtle integrated element detail: {cleaned}. "


def build_data_prompt(request_text: str, template_override: Optional[str] = None) -> str:
    template = template_override.strip() if template_override and template_override.strip() else CREATURE_DATA_PROMPT_TEMPLATE
    cleaned_request = request_text.strip()
    if "{REQUEST}" in template:
        return template.replace("{REQUEST}", cleaned_request)
    return f"{template}\n\n{cleaned_request}"


def _visual_values(creature: Dict[str, Any]) -> Dict[str, str]:
    visuals = creature.get("VisualInputs") or creature.get("visualInputs") or {}
    return {
        "CONCEPT": _clean_text(visuals.get("CONCEPT"), _clean_text(creature.get("Name"), "fantasy creature")),
        "STAGE_SCALE": _clean_text(visuals.get("STAGE_SCALE"), "balanced mid-sized proportions"),
        "BODY_SHAPE": _clean_text(visuals.get("BODY_SHAPE"), "Compact charming creature in a dynamic neutral pose"),
        "KEY_FEATURES": _clean_text(visuals.get("KEY_FEATURES"), "expressive ears, distinct elemental tail, bold silhouette"),
        "COLOR_PALETTE": _clean_text(visuals.get("COLOR_PALETTE"), "warm cream, slate blue, and amber accents"),
        "VFX_CLAUSE": build_vfx_clause(visuals.get("ELEMENT_VFX")),
        "PERSONALITY": _clean_text(visuals.get("PERSONALITY"), "friendly curious expression with minimalist dark dot eyes"),
        "IDLE_ACTION": _clean_text(visuals.get("IDLE_ACTION"), "gentle breathing bounce and soft tail sway"),
    }


def _safe_substitute(template: str, values: Dict[str, str]) -> str:
    rendered = template
    for key, val in values.items():
        rendered = rendered.replace("{" + key + "}", val)
    return rendered


def build_full_image_prompt(creature: Dict[str, Any], template_override: Optional[str] = None) -> str:
    template = template_override.strip() if template_override and template_override.strip() else FULL_IMAGE_PROMPT_TEMPLATE
    return _safe_substitute(template, _visual_values(creature))


def build_portrait_image_prompt(creature: Dict[str, Any], template_override: Optional[str] = None) -> str:
    template = template_override.strip() if template_override and template_override.strip() else PORTRAIT_IMAGE_PROMPT_TEMPLATE
    return _safe_substitute(template, _visual_values(creature))


def build_sprite_sheet_prompt(creature: Dict[str, Any], template_override: Optional[str] = None) -> str:
    template = template_override.strip() if template_override and template_override.strip() else SPRITE_SHEET_PROMPT_TEMPLATE
    return _safe_substitute(template, _visual_values(creature))
