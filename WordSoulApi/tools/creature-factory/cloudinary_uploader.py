"""Cloudinary upload helper for Creature Factory transparent assets."""

from __future__ import annotations

from pathlib import Path
import re
from typing import Any, Dict, Optional

from image_processing import sha256_file


def sanitize_slug(value: str) -> str:
    slug = re.sub(r"[^a-z0-9]+", "-", value.strip().lower()).strip("-")
    return slug or "creature"


class CloudinaryAssetUploader:
    def __init__(
        self,
        cloud_name: str,
        api_key: str,
        api_secret: str,
        base_folder: str = "pets/factory",
    ) -> None:
        if not (cloud_name and api_key and api_secret):
            raise ValueError(
                "Cloudinary credentials are incomplete. Set CLOUDINARY_CLOUD_NAME, CLOUDINARY_API_KEY, and CLOUDINARY_API_SECRET."
            )
        try:
            import cloudinary
            import cloudinary.uploader
        except ImportError as exc:
            raise RuntimeError(
                "cloudinary package is not installed. Run: pip install -r WordSoulApi/tools/creature-factory/requirements.txt"
            ) from exc

        cloudinary.config(
            cloud_name=cloud_name.strip(),
            api_key=api_key.strip(),
            api_secret=api_secret.strip(),
            secure=True,
        )
        self._uploader = cloudinary.uploader
        self.base_folder = (base_folder or "pets/factory").strip("/")

    def upload_png(
        self,
        file_path: Path,
        *,
        run_slug: str,
        creature_slug: str,
        slot_suffix: str,
    ) -> Dict[str, Any]:
        if not file_path.exists():
            raise FileNotFoundError(f"Asset file not found: {file_path}")

        short_run = sanitize_slug(run_slug)[:16]
        short_creature = sanitize_slug(creature_slug)[:24]
        public_id = f"{short_run}/{short_creature}_{slot_suffix}"

        res = self._uploader.upload(
            str(file_path),
            folder=self.base_folder,
            public_id=public_id,
            overwrite=True,
            invalidate=True,
            resource_type="image",
            format="png",
        )
        secure_url: Optional[str] = res.get("secure_url")
        if not secure_url:
            raise RuntimeError(f"Cloudinary upload returned no secure_url for {file_path.name}")

        return {
            "url": secure_url,
            "publicId": res.get("public_id"),
            "bytes": int(res.get("bytes") or file_path.stat().st_size),
            "sha256": sha256_file(file_path),
        }
