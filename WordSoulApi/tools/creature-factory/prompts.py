"""Prompt templates and builders for the WordSoul Creature Factory pipeline."""

from __future__ import annotations

import random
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

EVOLUTION_ARCS: Dict[str, str] = {
    "orb_feral_phantom": "Stage 1: round floating orb/ball critter -> Stage 2: agile quadrupedal or clawed gremlin -> Stage 3: dramatic winged aerial phantom or sleek rogue",
    "quirky_brawler_titan": "Stage 1: quirky elongated or goofy small critter -> Stage 2: sturdy upright brawler with bold oversized arms/claws -> Stage 3: massive hulking heavyweight juggernaut or knuckle-walking titan",
    "wisp_trickster_sovereign": "Stage 1: legless floating elemental wisp or tiny mask spirit -> Stage 2: mischievous levitating trickster with bold horns/gauntlets -> Stage 3: regal floating elemental sovereign or mystic guardian",
    "shell_armored_colossus": "Stage 1: compact shelled/armored hatchling or living seed -> Stage 2: spiky defensive mid-form with bold angular plates -> Stage 3: towering armored colossus or ancient fortress beast",
    "lanky_swift_serpent": "Stage 1: nimble tiny sprout/tadpole/larva -> Stage 2: fast streamlined hunter with sweeping fins/tails -> Stage 3: graceful serpentine dragon, leviathan, or multi-tailed apex spirit",
    "chibi_exaggerated_apex": "Stage 1: playful mascot with oversized ears/tail -> Stage 2: quirky exaggerated silhouette (huge paws, huge ruff, or round plush form) -> Stage 3: fierce angular quadrupedal or bipedal apex beast",
}

CREATURE_DATA_PROMPT_TEMPLATE = """You are a Lead Creature Designer and Game Data Architect for an original stylized Japanese monster-taming RPG.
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

### 3. CREATIVE & STYLIZED DESIGN RULES (CRITICAL):
- **ABSTRACT & STYLIZED — NOT LITERAL REAL ANIMALS:** Never design realistic animal anatomy, realistic feathers/fur, or glue literal mechanical objects/props onto a real animal (for example, for a "time owl", NEVER paste a pocket watch or gears onto a realistic owl; instead transform the theme into clean organic anatomy like crescent-hand eyebrow tufts, a minimal clock-face facial mask pattern, and a soft swinging pendulum-shaped tail).
- **METAPHORICAL MOTIFS ONLY (MAX 1–2 CLEAN ACCENTS):** Integrate themes through bold shape language—oversized leaf tails, floating flame fists, huge claws, elongated snouts, petal/fur ruffs, striped horns, starry bat wings, or geometric masks—never cluttered tiny accessories.
- **BREAK REPETITIVE BODY TEMPLATES (BE BOLD & INVENTIVE WITH SILHOUETTES):**
  - DO NOT fall into a repetitive "cute chibi Stage 1 -> chubby Stage 2 -> sleek Stage 3" formula!
  - Invent a **distinct, surprising body-plan arc** suited to the species & element:
    - Stage 1 can be a floating sphere/orb, a quirky long-snouted critter, a legless wisp, a shelled bug/seed, a spiky hatchling, or a lanky sprite.
    - Stage 2 can be an agile clawed gremlin, a broad-armed upright brawler, a levitating trickster, a spiky armored mid-form, a swift swimmer, or an asymmetric quirky beast.
    - Stage 3 can be a **massive hulking knuckle-walking juggernaut**, a **wide-winged airborne phantom**, a **serpentine leviathan/dragon**, a **floating mystic sovereign**, a **towering colossus**, OR a **sleek agile predator**—pick whichever creates the most memorable, non-cliché finale!
  - Every stage must change posture/proportions meaningfully while sharing unmistakable facial markings, key motifs, and color DNA across the line.
- **STRICT 3-COLOR BLOCKING:** Limit each stage to 1 vibrant base color, 1 light cream/pastel contrast, and 1 punchy accent color (optionally evolving 1 accent hue at Stage 3 for drama).
- **DB LENGTH LIMITS:** Each `Description` MUST be engaging English lore strictly <= 280 characters (DB hard limit is 300), and `Name` <= 100 characters.

### 4. OUTPUT JSON SCHEMA:
[
  {
    "Name": "Original creative name",
    "Description": "2-3 sentences of engaging lore in English describing its habitat, behavior, and element(s) (strictly <= 280 characters).",
    "Rarity": "Common | Uncommon | Rare | Epic | Legendary",
    "PetType": "Hearth | Flora | Tide | Ember | Gale | Aether | Forge | Pulse | Umbra | Chrono",
    "SecondaryType": "Optional string from the list above, or null",
    "BaseForm": "Name of Stage 1 creature (null if this IS Stage 1)",
    "NextEvolution": "Name of next stage creature (null if final stage)",
    "VisualInputs": {
      "CONCEPT": "Stylized fantasy monster concept & abstract shape motif in English (never a literal real-world animal with pasted props)",
      "STAGE_SCALE": "Exaggerated cartoon proportion guide matching evolution stage",
      "BODY_SHAPE": "Simple bold geometric anatomy and energetic 3/4 pose",
      "KEY_FEATURES": "2-3 clean iconic stylized traits (no tiny clutter or mechanical greebles)",
      "COLOR_PALETTE": "Exactly 3 harmonious high-saturation color blocks (base, light contrast, punchy accent)",
      "ELEMENT_VFX": "Single subtle integrated body accent (e.g., glowing energy paws or tiny leaf sprout), or null if none",
      "PERSONALITY": "Facial expression & eye style (Stage 1-2: cute dot eyes or big anime eyes; Stage 3: sharp expressive anime eyes)",
      "IDLE_ACTION": "1 gentle rhythmic in-place motion suitable for a clean looping sprite (e.g., soft plush breathing bounce and ear/tail sway; no walking, no flying particles, no wide lunges)"
    }
  }
]

### TASK:
Generate 1 complete evolution line based on the following request:
{REQUEST}"""

