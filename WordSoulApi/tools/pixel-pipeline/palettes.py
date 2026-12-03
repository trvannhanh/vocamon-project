"""Locked pixel-art palettes and variant transforms for WordSoul assets."""

from __future__ import annotations

import colorsys
from typing import Dict, List, Tuple

RGB = Tuple[int, int, int]


def hex_to_rgb(code: str) -> RGB:
    cleaned = code.strip().lstrip("#")
    if len(cleaned) != 6:
        raise ValueError(f"Invalid hex color: {code}")
    return (int(cleaned[0:2], 16), int(cleaned[2:4], 16), int(cleaned[4:6], 16))


# Endesga 32 — warm, versatile 16-bit palette ideal for parchment & fantasy worlds
ENDESGA_32_HEX: List[str] = [
    "#be4a2f", "#d77643", "#ead4aa", "#e4a672", "#b86f50", "#733e39", "#3e2731", "#a22633",
    "#e43b44", "#f77622", "#feae34", "#fee761", "#63c74d", "#3e8948", "#265c42", "#193c3e",
    "#124e89", "#0099db", "#2ce8f5", "#ffffff", "#c0cbdc", "#8b9bb4", "#5a6988", "#3a4466",
    "#262b44", "#181425", "#ff0044", "#68386c", "#b55088", "#f6757a", "#e8b796", "#c28569",
]

# DawnBringer 32 — classic RPG pixel palette
DAWNBRINGER_32_HEX: List[str] = [
    "#000000", "#222034", "#45283c", "#663931", "#8f563b", "#df7126", "#d9a066", "#eec39a",
    "#fbf236", "#99e550", "#6abe30", "#37946e", "#4b692f", "#524b24", "#323c39", "#3f3f74",
    "#306082", "#5b6ee1", "#639bff", "#5fcde4", "#cbdbfc", "#ffffff", "#9badb7", "#847e87",
    "#696a6a", "#595652", "#76428a", "#ac3232", "#d95763", "#d77bba", "#8f974a", "#8a6f30",
]

# Grimoire 24 — aligned directly with WordSoul tokens.css (Daylight Parchment & Midnight Grimoire)
GRIMOIRE_24_HEX: List[str] = [
    "#1e232c", "#2c231b", "#442516", "#5a534a", "#8c7258", "#c8b99f", "#dfd1b5", "#fbf7ed",
    "#b45309", "#f59e0b", "#fbbf24", "#fde68a", "#0e7490", "#22d3ee", "#047857", "#34d399",
    "#b91c1c", "#f87171", "#7e22ce", "#c084fc", "#101729", "#1e2a48", "#3a4a6b", "#9aa7bd",
]

PALETTES: Dict[str, List[RGB]] = {
    "endesga32": [hex_to_rgb(c) for c in ENDESGA_32_HEX],
    "db32": [hex_to_rgb(c) for c in DAWNBRINGER_32_HEX],
    "grimoire24": [hex_to_rgb(c) for c in GRIMOIRE_24_HEX],
}

# Variant presets for OwnedPetVariant palette swaps (hue_shift, sat_scale, val_scale, tint_rgb, tint_weight)
VARIANT_PRESETS: Dict[str, Tuple[float, float, float, RGB, float]] = {
    "dawn": (0.04, 1.08, 1.06, (254, 174, 52), 0.22),      # Warm sunrise parchment
    "dusk": (-0.38, 0.92, 0.88, (38, 43, 68), 0.28),       # Midnight Grimoire indigo
    "gilded": (0.08, 1.12, 1.04, (251, 191, 36), 0.32),    # Antique brass & gold leaf
    "verdant": (0.28, 1.05, 0.98, (62, 137, 72), 0.26),    # Botanical sage
    "crimson": (-0.06, 1.15, 0.96, (185, 28, 28), 0.26),   # Wax-seal crimson
}


def redmean_distance_sq(c1: RGB, c2: RGB) -> float:
    """Perceptually weighted RGB distance (redmean approximation)."""
    rmean = (c1[0] + c2[0]) * 0.5
    dr = c1[0] - c2[0]
    dg = c1[1] - c2[1]
    db = c1[2] - c2[2]
    return ((2.0 + rmean / 256.0) * dr * dr) + (4.0 * dg * dg) + ((2.0 + (255.0 - rmean) / 256.0) * db * db)


def nearest_palette_color(rgb: RGB, palette: List[RGB]) -> RGB:
    """Find the closest color in the locked palette."""
    best = palette[0]
    best_dist = redmean_distance_sq(rgb, best)
    for candidate in palette[1:]:
        dist = redmean_distance_sq(rgb, candidate)
        if dist < best_dist:
            best = candidate
            best_dist = dist
    return best


def transform_color_for_variant(rgb: RGB, variant: str, palette: List[RGB]) -> RGB:
    """Apply a preset palette-swap transform while keeping very dark outlines readable."""
    if variant not in VARIANT_PRESETS:
        supported = ", ".join(sorted(VARIANT_PRESETS.keys()))
        raise ValueError(f"Unknown variant '{variant}'. Supported: {supported}")

    r, g, b = rgb[0] / 255.0, rgb[1] / 255.0, rgb[2] / 255.0
    h, s, v = colorsys.rgb_to_hsv(r, g, b)

    # Preserve crisp dark outlines and bright specular highlights with gentler shifts
    hue_shift, sat_scale, val_scale, tint_rgb, tint_weight = VARIANT_PRESETS[variant]
    if v < 0.22:
        tint_weight *= 0.35
        hue_shift *= 0.35
    elif s < 0.08 and v > 0.88:
        tint_weight *= 0.40

    h = (h + hue_shift) % 1.0
    s = max(0.0, min(1.0, s * sat_scale))
    v = max(0.0, min(1.0, v * val_scale))
    nr, ng, nb = colorsys.hsv_to_rgb(h, s, v)

    blended: RGB = (
        int(round((nr * 255.0) * (1.0 - tint_weight) + tint_rgb[0] * tint_weight)),
        int(round((ng * 255.0) * (1.0 - tint_weight) + tint_rgb[1] * tint_weight)),
        int(round((nb * 255.0) * (1.0 - tint_weight) + tint_rgb[2] * tint_weight)),
    )
    return nearest_palette_color(blended, palette)
