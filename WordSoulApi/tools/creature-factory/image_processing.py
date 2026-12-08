"""Transparent background removal, despeckle cleanup, and anti-jitter sprite normalization."""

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


def despeckle_frame(
    frame: Image.Image,
    *,
    alpha_threshold: int = 24,
    min_area_ratio: float = 0.004,
    min_pixels: int = 12,
) -> Image.Image:
    """Remove tiny floating artifacts/debris via 4-connected alpha components.

    Preserves legitimate detached limbs (e.g., floating flame fists > ~1% of main body)
    while stripping stray specks, dust particles, and edge slivers leaked from adjacent cells.
    """
    rgba = frame.convert("RGBA").copy()
    width, height = rgba.size
    if width <= 0 or height <= 0:
        return rgba

    pixels = rgba.load()
    visited = bytearray(width * height)
    components: List[List[int]] = []

    for y in range(height):
        for x in range(width):
            idx = y * width + x
            if visited[idx]:
                continue
            if pixels[x, y][3] < alpha_threshold:
                # Zero out faint near-invisible alpha haze
                if pixels[x, y][3] > 0:
                    pixels[x, y] = (0, 0, 0, 0)
                visited[idx] = 1
                continue

            comp: List[int] = []
            q: deque[int] = deque([idx])
            visited[idx] = 1
            while q:
                cur = q.popleft()
                comp.append(cur)
                cy, cx = divmod(cur, width)
                if cx > 0:
                    ni = cur - 1
                    if not visited[ni] and pixels[cx - 1, cy][3] >= alpha_threshold:
                        visited[ni] = 1
                        q.append(ni)
                if cx + 1 < width:
                    ni = cur + 1
                    if not visited[ni] and pixels[cx + 1, cy][3] >= alpha_threshold:
                        visited[ni] = 1
                        q.append(ni)
                if cy > 0:
                    ni = cur - width
                    if not visited[ni] and pixels[cx, cy - 1][3] >= alpha_threshold:
                        visited[ni] = 1
                        q.append(ni)
                if cy + 1 < height:
                    ni = cur + width
                    if not visited[ni] and pixels[cx, cy + 1][3] >= alpha_threshold:
                        visited[ni] = 1
                        q.append(ni)
            components.append(comp)

    if not components:
        return rgba

    largest = max(len(c) for c in components)
    cutoff = max(min_pixels, int(round(largest * min_area_ratio)))

    for comp in components:
        if len(comp) < cutoff:
            for idx in comp:
                cy, cx = divmod(idx, width)
                pixels[cx, cy] = (0, 0, 0, 0)

    return rgba


def _opaque_bbox(img: Image.Image, alpha_threshold: int = 24) -> Optional[Tuple[int, int, int, int]]:
    alpha = img.convert("RGBA").getchannel("A")
    mask = alpha.point(lambda a: 255 if a >= alpha_threshold else 0)
    return mask.getbbox()


def _horizontal_center_of_mass(img: Image.Image, alpha_threshold: int = 64) -> float:
    """Compute horizontal center-of-mass X of opaque pixels so swaying tails don't jitter the body."""
    rgba = img.convert("RGBA")
    width, height = rgba.size
    alpha_bytes = rgba.getchannel("A").tobytes()
    total_w = 0
    weighted_x = 0
    for y in range(height):
        row_offset = y * width
        for x in range(width):
            a = alpha_bytes[row_offset + x]
            if a >= alpha_threshold:
                total_w += a
                weighted_x += x * a
    if total_w <= 0:
        return width / 2.0
    return weighted_x / total_w


def normalize_square_asset(
    input_path: Path,
    output_path: Path,
    *,
    target_size: int = 512,
    padding_ratio: float = 0.06,
    anchor: str = "bottom",
) -> Tuple[int, int]:
    """Despeckle, tightly crop transparent asset, and place cleanly on a 1:1 RGBA square canvas."""
    output_path.parent.mkdir(parents=True, exist_ok=True)
    with Image.open(input_path) as raw:
        cleaned = despeckle_frame(raw.convert("RGBA"))
        bbox = _opaque_bbox(cleaned)
        if bbox is None:
            canvas = Image.new("RGBA", (target_size, target_size), (0, 0, 0, 0))
            canvas.save(output_path, format="PNG", optimize=True)
            return target_size, target_size

        cropped = cleaned.crop(bbox)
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