FULL_IMAGE_PROMPT_TEMPLATE = (
    "{REFERENCE_CLAUSE}"
    "Official stylized 2D Japanese monster-taming RPG creature key-art illustration of a {CONCEPT}, {STAGE_SCALE}. "
    "{BODY_SHAPE}, featuring {KEY_FEATURES}. Strict clean 3-color palette: {COLOR_PALETTE}. "
    "{VFX_CLAUSE}Expression and eyes: {PERSONALITY}. "
    "Full body shot in an energetic three-quarter pose, completely visible from head to toe with an instantly readable exaggerated cartoon silhouette. "
    "Art style: vibrant polished 2D anime monster-tamer character art, clean colored lineart slightly darker than adjacent body tones, "
    "crisp cel-shading paired with smooth glossy highlights and soft plush volume, bright top-left studio lighting, "
    "zero realistic animal fur or feather texture, zero cluttered tiny mechanical details. "
    "Centered composition with clean margin, completely isolated on a pure solid white (#FFFFFF) background, "
    "no ground shadow, no scenery, no text, no watermark, no UI."
)

PORTRAIT_IMAGE_PROMPT_TEMPLATE = (
    "{REFERENCE_CLAUSE}"
    "Extreme close-up 2D game UI headshot icon (HEAD ONLY) of the exact creature head shown in IMAGE 1 ({CONCEPT}). "
    "Draw ONLY ONE single cute stylized head—filling about 80% of the square canvas—with at most a tiny neck/collar cleanly cut off in a neat curved bottom edge right below the chin. "
    "STRICTLY NO torso, NO belly, NO chest, NO arms, NO hands, NO legs, NO feet, NO tail, and NEVER draw a second face or body. "
    "Three-quarter view facing right, faithfully preserving the exact face, eyes, ears, horns, head tuft/crest, and colors ({COLOR_PALETTE}) from IMAGE 1. "
    "Expression: {PERSONALITY}. "
    "Art style: simplified vector-like 2D game avatar badge, uniform bold dark-brown outer outlines, "
    "crisp flat 2-tone cel-shading with zero soft airbrush blur and minimal interior detail, optimized for small circular/square UI icon readability. "
    "Centered with clean white padding, pure solid white (#FFFFFF) background, "
    "no borders, no frames, no drop shadows, no text, no watermark."
)

