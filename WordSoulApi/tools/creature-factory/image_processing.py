"""Transparent background removal and 6:1 horizontal sprite-sheet normalization."""

from __future__ import annotations

from collections import deque
import hashlib
from io import BytesIO
from pathlib import Path
from typing import List, Optional, Tuple

from PIL import Image


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def remove_border_background_floodfill(
    image: Image.Image,
    tolerance: int = 28,
) -> Image.Image:
    """Fast pure-Pillow fallback: 4-connected BFS flood-fill from outer borders."""
    rgba = image.convert("RGBA")
    width, height = rgba.size
    pixels = rgba.load()

    corners = [
        pixels[0, 0],
        pixels[width - 1, 0],
        pixels[0, height - 1],
        pixels[width - 1, height - 1],
    ]
    if all(c[3] < 16 for c in corners):
        return rgba

    # Majority opaque corner color
    opaque_corners = [c for c in corners if c[3] >= 16]
    target = opaque_corners[0]
    best_score = -1
    for c in opaque_corners:
        score = sum(
            1
            for other in opaque_corners
            if abs(c[0] - other[0]) <= tolerance
            and abs(c[1] - other[1]) <= tolerance
            and abs(c[2] - other[2]) <= tolerance
        )
        if score > best_score:
            best_score = score
            target = c

    visited = bytearray(width * height)
    queue: deque[Tuple[int, int]] = deque()

    def try_enqueue(x: int, y: int) -> None:
        idx = y * width + x
        if visited[idx]:
            return
        r, g, b, a = pixels[x, y]
        if a < 16 or (
            abs(r - target[0]) <= tolerance
            and abs(g - target[1]) <= tolerance
            and abs(b - target[2]) <= tolerance
        ):
            visited[idx] = 1
            queue.append((x, y))

    for x in range(width):
        try_enqueue(x, 0)
        if height > 1:
            try_enqueue(x, height - 1)
    for y in range(1, height - 1):
        try_enqueue(0, y)
        if width > 1:
            try_enqueue(width - 1, y)

    while queue:
        cx, cy = queue.popleft()
        pixels[cx, cy] = (0, 0, 0, 0)
        if cx > 0:
            try_enqueue(cx - 1, cy)
        if cx + 1 < width:
            try_enqueue(cx + 1, cy)
        if cy > 0:
            try_enqueue(cx, cy - 1)
        if cy + 1 < height:
            try_enqueue(cx, cy + 1)

    return rgba


def remove_background_image(
    input_path: Path,
    output_path: Path,
    *,
    use_rembg: bool = True,
    floodfill_tolerance: int = 28,
) -> Path:
    """Remove solid background into transparent RGBA PNG using rembg (ONNX) or flood-fill."""
    output_path.parent.mkdir(parents=True, exist_ok=True)
    raw_bytes = input_path.read_bytes()

    if use_rembg:
        try:
            from rembg import remove as rembg_remove
        except ImportError as exc:
            raise RuntimeError(
                "rembg/onnxruntime is not installed. Run: pip install -r WordSoulApi/tools/creature-factory/requirements.txt"
            ) from exc

        cleaned_bytes = rembg_remove(raw_bytes)
        with Image.open(BytesIO(cleaned_bytes)) as img:
            rgba = img.convert("RGBA")
            rgba.save(output_path, format="PNG", optimize=True)
        return output_path

    with Image.open(BytesIO(raw_bytes)) as img:
        rgba = remove_border_background_floodfill(img, tolerance=floodfill_tolerance)
        rgba.save(output_path, format="PNG", optimize=True)
    return output_path


def _opaque_bbox(img: Image.Image, alpha_threshold: int = 16) -> Optional[Tuple[int, int, int, int]]:
    alpha = img.convert("RGBA").getchannel("A")
    mask = alpha.point(lambda a: 255 if a >= alpha_threshold else 0)
    return mask.getbbox()


def normalize_square_asset(
    input_path: Path,
    output_path: Path,
    *,
    target_size: int = 512,
    padding_ratio: float = 0.06,
    anchor: str = "bottom",
) -> Tuple[int, int]:
    """Tightly crop transparent asset and place cleanly on a 1:1 RGBA square canvas."""
    output_path.parent.mkdir(parents=True, exist_ok=True)
    with Image.open(input_path) as raw:
        rgba = raw.convert("RGBA")
        bbox = _opaque_bbox(rgba)
        if bbox is None:
            canvas = Image.new("RGBA", (target_size, target_size), (0, 0, 0, 0))
            canvas.save(output_path, format="PNG", optimize=True)
            return target_size, target_size

        cropped = rgba.crop(bbox)
        pad = max(2, int(round(target_size * padding_ratio)))
        max_dim = max(1, target_size - pad * 2)
        scale = min(max_dim / cropped.width, max_dim / cropped.height)
        new_w = max(1, int(round(cropped.width * scale)))
        new_h = max(1, int(round(cropped.height * scale)))

        resized = cropped.resize((new_w, new_h), Image.Resampling.LANCZOS)
        canvas = Image.new("RGBA", (target_size, target_size), (0, 0, 0, 0))

        paste_x = (target_size - new_w) // 2
        if anchor == "bottom":
            paste_y = target_size - pad - new_h
        else:
            paste_y = (target_size - new_h) // 2

        canvas.paste(resized, (paste_x, paste_y), resized)
        canvas.save(output_path, format="PNG", optimize=True)
        return target_size, target_size


