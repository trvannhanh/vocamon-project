# WordSoul Creature Factory (Python Pipeline)

End-to-end automated pipeline for generating original WordSoul creature evolution lines:
1. **Creature Line JSON** via Gemini Text API (`google-genai`)
2. **Full Body (1:1)**, **Portrait / UI Icon (1:1, Full as reference)**, and **6-Frame Horizontal Idle Sprite Sheet (21:9 / 3:1, Full as reference)** via Gemini Image API
3. **Transparent Background Removal** via `rembg` (`onnxruntime`) + **6:1 Sprite-Sheet Normalization** via `Pillow`
4. **Cloudinary Upload** + **WordSoul Bulk Import JSON** (`bulk-import-pets.json`) ready for `POST /api/pets/bulk-import`

## Setup

```powershell
cd d:\NhanhWorkspace\vocamon-project\WordSoulApi\tools\creature-factory
python -m venv .venv
.\.venv\Scripts\Activate.ps1
pip install -r requirements.txt
Copy-Item .env.example .env
# Fill in GEMINI_API_KEY and CLOUDINARY_* inside .env
```

> Both `.venv/` and `.env` are gitignored. The `wordsoul-admin` UI automatically detects `.venv\Scripts\python.exe` if present, otherwise falls back to system `python`.

## CLI Usage

```powershell
# Check environment & dependencies
python cli.py check-env

# Full auto pipeline (Data -> Full -> Portrait -> 6-Frame Sprite -> rembg -> Cloudinary -> Bulk JSON)
python cli.py run-all --request "Dòng sinh vật hệ Tide lấy cảm hứng từ rái cá suối và giọt nước cộng hưởng âm thanh (3 cấp tiến hóa)"

# Step-by-step mode
python cli.py generate-data --request "Cú mực thư viện hệ Aether (3 cấp)"
python cli.py generate-assets --run-id <run-id>
python cli.py generate-assets --run-id <run-id> --stage-index 0 --asset-type sprite
python cli.py upload --run-id <run-id>
```
