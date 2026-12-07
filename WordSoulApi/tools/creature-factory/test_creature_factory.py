"""Unit tests for the WordSoul Creature Factory Python pipeline."""

from __future__ import annotations

import json
from pathlib import Path
import sys
import tempfile
import unittest

from PIL import Image, ImageDraw

FACTORY_DIR = Path(__file__).resolve().parent
if str(FACTORY_DIR) not in sys.path:
    sys.path.insert(0, str(FACTORY_DIR))

from bulk_exporter import build_bulk_import_payload  # noqa: E402
from gemini_client import normalize_creature_line, strip_json_fences  # noqa: E402
from image_processing import (  # noqa: E402
    normalize_sprite_sheet_6x1,
    normalize_square_asset,
    remove_background_image,
)
from prompts import (  # noqa: E402
    build_data_prompt,
    build_full_image_prompt,
    build_portrait_image_prompt,
    build_sprite_sheet_prompt,
    build_vfx_clause,
)


class CreatureFactoryTests(unittest.TestCase):
    def test_prompts_vfx_clause_and_substitutions(self) -> None:
        self.assertEqual(build_vfx_clause(None), "")
        self.assertEqual(build_vfx_clause("null"), "")
        self.assertIn("glowing water droplets", build_vfx_clause("glowing water droplets"))

        creature = {
            "Name": "Rillpup",
            "VisualInputs": {
                "CONCEPT": "river otter pup",
                "STAGE_SCALE": "tiny chibi proportions",
                "BODY_SHAPE": "Round playful otter body",
                "KEY_FEATURES": "pearl whiskers, teardrop tail",
                "COLOR_PALETTE": "aqua blue, cream belly, navy fins",
                "ELEMENT_VFX": "floating dew drops",
                "PERSONALITY": "bright curious dot eyes",
                "IDLE_ACTION": "gentle breathing bounce and tail wag",
            },
        }
        full_p = build_full_image_prompt(creature)
        portrait_p = build_portrait_image_prompt(creature)
        sprite_p = build_sprite_sheet_prompt(creature)
        data_p = build_data_prompt("Tide otter line")

        self.assertIn("river otter pup", full_p)
        self.assertIn("Subtle integrated element detail: floating dew drops.", full_p)
        self.assertNotIn("{VFX_CLAUSE}", full_p)
        self.assertIn("UI bust icon", portrait_p)
        self.assertIn("gentle breathing bounce and tail wag", sprite_p)
        self.assertIn("Tide otter line", data_p)

    def test_normalize_creature_line_clamps_description_and_links_chain(self) -> None:
        fenced = "```json\n" + json.dumps([
            {
                "Name": "Rillpup",
                "Description": "A" * 350,
                "Rarity": "common",
                "PetType": "tide",
                "SecondaryType": None,
                "BaseForm": None,
                "NextEvolution": "Cascadeer",
                "VisualInputs": {"CONCEPT": "otter pup"},
            },
            {
                "Name": "Cascadeer",
                "Description": "Bản tiến hóa cấp 2 sống tại thác nước trong xanh.",
                "Rarity": "Rare",
                "PetType": "Tide",
                "SecondaryType": "Pulse",
                "BaseForm": None,
                "NextEvolution": None,
                "VisualInputs": {"CONCEPT": "stream otter guardian"},
            },
        ]) + "\n```"

        parsed = json.loads(strip_json_fences(fenced))
        normalized = normalize_creature_line(parsed)

        self.assertEqual(len(normalized), 2)
        self.assertLessEqual(len(normalized[0]["Description"]), 300)
        self.assertEqual(normalized[0]["Rarity"], "Common")
        self.assertEqual(normalized[0]["PetType"], "Tide")
        self.assertEqual(normalized[1]["BaseForm"], "Rillpup")
        self.assertEqual(normalized[0]["NextEvolution"], "Cascadeer")
        self.assertIsNone(normalized[1]["NextEvolution"])

    def test_floodfill_and_6x1_sprite_sheet_normalization(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_dir = Path(tmp)
            raw_strip = tmp_dir / "raw_strip.png"
            nobg_strip = tmp_dir / "nobg_strip.png"
            final_strip = tmp_dir / "final_6x1.png"

            # Synthetic 21:9 white-background horizontal sheet containing 6 distinct blue creatures
            img = Image.new("RGBA", (630, 270), (255, 255, 255, 255))
            draw = ImageDraw.Draw(img)
            for i in range(6):
                cx = 55 + i * 102
                cy = 150 - (i % 3) * 6
                draw.ellipse((cx - 28, cy - 34, cx + 28, cy + 34), fill=(40, 130, 210, 255))
                # Enclosed white eye must remain opaque after flood-fill!
                draw.ellipse((cx - 8, cy - 10, cx + 8, cy + 6), fill=(255, 255, 255, 255))
            img.save(raw_strip, format="PNG")

            remove_background_image(raw_strip, nobg_strip, use_rembg=False)
            strip_w, strip_h, frames = normalize_sprite_sheet_6x1(
                nobg_strip,
                final_strip,
                frame_count=6,
                frame_size=128,
            )

            self.assertEqual((strip_w, strip_h, frames), (768, 128, 6))
            with Image.open(final_strip) as out:
                self.assertEqual(out.size, (768, 128))
                self.assertEqual(out.getpixel((0, 0))[3], 0)
                for i in range(6):
                    cell = out.crop((i * 128, 0, (i + 1) * 128, 128))
                    self.assertIsNotNone(cell.getchannel("A").getbbox(), f"Frame {i + 1} should not be empty")

            # Also verify 1:1 square normalization
            square_out = tmp_dir / "square.png"
            w, h = normalize_square_asset(nobg_strip, square_out, target_size=256, anchor="bottom")
            self.assertEqual((w, h), (256, 256))

    def test_bulk_exporter_maps_evolution_keys_and_three_visual_slots(self) -> None:
        manifest = {
            "settings": {"spriteFrameCount": 6, "spriteFrameSize": 128, "spriteFps": 6},
            "creatures": [
                {
                    "Name": "Rillpup",
                    "Description": "Sinh vật suối nhỏ đáng yêu.",
                    "Rarity": "Common",
                    "PetType": "Tide",
                    "SecondaryType": None,
                    "BaseForm": None,
                    "NextEvolution": "Cascadeer",
                    "RequiredLevel": 1,
                },
                {
                    "Name": "Cascadeer",
                    "Description": "Dạng tiến hóa mạnh mẽ của Rillpup.",
                    "Rarity": "Rare",
                    "PetType": "Tide",
                    "SecondaryType": "Pulse",
                    "BaseForm": "Rillpup",
                    "NextEvolution": None,
                    "RequiredLevel": 12,
                },
            ],
            "assets": {
                "0": {
                    "full": {"cloudinaryUrl": "https://res.cloudinary.com/demo/image/upload/rillpup_base.png"},
                    "portrait": {"cloudinaryUrl": "https://res.cloudinary.com/demo/image/upload/rillpup_avatar.png"},
                    "sprite": {
                        "cloudinaryUrl": "https://res.cloudinary.com/demo/image/upload/rillpup_idle.png",
                        "frameCount": 6,
                        "frameWidth": 128,
                        "frameHeight": 128,
                        "fps": 6,
                    },
                },
                "1": {
                    "full": {"cloudinaryUrl": "https://res.cloudinary.com/demo/image/upload/cascadeer_base.png"},
                },
            },
        }

        payload = build_bulk_import_payload(manifest)
        self.assertEqual(len(payload), 2)
        self.assertEqual(payload[0]["tempKey"], "rillpup-s1")
        self.assertEqual(payload[0]["nextEvolutionKey"], "cascadeer-s2")
        self.assertEqual(payload[0]["avatarUrl"], "https://res.cloudinary.com/demo/image/upload/rillpup_avatar.png")
        self.assertEqual(payload[0]["idleSpriteUrl"], "https://res.cloudinary.com/demo/image/upload/rillpup_idle.png")
        self.assertEqual(payload[0]["idleSpriteFrameCount"], 6)
        self.assertEqual(payload[1]["baseFormKey"], "rillpup-s1")
        self.assertNotIn("avatarUrl", payload[1])


if __name__ == "__main__":
    unittest.main()