SPRITE_GRID_2X2_PROMPT_TEMPLATE = (
    "2x2 sprite animation sheet of the exact same {CONCEPT} from the reference image, arranged in a clean 2 columns by 2 rows grid (4 evenly spaced full-body frames) on a pure solid white (#FFFFFF) background. "
    "Convert the creature into a compact, neat upright standing or hovering idle pose with limbs and tail tucked close so every frame has wide empty white space around it and zero overlap between frames. "
    "Seamless 4-step rhythmic idle breathing cycle performing {IDLE_ACTION}: "
    "Top-Left (Frame 1): calm neutral idle pose; "
    "Top-Right (Frame 2): gentle subtle squash/inhale slightly lower; "
    "Bottom-Left (Frame 3): rising smoothly upward into mid-motion; "
    "Bottom-Right (Frame 4): soft gentle peak of the motion before reversing back. "
    "All 4 frames MUST have identical creature scale, identical head angle, identical facing direction, identical design details ({KEY_FEATURES}), "
    "identical colors ({COLOR_PALETTE}), clean colored lineart, and crisp cel-shaded 2D illustration style with zero morphing or drift. "
    "STRICTLY NO floating particles, NO sparkles, NO motion lines, NO grid lines, NO boxes, NO divider borders, NO numbers, NO ground shadows, NO text."
)

SPRITE_SHEET_PROMPT_TEMPLATE = (
    "Horizontal 2D game idle animation sprite sheet of the exact same {CONCEPT} from the reference image, "
    "arranged in a single straight horizontal row of 6 evenly spaced full-body frames from left to right with generous empty white gaps between every frame. "
    "Convert the creature into a compact upright standing or hovering idle pose so arms, wings, and tails never touch neighboring frames. "
    "Seamless 6-frame looping idle cycle performing {IDLE_ACTION}: "
    "Frame 1 neutral resting pose; Frame 2 gentle squash/anticipation; Frame 3 rising mid-motion; "
    "Frame 4 gentle peak; Frame 5 easing downward; Frame 6 nearly back to Frame 1. "
    "Every frame strictly maintains identical creature scale, proportions, head angle, facing direction, and alignment on the exact same horizontal baseline. "
    "Preserve identical design details ({KEY_FEATURES}), colors ({COLOR_PALETTE}), clean colored lineart, and crisp cel-shaded 2D style with zero morphing. "
    "Pure solid white (#FFFFFF) background, STRICTLY NO floating particles, NO motion lines, NO grid lines, NO boxes, NO divider borders, NO frame numbers, NO ground shadows, NO text."
)


