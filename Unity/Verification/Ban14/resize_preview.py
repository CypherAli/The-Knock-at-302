# Bản 14: tạo bản thu nhỏ của ảnh nghiệm thu để xem nhanh (ảnh gốc 1280x1280 vượt giới hạn xem ảnh).
from PIL import Image
import os

OUT = os.path.join(os.environ.get("TEMP", "."), "ban14")
os.makedirs(OUT, exist_ok=True)
HERE = os.path.dirname(os.path.abspath(__file__))
for name in os.listdir(HERE):
    if not name.startswith("shot_") or not name.endswith(".png"):
        continue
    im = Image.open(os.path.join(HERE, name)).convert("RGB")
    im.thumbnail((900, 900))
    dst = os.path.join(OUT, name.replace(".png", ".jpg"))
    im.save(dst, quality=88)
    print(name, im.size, "->", dst)