def crop_upper_head_reference(
    input_path: Path,
    output_path: Path,
    *,
    top_fraction: float = 0.56,
    canvas_size: int = 512,
    padding_ratio: float = 0.08,
) -> Path:
    """Pre-crop the upper head/collar region of a transparent Full Body image for Portrait generation.

    Removing the lower torso, belly, arms, legs, and tail from the reference prevents image models
    from copying the entire full body or hallucinating body-doll/double-face artifacts.
    """
    output_path.parent.mkdir(parents=True, exist_ok=True)
    with Image.open(input_path) as raw:
        cleaned = despeckle_frame(raw.convert("RGBA"))
        bbox = _opaque_bbox(cleaned)
        if bbox is None:
            canvas = Image.new("RGB", (canvas_size, canvas_size), (255, 255, 255))
            canvas.save(output_path, format="PNG", optimize=True)
            return output_path

        x0, y0, x1, y1 = bbox
        body_h = max(1, y1 - y0)
        cut_y = y0 + max(1, int(round(body_h * max(0.35, min(0.75, top_fraction)))))
        upper = cleaned.crop((x0, y0, x1, cut_y))
        upper_bbox = _opaque_bbox(upper)
        if upper_bbox is not None:
            upper = upper.crop(upper_bbox)

        pad = max(8, int(round(canvas_size * padding_ratio)))
        usable = max(1, canvas_size - pad * 2)
        scale = min(usable / upper.width, usable / upper.height)
        nw = max(1, int(round(upper.width * scale)))
        nh = max(1, int(round(upper.height * scale)))
        resized = upper.resize((nw, nh), Image.Resampling.LANCZOS)

        canvas = Image.new("RGBA", (canvas_size, canvas_size), (255, 255, 255, 255))
        canvas.paste(resized, ((canvas_size - nw) // 2, (canvas_size - nh) // 2), resized)
        canvas.convert("RGB").save(output_path, format="PNG", optimize=True)
        return output_path


def _assemble_normalized_strip(
    frames_in_order: List[Optional[Image.Image]],
    output_path: Path,
    *,
    frame_size: int = 128,
    padding_ratio: float = 0.07,
) -> Tuple[int, int, int]:
    """Assemble cleaned cropped frames into an exact N:1 strip with shared scale & Center-of-Mass X lock."""
    frame_count = len(frames_in_order)
    pad = max(2, int(round(frame_size * padding_ratio)))
    usable = max(1, frame_size - pad * 2)

    # Compute tight crops + center-of-mass extents so no frame clips when CoM-centered
    prepared: List[Optional[Tuple[Image.Image, float]]] = []
    max_half_left = 1.0
    max_half_right = 1.0
    max_h = 1

    for raw_frame in frames_in_order:
        if raw_frame is None:
            prepared.append(None)
            continue
        cleaned = despeckle_frame(raw_frame)
        bbox = _opaque_bbox(cleaned)
        if bbox is None:
            prepared.append(None)
            continue
        tight = cleaned.crop(bbox)
        com_x = _horizontal_center_of_mass(tight)
        max_half_left = max(max_half_left, com_x)
        max_half_right = max(max_half_right, tight.width - com_x)
        max_h = max(max_h, tight.height)
        prepared.append((tight, com_x))

    # Shared uniform scale factor across all frames (zero scale jitter!)
    required_w = max(1.0, 2.0 * max(max_half_left, max_half_right))
    global_scale = min(usable / required_w, usable / max_h)

    strip_w = frame_size * frame_count
    strip_h = frame_size
    strip = Image.new("RGBA", (strip_w, strip_h), (0, 0, 0, 0))

    for idx, entry in enumerate(prepared):
        if entry is None:
            continue
        tight, com_x = entry
        new_w = max(1, int(round(tight.width * global_scale)))
        new_h = max(1, int(round(tight.height * global_scale)))
        resized = tight.resize((new_w, new_h), Image.Resampling.LANCZOS)

        scaled_com_x = com_x * global_scale
        cell_center_x = idx * frame_size + (frame_size / 2.0)
        paste_x = int(round(cell_center_x - scaled_com_x))
        # Clamp strictly within cell boundaries so pixels never bleed into adjacent frame
        min_x = idx * frame_size + 1
        max_x = (idx + 1) * frame_size - new_w - 1
        paste_x = max(min_x, min(max_x, paste_x))
        paste_y = frame_size - pad - new_h

        strip.paste(resized, (paste_x, paste_y), resized)

    output_path.parent.mkdir(parents=True, exist_ok=True)
    strip.save(output_path, format="PNG", optimize=True)
    return strip_w, strip_h, frame_count


def normalize_sprite_grid_2x2_to_pingpong_6x1(
    input_path: Path,
    output_path: Path,
    *,
    frame_size: int = 128,
    padding_ratio: float = 0.07,
) -> Tuple[int, int, int]:
    """Slice a 2x2 transparent grid (4 frames) and assemble a seamless 6-frame Ping-Pong strip [1,2,3,4,3,2]."""
    with Image.open(input_path) as raw:
        rgba = raw.convert("RGBA")
        mid_x = rgba.width // 2
        mid_y = rgba.height // 2

        quadrants: List[Optional[Image.Image]] = [
            rgba.crop((0, 0, mid_x, mid_y)),                # Frame 1: Top-Left
            rgba.crop((mid_x, 0, rgba.width, mid_y)),       # Frame 2: Top-Right
            rgba.crop((0, mid_y, mid_x, rgba.height)),      # Frame 3: Bottom-Left
            rgba.crop((mid_x, mid_y, rgba.width, rgba.height)),  # Frame 4: Bottom-Right
        ]

        # Ping-pong sequence: 1 -> 2 -> 3 -> 4 -> 3 -> 2 (seamless loop back to 1!)
        pingpong_frames = [
            quadrants[0],
            quadrants[1],
            quadrants[2],
            quadrants[3],
            quadrants[2],
            quadrants[1],
        ]
        return _assemble_normalized_strip(
            pingpong_frames,
            output_path,
            frame_size=frame_size,
            padding_ratio=padding_ratio,
        )


def _detect_horizontal_segments(
    rgba: Image.Image,
    frame_count: int = 6,
    alpha_threshold: int = 24,
) -> List[Tuple[int, int]]:
    """Detect N horizontal [x0, x1) segments via alpha column projection."""
    width, height = rgba.size
    alpha_data = rgba.getchannel("A").tobytes()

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
    padding_ratio: float = 0.07,
) -> Tuple[int, int, int]:
    """Slice a horizontal transparent sprite sheet into N uniform square frames (6:1 strip)."""
    with Image.open(input_path) as raw:
        rgba = raw.convert("RGBA")
        segments = _detect_horizontal_segments(rgba, frame_count=frame_count)
        slices: List[Optional[Image.Image]] = [
            rgba.crop((x0, 0, x1, rgba.height)) for x0, x1 in segments
        ]
        return _assemble_normalized_strip(
            slices,
            output_path,
            frame_size=frame_size,
            padding_ratio=padding_ratio,
        )
