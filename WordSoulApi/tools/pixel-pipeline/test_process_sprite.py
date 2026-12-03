"""Unit & CLI tests for the WordSoul Pixel Art Post-Processing Pipeline."""

from __future__ import annotations

import json
from pathlib import Path
import tempfile
import unittest

from PIL import Image, ImageDraw

from palettes import PALETTES
from process_sprite import (
    build_asset_filename,
    main,
    process_sprite,
)


def _create_sample_concept_image(path: Path, bg=(255, 0, 255)) -> None:
    """Create a 256x256 synthetic creature concept on a flat magenta backdrop."""
    img = Image.new("RGB", (256, 256), bg)
    draw = ImageDraw.Draw(img)
    # Dark brown outline & warm cream body
    draw.ellipse((48, 40, 208, 224), fill=(235, 185, 110), outline=(55, 35, 30), width=10)
    # Enclosed bright magenta-ish or white eye detail to ensure interior pixels survive flood-fill
    draw.ellipse((90, 96, 122, 128), fill=(255, 255, 255), outline=(40, 28, 36), width=4)
    draw.ellipse((142, 96, 174, 128), fill=(255, 255, 255), outline=(40, 28, 36), width=4)
    # Warm amber belly highlight
    draw.ellipse((86, 146, 170, 204), fill=(247, 130, 50))
    img.save(path, format="PNG")


class PixelPipelineTests(unittest.TestCase):
    def test_naming_convention_for_all_kinds(self) -> None:
        self.assertEqual(build_asset_filename("soulkin", "Hearth Owl", stage=3, variant="base"), "soulkin_hearth_owl_s3_base.png")
        self.assertEqual(build_asset_filename("soulkin", "mote", stage=1, variant="dawn"), "soulkin_mote_s1_dawn.png")
        self.assertEqual(build_asset_filename("warden", "DailyLife"), "warden_dailylife_portrait.png")
        self.assertEqual(build_asset_filename("seal", "DailyLife"), "seal_dailylife.png")
        self.assertEqual(build_asset_filename("icon", "wax_seal"), "icon_wax_seal.png")

    def test_process_soulkin_enforces_grid_palette_alpha_and_variants(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            raw_path = tmp_path / "mote_raw.png"
            out_dir = tmp_path / "out"
            _create_sample_concept_image(raw_path)

            assets = process_sprite(
                raw_path,
                out_dir,
                kind="soulkin",
                slug="mote",
                stage=1,
                size=32,
                palette="endesga32",
                bg_color=(255, 0, 255),
                variants=("dawn", "dusk", "gilded"),
            )

            self.assertEqual(len(assets), 4)
            self.assertEqual(
                [a.filename for a in assets],
                [
                    "soulkin_mote_s1_base.png",
                    "soulkin_mote_s1_dawn.png",
                    "soulkin_mote_s1_dusk.png",
                    "soulkin_mote_s1_gilded.png",
                ],
            )

            allowed_palette = set(PALETTES["endesga32"])
            shas = set()
            for asset in assets:
                shas.add(asset.sha256)
                with Image.open(asset.path) as img:
                    self.assertEqual(img.size, (32, 32))
                    self.assertEqual(img.mode, "RGBA")
                    # Corners must be fully transparent after background removal
                    self.assertEqual(img.getpixel((0, 0))[3], 0)
                    self.assertEqual(img.getpixel((31, 0))[3], 0)
                    # Every pixel must have hard alpha (0 or 255) and belong strictly to Endesga 32
                    opaque_count = 0
                    pixels_iter = (
                        img.get_flattened_data()
                        if hasattr(img, "get_flattened_data")
                        else img.getdata()
                    )
                    for r, g, b, a in pixels_iter:
                        self.assertIn(a, (0, 255))
                        if a == 255:
                            opaque_count += 1
                            self.assertIn((r, g, b), allowed_palette)
                    self.assertGreater(opaque_count, 100)

            # Variants must produce distinct visual outputs from base
            self.assertGreaterEqual(len(shas), 3)

    def test_cli_generates_warden_portrait_and_manifest(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            raw_path = tmp_path / "alden.png"
            out_dir = tmp_path / "wardens"
            _create_sample_concept_image(raw_path)

            exit_code = main([
                str(raw_path),
                "--out", str(out_dir),
                "--kind", "warden",
                "--slug", "dailylife",
                "--size", "64",
                "--palette", "grimoire24",
                "--bg-color", "#FF00FF",
            ])
            self.assertEqual(exit_code, 0)

            manifest_file = out_dir / "manifest.json"
            self.assertTrue(manifest_file.exists())
            data = json.loads(manifest_file.read_text(encoding="utf-8"))
            self.assertEqual(data["assetCount"], 1)
            self.assertEqual(data["assets"][0]["filename"], "warden_dailylife_portrait.png")
            self.assertEqual(data["assets"][0]["width"], 64)
            self.assertEqual(data["assets"][0]["height"], 64)


if __name__ == "__main__":
    unittest.main()
