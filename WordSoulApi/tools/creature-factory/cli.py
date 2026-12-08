"""Command-line interface for the WordSoul Creature Factory pipeline.

Can be executed standalone from a terminal or spawned by wordsoul-admin's Next.js API routes.
"""

from __future__ import annotations

import argparse
import json
from pathlib import Path
import sys
from typing import Any, Dict, Optional

from pipeline import (
    check_environment,
    emit_event,
    step_generate_assets,
    step_generate_data,
    step_upload_and_export,
)


def _read_optional_json_file(path_str: Optional[str]) -> Optional[Dict[str, Any]]:
    if not path_str:
        return None
    p = Path(path_str)
    if not p.exists():
        raise FileNotFoundError(f"Config JSON file not found: {path_str}")
    return json.loads(p.read_text(encoding="utf-8"))


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description="WordSoul Creature Factory CLI (Gemini + rembg + Cloudinary)")
    sub = parser.add_subparsers(dest="command", required=True)

    # check-env
    sub.add_parser("check-env", help="Verify Python packages and API key configuration.")

    # generate-data
    p_data = sub.add_parser("generate-data", help="Step 1: Generate creature evolution line JSON via Gemini.")
    p_data.add_argument("--request", default="", help="Creature line design request (optional; empty triggers Auto-Ideate).")
    p_data.add_argument("--run-id", default=None, help="Optional run ID.")
    p_data.add_argument("--config-json", default=None, help="Optional JSON file containing settings/templates.")

    # generate-assets
    p_assets = sub.add_parser("generate-assets", help="Steps 2-4: Generate images, remove backgrounds, normalize 6:1 strips.")
    p_assets.add_argument("--run-id", required=True, help="Existing run ID.")
    p_assets.add_argument("--stage-index", type=int, default=None, help="Optional 0-based stage index to regenerate.")
    p_assets.add_argument("--asset-type", choices=("all", "full", "portrait", "sprite"), default="all")
    p_assets.add_argument("--config-json", default=None, help="Optional JSON file with overrides.")

    # upload
    p_up = sub.add_parser("upload", help="Steps 5-6: Upload transparent PNGs to Cloudinary and export bulk-import-pets.json.")
    p_up.add_argument("--run-id", required=True, help="Existing run ID.")
    p_up.add_argument("--skip-cloudinary", action="store_true", help="Export JSON without uploading to Cloudinary.")
    p_up.add_argument("--config-json", default=None, help="Optional JSON file with credential overrides.")

    # run-all
    p_all = sub.add_parser("run-all", help="Full Auto: Generate Data -> Images -> Remove BG -> Cloudinary -> Bulk Import JSON.")
    p_all.add_argument("--request", default="", help="Creature line design request (optional; empty triggers Auto-Ideate).")
    p_all.add_argument("--run-id", default=None, help="Optional run ID.")
    p_all.add_argument("--skip-cloudinary", action="store_true", help="Skip Cloudinary upload (local transparent preview only).")
    p_all.add_argument("--config-json", default=None, help="Optional JSON file containing settings/templates.")

    return parser


def main(argv: Optional[list[str]] = None) -> int:
    parser = build_parser()
    args = parser.parse_args(argv)

    try:
        if args.command == "check-env":
            info = check_environment()
            sys.stdout.write(json.dumps(info, ensure_ascii=False, indent=2) + "\n")
            return 0

        cfg = _read_optional_json_file(getattr(args, "config_json", None)) or {}
        settings = cfg.get("settings")
        templates = cfg.get("templates")
        secrets = cfg.get("secrets") or {}

        if args.command == "generate-data":
            manifest = step_generate_data(
                request_text=args.request,
                run_id=args.run_id,
                settings=settings,
                templates=templates,
                gemini_api_key=secrets.get("geminiApiKey"),
            )
            emit_event("done", runId=manifest["runId"], status=manifest["status"])
            return 0

        if args.command == "generate-assets":
            manifest = step_generate_assets(
                run_id=args.run_id,
                stage_index=args.stage_index,
                asset_type=args.asset_type,
                settings_override=settings,
                templates_override=templates,
                gemini_api_key=secrets.get("geminiApiKey"),
            )
            emit_event("done", runId=manifest["runId"], status=manifest["status"])
            return 0

        if args.command == "upload":
            manifest = step_upload_and_export(
                run_id=args.run_id,
                skip_cloudinary=bool(args.skip_cloudinary),
                cloudinary_cloud_name=secrets.get("cloudinaryCloudName"),
                cloudinary_api_key=secrets.get("cloudinaryApiKey"),
                cloudinary_api_secret=secrets.get("cloudinaryApiSecret"),
            )
            emit_event("done", runId=manifest["runId"], status=manifest["status"])
            return 0

        if args.command == "run-all":
            manifest = step_generate_data(
                request_text=args.request,
                run_id=args.run_id,
                settings=settings,
                templates=templates,
                gemini_api_key=secrets.get("geminiApiKey"),
            )
            run_id = manifest["runId"]
            step_generate_assets(
                run_id=run_id,
                gemini_api_key=secrets.get("geminiApiKey"),
            )
            skip_cloud = bool(args.skip_cloudinary) or not bool((manifest.get("settings") or {}).get("uploadToCloudinary", True))
            manifest = step_upload_and_export(
                run_id=run_id,
                skip_cloudinary=skip_cloud,
                cloudinary_cloud_name=secrets.get("cloudinaryCloudName"),
                cloudinary_api_key=secrets.get("cloudinaryApiKey"),
                cloudinary_api_secret=secrets.get("cloudinaryApiSecret"),
            )
            emit_event("done", runId=manifest["runId"], status=manifest["status"])
            return 0

        parser.error(f"Unknown command: {args.command}")
        return 2
    except Exception as exc:
        emit_event("error", message=str(exc))
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