def _detect_horizontal_segments(
    rgba: Image.Image,
    frame_count: int = 6,
    alpha_threshold: int = 16,
) -> List[Tuple[int, int]]:
    """Detect N horizontal [x0, x1) segments via alpha column projection.

    Falls back cleanly to N equal-width columns if sprites touch or don't cleanly
    partition into exact `frame_count` separated islands.
    """
    width, height = rgba.size
    alpha = rgba.getchannel("A")
    alpha_data = alpha.tobytes()

    col_has_ink = [False] * width
    for x in range(width):
        has_ink = False
        for y in range(height):
            if alpha_data[y * width + x] >= alpha_threshold:
                has_ink = True
                break
        col_has_ink[x] = has_ink

    runs: List[Tuple[int, int]] = []
    in_run = False
    start = 0
    for x, active in enumerate(col_has_ink):
        if active and not in_run:
            in_run = True
            start = x
        elif not active and in_run:
            in_run = False
            if x - start >= max(2, width // (frame_count * 12)):
                runs.append((start, x))
    if in_run and width - start >= max(2, width // (frame_count * 12)):
        runs.append((start, width))

    # Merge tiny specks into nearest island until <= frame_count
    while len(runs) > frame_count:
        best_gap = 10**9
        best_i = 0
        for i in range(len(runs) - 1):
            gap = runs[i + 1][0] - runs[i][1]
            if gap < best_gap:
                best_gap = gap
                best_i = i
        runs[best_i] = (runs[best_i][0], runs[best_i + 1][1])
        runs.pop(best_i + 1)

    if len(runs) == frame_count:
        return runs

    # Fallback: divide active horizontal span into N equal columns
    first_x = next((x for x, v in enumerate(col_has_ink) if v), 0)
    last_x = width - next((x for x, v in enumerate(reversed(col_has_ink)) if v), 0)
    if last_x <= first_x:
        first_x, last_x = 0, width

    span = last_x - first_x
    segments: List[Tuple[int, int]] = []
    for i in range(frame_count):
        x0 = first_x + int(round(i * span / frame_count))
        x1 = first_x + int(round((i + 1) * span / frame_count))
        segments.append((x0, max(x0 + 1, x1)))
    return segments


def normalize_sprite_sheet_6x1(
    input_path: Path,
    output_path: Path,
    *,
    frame_count: int = 6,
    frame_size: int = 128,
    padding_ratio: float = 0.06,
) -> Tuple[int, int, int]:
    """Slice a horizontal transparent sprite sheet into N uniform square frames (6:1 strip).

    Uses a single shared scale factor across all frames and locks every frame to the
    same horizontal center and bottom baseline so idle loops never jitter in scale.
    Returns (strip_width, strip_height, frame_count).
    """
    output_path.parent.mkdir(parents=True, exist_ok=True)
    with Image.open(input_path) as raw:
        rgba = raw.convert("RGBA")
        segments = _detect_horizontal_segments(rgba, frame_count=frame_count)

        cropped_frames: List[Optional[Image.Image]] = []
        max_w = 1
        max_h = 1

        for x0, x1 in segments:
            slice_img = rgba.crop((x0, 0, x1, rgba.height))
            bbox = _opaque_bbox(slice_img)
            if bbox is None:
                cropped_frames.append(None)
                continue
            tight = slice_img.crop(bbox)
            max_w = max(max_w, tight.width)
            max_h = max(max_h, tight.height)
            cropped_frames.append(tight)

        pad = max(2, int(round(frame_size * padding_ratio)))
        usable = max(1, frame_size - pad * 2)
        global_scale = min(usable / max_w, usable / max_h)

        strip_w = frame_size * frame_count
        strip_h = frame_size
        strip = Image.new("RGBA", (strip_w, strip_h), (0, 0, 0, 0))

        for idx, frame in enumerate(cropped_frames):
            if frame is None:
                continue
            new_w = max(1, int(round(frame.width * global_scale)))
            new_h = max(1, int(round(frame.height * global_scale)))
            resized = frame.resize((new_w, new_h), Image.Resampling.LANCZOS)

            cell_x = idx * frame_size
            paste_x = cell_x + (frame_size - new_w) // 2
            paste_y = frame_size - pad - new_h
            strip.paste(resized, (paste_x, paste_y), resized)

        strip.save(output_path, format="PNG", optimize=True)
        return strip_w, strip_h, frame_count
