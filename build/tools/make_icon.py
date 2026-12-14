"""Генерирует иконку DicomEcho: PNG нескольких размеров и ICO (PNG-кадры). Без внешних библиотек."""
# Использование: python3 build/tools/make_icon.py src/DicomEcho/Assets
import math, struct, sys, zlib

SS = 4  # суперсэмплинг для сглаживания

def shape_rgba(x, y):
    """Цвет в точке (x, y) в нормализованных координатах 0..1 (без сглаживания)."""
    # Скруглённый квадрат-фон
    r = 0.2; m = 0.03
    cx = min(max(x, m + r), 1 - m - r); cy = min(max(y, m + r), 1 - m - r)
    if (x - cx) ** 2 + (y - cy) ** 2 > r * r:
        return None
    # Источник «эха» слева по центру
    ox, oy = 0.29, 0.5
    dx, dy = x - ox, y - oy
    d = math.hypot(dx, dy)
    ang = abs(math.degrees(math.atan2(dy, dx)))
    white = (255, 255, 255, 255)
    if d <= 0.075:
        return white
    for radius in (0.2, 0.33, 0.46):
        if abs(d - radius) <= 0.04 and ang <= 45 and dx > 0:
            return white
    # Фон: вертикальный градиент синего
    t = y
    top, bottom = (33, 150, 243), (13, 71, 161)
    return tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)) + (255,)

def render(size):
    n = size * SS
    rows = []
    for py in range(size):
        row = bytearray()
        for px in range(size):
            acc = [0, 0, 0, 0]
            for sy in range(SS):
                for sx in range(SS):
                    c = shape_rgba((px * SS + sx + 0.5) / n, (py * SS + sy + 0.5) / n)
                    if c:
                        a = c[3]
                        acc[0] += c[0] * a; acc[1] += c[1] * a; acc[2] += c[2] * a; acc[3] += a
            k = SS * SS
            a = acc[3] / k
            if acc[3]:
                row += bytes((round(acc[0] / acc[3]), round(acc[1] / acc[3]), round(acc[2] / acc[3]), round(a)))
            else:
                row += b"\0\0\0\0"
        rows.append(bytes(row))
    raw = b"".join(b"\0" + r for r in rows)
    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))

def ico(pngs):
    header = struct.pack("<HHH", 0, 1, len(pngs))
    offset = 6 + 16 * len(pngs)
    entries, data = b"", b""
    for size, png in pngs:
        s = 0 if size >= 256 else size
        entries += struct.pack("<BBBBHHII", s, s, 0, 0, 1, 32, len(png), offset + len(data))
        data += png
    return header + entries + data

out = sys.argv[1]
sizes = [16, 24, 32, 48, 64, 128, 256]
pngs = [(s, render(s)) for s in sizes]
open(f"{out}/icon.ico", "wb").write(ico(pngs))
open(f"{out}/icon.png", "wb").write(dict(pngs)[256])
print("ok")
