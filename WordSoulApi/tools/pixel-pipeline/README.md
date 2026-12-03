# WordSoul Pixel Art Pipeline (`tools/pixel-pipeline`)

Script hậu kỳ tự động chuyển ảnh concept (từ AI hoặc vẽ nháp) thành asset 16-bit Pixel Art chuẩn [CONTENT_BIBLE.md](../../docs/CONTENT_BIBLE.md):

1. Tách nền phẳng bằng **border flood-fill** (không làm thủng chi tiết sáng bên trong sinh vật).
2. Khử viền bán trong suốt và ép đúng sàn kích thước (`16`, `32`, `48`, `64px`).
3. Lượng tử hóa màu (quantize) vào đúng bảng màu khóa (`endesga32`, `grimoire24`, `db32`).
4. Sinh tự động biến thể **Palette Swap** cho `OwnedPetVariant` (`dawn`, `dusk`, `gilded`, `verdant`, `crimson`).
5. Xuất file đúng quy ước đặt tên kèm `manifest.json` (có `sha256`, số màu, kích thước).

## Yêu cầu
- Python `>= 3.10` và `Pillow` (đã có sẵn trong môi trường phát triển).

## Cách dùng nhanh

```bash
# 1. Xử lý 1 Soulkin cấp 1 (32x32) + sinh 3 biến thể palette swap
python tools/pixel-pipeline/process_sprite.py raw/mote.png \
  --out artifacts/sprites/dailylife \
  --kind soulkin --slug mote --stage 1 --size 32 \
  --palette endesga32 --bg-color "#FF00FF" \
  --variants dawn,dusk,gilded

# 2. Xử lý Chân dung Thủ Hộ Vùng (64x64)
python tools/pixel-pipeline/process_sprite.py raw/alden.png \
  --out artifacts/sprites/wardens \
  --kind warden --slug dailylife --size 64 \
  --palette endesga32 --bg-color "#FF00FF"

# 3. Xử lý hàng loạt cả thư mục
python tools/pixel-pipeline/process_sprite.py raw/dailylife_s1/ \
  --batch --out artifacts/sprites/dailylife \
  --kind soulkin --stage 1 --size 32 --variants dawn,dusk
```

## Chạy kiểm thử

```bash
python -m unittest discover -s tools/pixel-pipeline -v
```