def get_default_templates() -> Dict[str, str]:
    return {
        "dataPrompt": CREATURE_DATA_PROMPT_TEMPLATE,
        "fullPrompt": FULL_IMAGE_PROMPT_TEMPLATE,
        "portraitPrompt": PORTRAIT_IMAGE_PROMPT_TEMPLATE,
        "spritePrompt": SPRITE_GRID_2X2_PROMPT_TEMPLATE,
        "spriteHorizontalPrompt": SPRITE_SHEET_PROMPT_TEMPLATE,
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


def build_auto_ideate_request(
    *,
    preferred_type: Optional[str] = None,
    stage_count: int = 3,
    existing_names: Optional[list[str]] = None,
    evolution_arc: Optional[str] = None,
) -> str:
    stages = max(1, min(3, int(stage_count or 3)))
    type_clause = (
        f"using primary PetType '{preferred_type}' (you may optionally add a complementary SecondaryType on higher stages)"
        if preferred_type and preferred_type in VALID_PET_TYPES
        else "picking a fresh, evocative Primary PetType (and optional SecondaryType) from the Element System"
    )
    arc_key = evolution_arc if evolution_arc in EVOLUTION_ARCS else random.choice(list(EVOLUTION_ARCS.keys()))
    arc_desc = EVOLUTION_ARCS[arc_key]
    parts = [
        f"Autonomously invent 1 completely original, memorable {stages}-stage stylized monster-taming evolution line {type_clause}.",
        f"SILHOUETTE PROGRESSION DIRECTION (for creative variety, adapt naturally to {stages} stage(s)): {arc_desc}.",
        "Avoid generic cute-chibi -> chubby-mid -> sleek-cat clichés; surprise with bold geometry, posture shifts, and clean 3-color blocking.",
    ]
    cleaned_existing = [str(n).strip() for n in (existing_names or []) if str(n).strip()]
    if cleaned_existing:
        sample = ", ".join(cleaned_existing[:150])
        parts.append(f"STRICT: Do NOT reuse or closely mimic any of these existing creature names: {sample}.")
    return " ".join(parts)


def build_data_prompt(
    request_text: str,
    template_override: Optional[str] = None,
    *,
    preferred_type: Optional[str] = None,
    stage_count: int = 3,
    existing_names: Optional[list[str]] = None,
    evolution_arc: Optional[str] = None,
) -> str:
    template = template_override.strip() if template_override and template_override.strip() else CREATURE_DATA_PROMPT_TEMPLATE
    cleaned_request = (request_text or "").strip()

    if not cleaned_request:
        cleaned_request = build_auto_ideate_request(
            preferred_type=preferred_type,
            stage_count=stage_count,
            existing_names=existing_names,
            evolution_arc=evolution_arc,
        )
    else:
        extras: list[str] = []
        if preferred_type and preferred_type in VALID_PET_TYPES:
            extras.append(f"Preferred primary PetType: {preferred_type}.")
        if stage_count in (1, 2, 3):
            extras.append(f"Design exactly {stage_count} evolution stage(s).")
        if evolution_arc and evolution_arc in EVOLUTION_ARCS:
            extras.append(f"Follow this silhouette progression direction: {EVOLUTION_ARCS[evolution_arc]}.")
        cleaned_existing = [str(n).strip() for n in (existing_names or []) if str(n).strip()]
        if cleaned_existing:
            extras.append(f"Do NOT reuse any existing creature names: {', '.join(cleaned_existing[:150])}.")
        if extras:
            cleaned_request = f"{cleaned_request}\n" + " ".join(extras)

    if "{REQUEST}" in template:
        return template.replace("{REQUEST}", cleaned_request)
    return f"{template}\n\n{cleaned_request}"


def _visual_values(creature: Dict[str, Any]) -> Dict[str, str]:
    visuals = creature.get("VisualInputs") or creature.get("visualInputs") or {}
    return {
        "CONCEPT": _clean_text(visuals.get("CONCEPT"), _clean_text(creature.get("Name"), "stylized fantasy creature")),
        "STAGE_SCALE": _clean_text(visuals.get("STAGE_SCALE"), "exaggerated stylized proportions"),
        "BODY_SHAPE": _clean_text(visuals.get("BODY_SHAPE"), "Bold simplified cartoon silhouette in an energetic three-quarter pose"),
        "KEY_FEATURES": _clean_text(visuals.get("KEY_FEATURES"), "expressive ears, stylized elemental tail, clean color blocking"),
        "COLOR_PALETTE": _clean_text(visuals.get("COLOR_PALETTE"), "vibrant primary base, cream contrast, punchy accent"),
        "VFX_CLAUSE": build_vfx_clause(visuals.get("ELEMENT_VFX")),
        "PERSONALITY": _clean_text(visuals.get("PERSONALITY"), "friendly expressive eyes and playful vibe"),
        "IDLE_ACTION": _clean_text(visuals.get("IDLE_ACTION"), "gentle plush breathing bounce and subtle ear/tail sway"),
    }


def _safe_substitute(template: str, values: Dict[str, str]) -> str:
    rendered = template
    for key, val in values.items():
        rendered = rendered.replace("{" + key + "}", val)
    return rendered


def build_full_image_prompt(
    creature: Dict[str, Any],
    template_override: Optional[str] = None,
    *,
    has_style_ref: bool = False,
    has_evolution_ref: bool = False,
    prev_stage_name: Optional[str] = None,
) -> str:
    template = template_override.strip() if template_override and template_override.strip() else FULL_IMAGE_PROMPT_TEMPLATE
    ref_parts: list[str] = []
    if has_style_ref and has_evolution_ref:
        ref_parts.append(
            "IMAGE 1 is an ART-STYLE-ONLY reference board: strictly match ONLY its glossy cel-shaded Japanese monster-taming rendering, "
            "clean colored lineart, simplified cartoon anatomy, and vibrant color blocking—NEVER copy its species, silhouette, or colors."
        )
        ref_parts.append(
            f"IMAGE 2 is the PREVIOUS EVOLUTION STAGE ({prev_stage_name or 'Stage N-1'}) of this exact creature line: "
            "preserve its recognizable face mask, core color family, and signature motif while boldly evolving its silhouette and proportions into this next stage."
        )
    elif has_style_ref:
        ref_parts.append(
            "The attached reference image is an ART-STYLE-ONLY reference board: strictly adopt ONLY its vibrant Japanese monster-taming 2D anime rendering, "
            "clean colored lineart, bold simplified cartoon anatomy, and glossy cel-shading—DO NOT copy any species, body shape, or color palette from it."
        )
    elif has_evolution_ref:
        ref_parts.append(
            f"The attached reference image shows the PREVIOUS EVOLUTION STAGE ({prev_stage_name or 'Stage N-1'}) of this exact creature line: "
            "preserve its shared facial markings, color family, and signature motifs while clearly evolving its silhouette and scale into this next stage."
        )

    values = _visual_values(creature)
    values["REFERENCE_CLAUSE"] = (" ".join(ref_parts) + " ") if ref_parts else ""
    rendered = _safe_substitute(template, values)
    if "{REFERENCE_CLAUSE}" not in template and values["REFERENCE_CLAUSE"]:
        rendered = values["REFERENCE_CLAUSE"] + rendered
    return rendered


def build_portrait_image_prompt(
    creature: Dict[str, Any],
    template_override: Optional[str] = None,
    *,
    has_style_ref: bool = False,
) -> str:
    template = template_override.strip() if template_override and template_override.strip() else PORTRAIT_IMAGE_PROMPT_TEMPLATE
    ref_clause = (
        "IMAGE 1 is a cropped close-up of the SUBJECT creature's head. "
        "IMAGE 2 is an ICON-STYLE-AND-FRAMING reference ONLY: strictly match IMAGE 2's close-up head-only zoom level (head fills ~80% of canvas), "
        "uniform thick dark-brown outline, flat 2-tone cel shading, and neat curved bottom neck/collar cutoff—DO NOT copy IMAGE 2's character, ears, or colors. "
        if has_style_ref
        else "IMAGE 1 is a cropped close-up of the SUBJECT creature's head. "
    )
    values = _visual_values(creature)
    values["REFERENCE_CLAUSE"] = ref_clause
    rendered = _safe_substitute(template, values)
    if "{REFERENCE_CLAUSE}" not in template and ref_clause:
        rendered = ref_clause + rendered
    return rendered


def build_sprite_sheet_prompt(
    creature: Dict[str, Any],
    template_override: Optional[str] = None,
    *,
    sprite_mode: str = "pingpong_2x2",
) -> str:
    if template_override and template_override.strip():
        template = template_override.strip()
    elif sprite_mode == "horizontal_6":
        template = SPRITE_SHEET_PROMPT_TEMPLATE
    else:
        template = SPRITE_GRID_2X2_PROMPT_TEMPLATE
    return _safe_substitute(template, _visual_values(creature))
