import math
import os
import struct
import zlib
OUT_DIR = r"C:\IndusBuilderSimulator\Assets\Art\UI"
def write_png(path, w, h, rgba):
    raw = bytearray()
    for y in range(h):
        raw.append(0)
        start = y * w * 4
        raw.extend(rgba[start:start + w * 4])
    def chunk(tag, data):
        crc = zlib.crc32(tag + data) & 0xFFFFFFFF
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", crc)
    ihdr = struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)
    idat = zlib.compress(bytes(raw), 9)
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n")
        f.write(chunk(b"IHDR", ihdr))
        f.write(chunk(b"IDAT", idat))
        f.write(chunk(b"IEND", b""))
def make_canvas(w, h):
    return bytearray(w * h * 4)
def set_px(buf, w, h, x, y, r, g, b, a):
    if 0 <= x < w and 0 <= y < h:
        idx = (y * w + x) * 4
        old_a = buf[idx + 3] / 255.0
        new_a = max(0.0, min(1.0, a))
        out_a = new_a + old_a * (1.0 - new_a)
        if out_a > 1e-4:
            buf[idx] = int(max(0, min(255, (r * new_a + buf[idx] * old_a * (1.0 - new_a)) / out_a)))
            buf[idx + 1] = int(max(0, min(255, (g * new_a + buf[idx + 1] * old_a * (1.0 - new_a)) / out_a)))
            buf[idx + 2] = int(max(0, min(255, (b * new_a + buf[idx + 2] * old_a * (1.0 - new_a)) / out_a)))
            buf[idx + 3] = int(max(0, min(255, out_a * 255)))
def draw_sdf(buf, w, h, fn, aa=1.5):
    for y in range(h):
        for x in range(w):
            d = fn(x + 0.5, y + 0.5)
            a = max(0.0, min(1.0, (0.5 - d) / aa + 0.5))
            if a > 0.0:
                set_px(buf, w, h, x, y, 255, 255, 255, a)
def build_health():
    w = h = 64
    buf = make_canvas(w, h)
    def sdf(x, y):
        nx = (x - 32.0) / 14.0
        ny = (34.0 - y) / 14.0
        d_box = max(abs(x - 32.0) - 6.0, abs(y - 32.0) - 18.0)
        d_box2 = max(abs(x - 32.0) - 18.0, abs(y - 32.0) - 6.0)
        return min(d_box, d_box2)
    draw_sdf(buf, w, h, sdf)
    write_png(os.path.join(OUT_DIR, "ui_health.png"), w, h, buf)
def build_hunger():
    w = h = 64
    buf = make_canvas(w, h)
    def sdf(x, y):
        cx, cy = 32.0, 29.0
        dx, dy = (x - cx) / 15.0, (y - cy) / 12.0
        bulb = (math.sqrt(dx * dx + dy * dy) - 1.0) * 13.0
        t = max(0.0, min(1.0, (y - 34.0) / 16.0))
        bx = 32.0 + t * 11.0
        by = 34.0 + t * 16.0
        stem = math.hypot(x - bx, y - by) - (5.0 - t * 1.4)
        knob1 = math.hypot(x - 45.0, y - 47.0) - 4.2
        knob2 = math.hypot(x - 40.5, y - 51.5) - 4.2
        return min(bulb, stem, knob1, knob2)
    draw_sdf(buf, w, h, sdf)
    write_png(os.path.join(OUT_DIR, "ui_hunger.png"), w, h, buf)
def build_thirst():
    w = h = 64
    buf = make_canvas(w, h)
    def sdf(x, y):
        if y < 38.0:
            t = max(0.0, min(1.0, (y - 12.0) / 26.0))
            half_w = t * 15.5
            return abs(x - 32.0) - half_w if y >= 11.0 else math.hypot(x - 32.0, y - 12.0)
        return math.hypot(x - 32.0, y - 37.5) - 15.5
    draw_sdf(buf, w, h, sdf)
    write_png(os.path.join(OUT_DIR, "ui_thirst.png"), w, h, buf)
def build_armor():
    w = h = 64
    buf = make_canvas(w, h)
    def sdf(x, y):
        if y < 13.0:
            return 13.0 - y
        if y > 54.0:
            return y - 54.0
        t = max(0.0, min(1.0, (y - 14.0) / 40.0))
        half_w = 18.0 * (1.0 - (t ** 2.1)) + 1.0
        return abs(x - 32.0) - half_w
    draw_sdf(buf, w, h, sdf)
    write_png(os.path.join(OUT_DIR, "ui_armor.png"), w, h, buf)
def build_warmth():
    w = h = 64
    buf = make_canvas(w, h)
    def sdf(x, y):
        bulb = math.hypot(x - 32.0, y - 43.0) - 11.0
        stem = max(abs(x - 32.0) - 5.2, max(12.0 - y, y - 40.0))
        return min(bulb, stem)
    draw_sdf(buf, w, h, sdf)
    write_png(os.path.join(OUT_DIR, "ui_warmth.png"), w, h, buf)
def build_panel_9slice():
    w = h = 32
    r = 4.0
    buf = make_canvas(w, h)
    for y in range(h):
        for x in range(w):
            px = abs((x + 0.5) - w * 0.5) - (w * 0.5 - r)
            py = abs((y + 0.5) - h * 0.5) - (h * 0.5 - r)
            d = math.hypot(max(px, 0.0), max(py, 0.0)) + min(max(px, py), 0.0) - r
            outer_a = max(0.0, min(1.0, 0.5 - d))
            if outer_a > 0.0:
                is_border = d > -1.35
                if is_border:
                    set_px(buf, w, h, x, y, 82, 88, 92, outer_a * 0.92)
                else:
                    set_px(buf, w, h, x, y, 22, 24, 26, outer_a * 0.93)
    write_png(os.path.join(OUT_DIR, "ui_panel_9slice.png"), w, h, buf)
def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    build_health()
    build_hunger()
    build_thirst()
    build_armor()
    build_warmth()
    build_panel_9slice()
    print("UI_ICONS_COMPLETE")
if __name__ == "__main__":
    main()
