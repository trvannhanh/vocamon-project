"""WordSoul Pixel Art Post-Processing Pipeline.

Converts raw AI/hand-drawn concept images into clean, palette-locked,
naming-compliant 16-bit pixel assets (16/32/48/64px) plus optional
OwnedPetVariant palette swaps and a JSON asset manifest.
"""

from __future__ import annotations

import argparse
from collections import deque
from dataclasses import asdict, dataclass
import hashlib
import json
from pathlib import Path
import re
from typing import Dict, Iterable, List, Optional, Tuple

from PIL import Image

from palettes import (
    PALETTES,
    RGB,
    VARIANT_PRESETS,
    hex_to_rgb,
    nearest_palette_color,
    transform_color_for_variant,
)

ALLOWED_SIZES = (16, 32, 48, 64)
ALLOWED_KINDS = ("soulkin", "warden", "seal", "icon")
SLUG_PATTERN = re.compile(r"^[a-z0-9]+(?:_[a-z0-9]+)*$")


@dataclass
class GeneratedAsset:
    filename: str
    path: str
    kind: str
    slug: str
    stage: Optional[int]
    variant: str
    width: int
    height: int
    palette: str
    unique_colors: int
    opaque_pixels: int
    sha256: str


def sanitize_slug(raw: str) -> str:
    slug = re.sub(r"[^a-z0-9]+", "_", raw.strip().lower()).strip("_")
    if not slug or not SLUG_PATTERN.match(slug):
        raise ValueError(f"Invalid asset slug: '{raw}'")
    return slug


def build_asset_filename(kind: str, slug: str, stage: int = 1, variant: str = "base") -> str:
    clean_slug = sanitize_slug(slug)
    clean_variant = sanitize_slug(variant)
    if kind == "soulkin":
        if stage < 1 or stage > 5:
            raise ValueError(f"Stage must be between 1 and 5, got {stage}")
        return f"soulkin_{clean_slug}_s{stage}_{clean_variant}.png"
    if kind == "warden":
        return f"warden_{clean_slug}_portrait.png"
    if kind == "seal":
        return f"seal_{clean_slug}.png"
    if kind == "icon":
        return f"icon_{clean_slug}.png"
    raise ValueError(f"Unsupported kind '{kind}'. Allowed: {', '.join(ALLOWED_KINDS)}")


def _color_within_tolerance(c1: RGB, c2: RGB, tolerance: int) -> bool:
    return (
        abs(c1[0] - c2[0]) <= tolerance
        and abs(c1[1] - c2[1]) <= tolerance
        and abs(c1[2] - c2[2]) <= tolerance
    )


def remove_border_background(
    image: Image.Image,
    bg_color: Optional[RGB] = None,
    tolerance: int = 28,
) -> Image.Image:
    """Remove flat background connected to image borders via BFS flood-fill.

    Preserves enclosed interior regions (e.g., white eyes or highlights) even if
    they happen to share the background color.
    """
    rgba = image.convert("RGBA")
    width, height = rgba.size
    pixels = rgba.load()

    corners = [
        pixels[0, 0],
        pixels[width - 1, 0],
        pixels[0, height - 1],
        pixels[width - 1, height - 1],
    ]
    # If caller did not force a bg_color and corners are already transparent, keep alpha as-is
    if bg_color is None and all(c[3] < 16 for c in corners):
        return rgba

    target_bg: RGB = bg_color if bg_color is not None else (corners[0][0], corners[0][1], corners[0][2])

    visited = bytearray(width * height)
    queue: deque[Tuple[int, int]] = deque()

    def enqueue_if_bg(x: int, y: int) -> None:
        idx = y * width + x
        if visited[idx]:
            return
        r, g, b, a = pixels[x, y]
        if a < 16 or _color_within_tolerance((r, g, b), target_bg, tolerance):
            visited[idx] = 1
            queue.append((x, y))

    for x in range(width):
        enqueue_if_bg(x, 0)
        enqueue_if_bg(x, height - 1)
    for y in range(height):
        enqueue_if_bg(0, y)
        enqueue_if_bg(width - 1, y)

    while queue:
        cx, cy = queue.popleft()
        pixels[cx, cy] = (0, 0, 0, 0)
        if cx > 0:
            enqueue_if_bg(cx - 1, cy)
        if cx + 1 < width:
            enqueue_if_bg(cx + 1, cy)
        if cy > 0:
            enqueue_if_bg(cx, cy - 1)
        if cy + 1 < height:
            enqueue_if_bg(cx, cy + 1)

    return rgba


def crop_to_opaque(image: Image.Image, alpha_threshold: int = 128) -> Image.Image:
    """Harden alpha channel and crop tightly to opaque foreground pixels."""
    rgba = image.convert("RGBA")
    width, height = rgba.size
    pixels = rgba.load()

    min_x, min_y = width, height
    max_x, max_y = -1, -1
    for y in range(height):
        for x in range(width):
            r, g, b, a = pixels[x, y]
            if a >= alpha_threshold:
                pixels[x, y] = (r, g, b, 255)
                if x < min_x:
                    min_x = x
                if y < min_y:
                    min_y = y
                if x > max_x:
                    max_x = x
                if y > max_y:
                    max_y = y
            else:
                pixels[x, y] = (0, 0, 0, 0)

    if max_x < min_x or max_y < min_y:
        raise ValueError("Image contains no opaque foreground pixels after background removal.")

    return rgba.crop((min_x, min_y, max_x + 1, max_y + 1))


def fit_to_pixel_grid(
    cropped: Image.Image,
    size: int,
    padding: int = 1,
    anchor: str = "bottom",
) -> Image.Image:
    """Resize sprite onto an exact square pixel grid with hard crisp alpha."""
    if size not in ALLOWED_SIZES:
        raise ValueError(f"Size must be one of {ALLOWED_SIZES}, got {size}")
    if padding < 0 or padding * 2 >= size:
        raise ValueError(f"Invalid padding {padding} for size {size}")

    inner = size - padding * 2
    cw, ch = cropped.size
    scale = min(inner / cw, inner / ch)
    new_w = max(1, int(round(cw * scale)))
    new_h = max(1, int(round(ch * scale)))

    # Box downsampling preserves average hue better than naive point sampling for large AI inputs;
    # re-thresholding alpha afterward guarantees crisp 1-bit pixel edges with zero semi-transparency.
    resample = Image.Resampling.NEAREST if (cw <= size and ch <= size) else Image.Resampling.BOX
    resized = cropped.resize((new_w, new_h), resample=resample)

    # Enforce hard 1-bit alpha (0 or 255) after downsampling
    r_pixels = resized.load()
    for y in range(new_h):
        for x in range(new_w):
            r, g, b, a = r_pixels[x, y]
            r_pixels[x, y] = (r, g, b, 255) if a >= 128 else (0, 0, 0, 0)

    canvas = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    offset_x = (size - new_w) // 2
    if anchor == "bottom":
        offset_y = size - padding - new_h
    elif anchor == "center":
        offset_y = (size - new_h) // 2
    else:
        raise ValueError(f"Unsupported anchor '{anchor}'. Use 'bottom' or 'center'.")

    canvas.paste(resized, (offset_x, offset_y), resized)
    return canvas


def quantize_to_palette(image: Image.Image, palette_name: str) -> Image.Image:
    """Snap every opaque pixel to the closest color in the locked palette."""
    if palette_name not in PALETTES:
        supported = ", ".join(sorted(PALETTES.keys()))
        raise ValueError(f"Unknown palette '{palette_name}'. Supported: {supported}")

    palette = PALETTES[palette_name]
    out = image.convert("RGBA")
    width, height = out.size
    pixels = out.load()
    cache: Dict[RGB, RGB] = {}

    for y in range(height):
        for x in range(width):
            r, g, b, a = pixels[x, y]
            if a == 0:
                pixels[x, y] = (0, 0, 0, 0)
                continue
            key = (r, g, b)
            mapped = cache.get(key)
            if mapped is None:
                mapped = nearest_palette_color(key, palette)
                cache[key] = mapped
            pixels[x, y] = (mapped[0], mapped[1], mapped[2], 255)

    return out


def create_palette_variant(base_sprite: Image.Image, variant: str, palette_name: str) -> Image.Image:
    """Create a palette-swapped OwnedPetVariant locked to the same palette."""
    palette = PALETTES[palette_name]
    out = base_sprite.copy().convert("RGBA")
    width, height = out.size
    pixels = out.load()
    cache: Dict[RGB, RGB] = {}

    for y in range(height):
        for x in range(width):
            r, g, b, a = pixels[x, y]
            if a == 0:
                continue
            key = (r, g, b)
            mapped = cache.get(key)
            if mapped is None:
                mapped = transform_color_for_variant(key, variant, palette)
                cache[key] = mapped
            pixels[x, y] = (mapped[0], mapped[1], mapped[2], 255)

    return out


def _iter_rgba_pixels(img: Image.Image) -> Iterable[Tuple[int, int, int, int]]:
    getter = getattr(img, "get_flattened_data", None)
    return getter() if callable(getter) else img.getdata()


def _inspect_sprite(img: Image.Image) -> Tuple[int, int]:
    colors = set()
    opaque = 0
    for r, g, b, a in _iter_rgba_pixels(img):
        if a > 0:
            opaque += 1
            colors.add((r, g, b))
    return len(colors), opaque


def _sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def process_sprite(
    input_path: Path,
    out_dir: Path,
    *,
    kind: str = "soulkin",
    slug: str,
    stage: int = 1,
    size: int = 32,
    palette: str = "endesga32",
    bg_color: Optional[RGB] = None,
    tolerance: int = 28,
    padding: int = 1,
    anchor: str = "bottom",
    variants: Iterable[str] = (),
) -> List[GeneratedAsset]:
    """Run the full post-processing pipeline on one input image."""
    out_dir.mkdir(parents=True, exist_ok=True)
    with Image.open(input_path) as raw:
        no_bg = remove_border_background(raw, bg_color=bg_color, tolerance=tolerance)

    cropped = crop_to_opaque(no_bg)
    gridded = fit_to_pixel_grid(cropped, size=size, padding=padding, anchor=anchor)
    base_sprite = quantize_to_palette(gridded, palette_name=palette)

    generated: List[GeneratedAsset] = []

    base_name = build_asset_filename(kind=kind, slug=slug, stage=stage, variant="base")
    base_path = out_dir / base_name
    base_sprite.save(base_path, format="PNG", optimize=True)
    unique_colors, opaque_pixels = _inspect_sprite(base_sprite)
    generated.append(
        GeneratedAsset(
            filename=base_name,
            path=str(base_path),
            kind=kind,
            slug=sanitize_slug(slug),
            stage=stage if kind == "soulkin" else None,
            variant="base",
            width=size,
            height=size,
            palette=palette,
            unique_colors=unique_colors,
            opaque_pixels=opaque_pixels,
            sha256=_sha256_file(base_path),
        )
    )

    if kind == "soulkin":
        for variant in variants:
            clean_variant = variant.strip().lower()
            if not clean_variant:
                continue
            variant_img = create_palette_variant(base_sprite, clean_variant, palette_name=palette)
            var_name = build_asset_filename(kind=kind, slug=slug, stage=stage, variant=clean_variant)
            var_path = out_dir / var_name
            variant_img.save(var_path, format="PNG", optimize=True)
            v_colors, v_opaque = _inspect_sprite(variant_img)
            generated.append(
                GeneratedAsset(
                    filename=var_name,
                    path=str(var_path),
                    kind=kind,
                    slug=sanitize_slug(slug),
                    stage=stage,
                    variant=clean_variant,
                    width=size,
                    height=size,
                    palette=palette,
                    unique_colors=v_colors,
                    opaque_pixels=v_opaque,
                    sha256=_sha256_file(var_path),
                )
            )

    return generated


def write_manifest(out_dir: Path, assets: List[GeneratedAsset]) -> Path:
    manifest_path = out_dir / "manifest.json"
    payload = {
        "schemaVersion": "1.0",
        "assetCount": len(assets),
        "assets": [asdict(a) for a in assets],
    }
    manifest_path.write_text(json.dumps(payload, indent=2), encoding="utf-8")
    return manifest_path


def parse_args(argv: Optional[List[str]] = None) -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="WordSoul Pixel Art Post-Processing Pipeline (16/32/48/64px + Locked Palette + Variants)"
    )
    parser.add_argument("input", type=Path, help="Input image file (or directory when --batch is set)")
    parser.add_argument("--out", type=Path, required=True, help="Output directory for processed PNGs and manifest.json")
    parser.add_argument("--kind", choices=ALLOWED_KINDS, default="soulkin", help="Asset type for naming convention")
    parser.add_argument("--slug", type=str, default=None, help="Asset slug (defaults to input filename stem)")
    parser.add_argument("--stage", type=int, default=1, help="Evolution stage for soulkin (1..3)")
    parser.add_argument("--size", type=int, choices=ALLOWED_SIZES, default=32, help="Target square pixel grid")
    parser.add_argument("--palette", choices=sorted(PALETTES.keys()), default="endesga32", help="Locked palette")
    parser.add_argument("--bg-color", type=str, default=None, help="Explicit background hex color (e.g. #FF00FF)")
    parser.add_argument("--tolerance", type=int, default=28, help="Background color removal tolerance (0..255)")
    parser.add_argument("--padding", type=int, default=1, help="Inner padding in pixels on target grid")
    parser.add_argument("--anchor", choices=("bottom", "center"), default="bottom", help="Vertical alignment on canvas")
    parser.add_argument(
        "--variants",
        type=str,
        default="",
        help=f"Comma-separated palette-swap variants for soulkin ({', '.join(sorted(VARIANT_PRESETS.keys()))})",
    )
    parser.add_argument("--batch", action="store_true", help="Process all PNG/JPG/WEBP images in input directory")
    return parser.parse_args(argv)


def main(argv: Optional[List[str]] = None) -> int:
    args = parse_args(argv)
    bg_rgb = hex_to_rgb(args.bg_color) if args.bg_color else None
    variants = [v.strip() for v in args.variants.split(",") if v.strip()]

    all_assets: List[GeneratedAsset] = []
    if args.batch:
        if not args.input.is_dir():
            raise SystemExit(f"--batch requires a directory, got: {args.input}")
        files = sorted(
            p for p in args.input.iterdir()
            if p.is_file() and p.suffix.lower() in {".png", ".jpg", ".jpeg", ".webp"}
        )
        for img_path in files:
            assets = process_sprite(
                img_path,
                args.out,
                kind=args.kind,
                slug=img_path.stem,
                stage=args.stage,
                size=args.size,
                palette=args.palette,
                bg_color=bg_rgb,
                tolerance=args.tolerance,
                padding=args.padding,
                anchor=args.anchor,
                variants=variants,
            )
            all_assets.extend(assets)
    else:
        slug = args.slug or args.input.stem
        all_assets = process_sprite(
            args.input,
            args.out,
            kind=args.kind,
            slug=slug,
            stage=args.stage,
            size=args.size,
            palette=args.palette,
            bg_color=bg_rgb,
            tolerance=args.tolerance,
            padding=args.padding,
            anchor=args.anchor,
            variants=variants,
        )

    manifest_path = write_manifest(args.out, all_assets)
    print(f"Generated {len(all_assets)} asset(s) -> {manifest_path}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
