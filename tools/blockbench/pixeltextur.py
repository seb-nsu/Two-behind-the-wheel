#!/usr/bin/env python3
"""
Pixeltexturen für die Blockbench-Modelle (Grafikplan Schritt 5, 09.12.2026).

Bisher bekam jede Würfelfläche genau ein Palettenpixel (einfarbig). Hier bekommt jede Fläche ihre eigene Kachel im
Texturatlas, 1 Pixel pro Blockbench-Einheit (16 px pro Meter, wie in der Art-Bible), gemalt nur mit den 32
Palettenfarben:

- Kante: 1 px Rand in der dunkleren Stufe der Grundfarbe (Platten, Bretter, Nähte lesen sich auch von oben).
- Licht von oben: Seitenflächen haben oben eine helle Pixelreihe, Unterseiten sind eine Stufe dunkler.
- Stoff je Material (nach der Grundfarbe): Holz bekommt Maserung, Metall/Lack einen schrägen Glanzstreifen, Stoff und
  Haut ein ruhiges Dithermuster, Reifen Profil, Glas einen Spiegelstreifen.
- Ruhige Flächen: Würfel mit "mat": "ruhig" (z. B. der Kunde, Gutachten 11.12.) bekommen nur Kante und Licht von oben,
  kein Dither und keinen Glanzstreifen. Große Figuren wirken mit Muster auf jeder Fläche unruhig und gesprenkelt.
- Namen helfen nach: Würfel mit „fenster“, „scheibe“, „glas“ sind Glas, mit „rad“, „reifen“ Reifen, mit „brett“,
  „latte“, „holz“, „planke“ Holz, mit „auge“, „pupille“, „licht“, „funke“ bleiben einfarbig (kleine Akzente).

Das Muster hängt nur von Name, Farbe und Größe ab (kein Zufall pro Lauf), also ergibt jeder Lauf dieselbe Datei.
Benutzt wird es von tools/blockbench/pixeltexturen.py; die einzelnen Modell-Skripte bleiben unverändert.
"""
import base64
import hashlib
import json
import struct
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PALETTE = (ROOT / "docs" / "art" / "two-palette-32.hex").read_text().split()
RGB = [tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) for h in PALETTE]

MAX_TILE = 48       # größere Flächen werden auf diese Kantenlänge gestaucht (Texeldichte sinkt dort leicht)
ATLAS_W = 256


def _lum(c):
    return 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]


def _nearest(target, exclude=()):
    best, bd = None, 1e18
    for i, c in enumerate(RGB):
        if i in exclude:
            continue
        d = sum((a - b) ** 2 for a, b in zip(c, target))
        if d < bd:
            best, bd = i, d
    return best


def shades(idx):
    """Dunkle und helle Stufe einer Palettenfarbe: nächste andere Palettenfarbe zu ×0,72 bzw. heller Richtung Weiß."""
    c = RGB[idx]
    dark = _nearest(tuple(v * 0.7 for v in c), exclude=(idx,))
    light = _nearest(tuple(v + (255 - v) * 0.45 for v in c), exclude=(idx,))
    # Nie heller als hell bzw. dunkler als dunkel tauschen (bei sehr hellen oder dunklen Farben).
    if _lum(RGB[dark]) > _lum(c):
        dark = _nearest(tuple(v * 0.5 for v in c), exclude=(idx,))
    if _lum(RGB[light]) < _lum(c):
        light = idx
    return dark, light


WOOD = {"8c5a3c", "c4895a", "5a3a2a", "b5762a"}
METAL = {"a8a2b3", "e3dfe8", "6b6478"}
GLASS = {"9fc2ff", "c8ecff", "6cc4f0", "8fe0d6"}
DARK = {"1a1423", "3b3346"}


def material(name, hexcolor):
    n = name.lower()
    if any(k in n for k in ("auge", "pupille", "licht", "funke", "knopf", "nase", "mund", "zahn", "kirsche", "punkt")):
        return "flat"
    if any(k in n for k in ("fenster", "scheibe", "glas", "spiegel", "visier", "brille")):
        return "glass"
    if any(k in n for k in ("rad", "reifen")) and not any(k in n for k in ("felge", "radkappe")):
        return "tyre"
    if any(k in n for k in ("brett", "latte", "holz", "planke", "steg", "kiste", "stamm", "zaun")):
        return "wood"
    if hexcolor in WOOD:
        return "wood"
    if hexcolor in GLASS:
        return "glass"
    if hexcolor in METAL:
        return "metal"
    if hexcolor in DARK:
        return "dark"
    return "paint"


def _hash(*parts):
    return int.from_bytes(hashlib.blake2s("|".join(map(str, parts)).encode(), digest_size=4).digest(), "little")


def paint_tile(w, h, idx, kind, face, seed):
    """Kachel w×h als Liste von Palettenindizes (Zeilen von oben nach unten)."""
    dark, light = shades(idx)
    px = [[idx] * w for _ in range(h)]
    if kind == "flat" or w < 2 or h < 2:
        return px
    side = face in ("north", "south", "east", "west")
    if face == "down":
        return [[dark] * w for _ in range(h)]

    def put(x, y, c):
        if 0 <= x < w and 0 <= y < h:
            px[y][x] = c

    if kind == "wood":
        # Maserung: waagrechte Linien mit Lücken, versetzt je Brett.
        step = 3 if h >= 6 else 2
        for y in range(1, h - 1):
            if (y + seed) % step != 0:
                continue
            gap = _hash(seed, y) % max(3, w)
            for x in range(w):
                if (x - gap) % max(5, w // 2 + 1) not in (0, 1):
                    put(x, y, dark)
        for k in range(max(1, w * h // 40)):  # Astlöcher
            hx = _hash(seed, "ast", k)
            put(hx % w, (hx >> 8) % h, dark)
    elif kind == "metal" or kind == "paint":
        # Ruhiges Dither für Lack, ein schräger Glanzstreifen über größeren Flächen.
        for y in range(h):
            for x in range(w):
                if (x * 3 + y * 5 + seed) % 11 == 0 and kind == "paint" and w * h >= 24 and 60 < _lum(RGB[idx]) < 215:
                    put(x, y, dark)
        if w >= 6 and h >= 4:
            off = _hash(seed, "glanz") % max(1, w // 2)
            for y in range(h):
                x = off + (h - 1 - y)
                put(x, y, light)
                if kind == "metal":
                    put(x + 1, y, light)
    elif kind == "glass":
        for y in range(h):
            x = w // 3 + (h - 1 - y)
            put(x, y, light)
            put(x + 1, y, light)
            put(x + 4, y, light)
    elif kind == "tyre":
        for y in range(h):
            for x in range(w):
                if (x + (y // 2) * 2) % 4 < 2 and (x % 4 == 0 or y % 3 == 0):
                    put(x, y, dark)
    elif kind == "ruhig":
        pass
    elif kind == "dark":
        for y in range(h):
            for x in range(w):
                if (x * 7 + y * 3 + seed) % 13 == 0:
                    put(x, y, light)

    # Kante und Licht von oben (nach dem Muster, damit sie obenauf liegen).
    if w >= 4 and h >= 4 and kind not in ("glass",):
        for x in range(w):
            put(x, h - 1, dark)
            put(x, 0, light if side else dark)
        for y in range(h):
            put(0, y, dark)
            put(w - 1, y, dark)
    elif side and h >= 3:
        for x in range(w):
            put(x, 0, light)
    return px


def face_size(c, face):
    """Pixelmaße einer Fläche (Breite, Höhe) aus den Würfelmaßen in Blockbench-Einheiten."""
    dx = abs(c["to"][0] - c["from"][0])
    dy = abs(c["to"][1] - c["from"][1])
    dz = abs(c["to"][2] - c["from"][2])
    w, h = {"north": (dx, dy), "south": (dx, dy), "east": (dz, dy), "west": (dz, dy), "up": (dx, dz), "down": (dx, dz)}[face]
    clamp = lambda v: max(1, min(MAX_TILE, int(round(v))))
    return clamp(w), clamp(h)


FACE_ORDER = ("north", "south", "east", "west", "up", "down")


class Atlas:
    """Regal-Packer: Kacheln zeilenweise, Atlas 256 breit, Höhe auf Zweierpotenz aufgerundet."""

    def __init__(self):
        self.tiles = []      # (x, y, w, h, pixels)
        self.x = self.y = self.row = 0

    def add(self, pixels):
        h, w = len(pixels), len(pixels[0])
        # 1 px Rand um jede Kachel (Randfarbe wiederholt), damit Nachbarn beim Abtasten nicht durchscheinen.
        pw, ph = w + 2, h + 2
        if self.x + pw > ATLAS_W:
            self.x, self.y, self.row = 0, self.y + self.row, 0
        x, y = self.x, self.y
        self.tiles.append((x + 1, y + 1, w, h, pixels))
        self.x += pw
        self.row = max(self.row, ph)
        return x + 1, y + 1, w, h

    def size(self):
        hgt = 1
        while hgt < self.y + self.row:
            hgt *= 2
        return ATLAS_W, hgt

    def png(self):
        W, H = self.size()
        img = [[(0, 0, 0, 0)] * W for _ in range(H)]
        for x, y, w, h, pixels in self.tiles:
            for ty in range(-1, h + 1):
                for tx in range(-1, w + 1):
                    c = RGB[pixels[min(max(ty, 0), h - 1)][min(max(tx, 0), w - 1)]]
                    img[y + ty][x + tx] = (*c, 255)
        return encode_png(img)


def encode_png(rows):
    h, w = len(rows), len(rows[0])
    raw = b"".join(b"\x00" + bytes(v for px in row for v in px) for row in rows)

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def decode_png(data):
    """Kleiner PNG-Leser (8 bit, RGB/RGBA/Palette ohne Interlace) für die Eiswagen-Texturen."""
    assert data[:8] == b"\x89PNG\r\n\x1a\n"
    pos, idat, plte = 8, b"", None
    while pos < len(data):
        ln, tag = struct.unpack(">I4s", data[pos:pos + 8])
        body = data[pos + 8:pos + 8 + ln]
        if tag == b"IHDR":
            w, h, depth, ctype = struct.unpack(">IIBB", body[:10])
        elif tag == b"PLTE":
            plte = [tuple(body[i:i + 3]) for i in range(0, len(body), 3)]
        elif tag == b"IDAT":
            idat += body
        elif tag == b"IEND":
            break
        pos += 12 + ln
    bpp = {2: 3, 6: 4, 3: 1, 0: 1, 4: 2}[ctype]
    raw = zlib.decompress(idat)
    stride = w * bpp
    out, prev = [], bytearray(stride)
    for y in range(h):
        f = raw[y * (stride + 1)]
        line = bytearray(raw[y * (stride + 1) + 1:(y + 1) * (stride + 1)])
        for i in range(stride):
            a = line[i - bpp] if i >= bpp else 0
            b = prev[i]
            c = prev[i - bpp] if i >= bpp else 0
            if f == 1:
                line[i] = (line[i] + a) & 255
            elif f == 2:
                line[i] = (line[i] + b) & 255
            elif f == 3:
                line[i] = (line[i] + (a + b) // 2) & 255
            elif f == 4:
                p = a + b - c
                pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                line[i] = (line[i] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        row = []
        for x in range(w):
            px = line[x * bpp:(x + 1) * bpp]
            if ctype == 3:
                row.append(plte[px[0]])
            elif ctype in (0, 4):
                row.append((px[0],) * 3)
            else:
                row.append(tuple(px[:3]))
        out.append(row)
        prev = line
    return out


def textured(name, cubes):
    """Atlas und UVs (in Pixeln) je Würfel und Fläche."""
    atlas = Atlas()
    uvs = []
    for k, c in enumerate(cubes):
        idx = PALETTE.index(c["color"])
        kind = c.get("mat") or material(c["name"], c["color"])
        seed = _hash(name, c["name"], k) % 97
        per_face = {}
        for face in FACE_ORDER:
            w, h = face_size(c, face)
            per_face[face] = atlas.add(paint_tile(w, h, idx, kind, face, seed))
        uvs.append(per_face)
    return atlas, uvs


# Flächen eines Würfels wie in gegner_blockouts.FACES, mit Namen und UV-Ecken (u nach rechts, v nach unten = oben im Bild).
FACES = [
    ("north", (0, 0, -1), [(1, 0, 0), (0, 0, 0), (0, 1, 0), (1, 1, 0)]),
    ("south", (0, 0, 1), [(0, 0, 1), (1, 0, 1), (1, 1, 1), (0, 1, 1)]),
    ("east", (1, 0, 0), [(1, 0, 1), (1, 0, 0), (1, 1, 0), (1, 1, 1)]),
    ("west", (-1, 0, 0), [(0, 0, 0), (0, 0, 1), (0, 1, 1), (0, 1, 0)]),
    ("up", (0, 1, 0), [(0, 1, 1), (1, 1, 1), (1, 1, 0), (0, 1, 0)]),
    ("down", (0, -1, 0), [(0, 0, 0), (1, 0, 0), (1, 0, 1), (0, 0, 1)]),
]
# Ecken 0..3 der Fläche → (u, v) in der Kachel: unten links, unten rechts, oben rechts, oben links.
CORNER_UV = [(0, 1), (1, 1), (1, 0), (0, 0)]


def glb(name, cubes):
    """Wie gegner_blockouts.glb, aber mit Atlas und Kachel-UVs."""
    atlas, uvs = textured(name, cubes)
    W, H = atlas.size()
    pos, nrm, uv, idx = [], [], [], []
    for c, per_face in zip(cubes, uvs):
        lo = [v / 16 for v in c["from"]]
        hi = [v / 16 for v in c["to"]]
        for face, n, corners in FACES:
            x, y, w, h = per_face[face]
            base = len(pos)
            for corner, (cu, cv) in zip(corners, CORNER_UV):
                pos.append([hi[i] if corner[i] else lo[i] for i in range(3)])
                nrm.append(list(n))
                uv.append([(x + cu * w) / W, (y + cv * h) / H])
            idx += [base, base + 1, base + 2, base, base + 2, base + 3]
    png = atlas.png()
    return _pack_glb(pos, nrm, uv, idx, png), png, (W, H), uvs


def _pack_glb(pos, nrm, uv, idx, png):
    blob = bytearray()

    def add(data, fmt):
        off = len(blob)
        blob.extend(b"".join(struct.pack(fmt, *row) if isinstance(row, list) else struct.pack(fmt, row) for row in data))
        while len(blob) % 4:
            blob.append(0)
        return off, len(blob) - off

    big = len(pos) > 65535
    views, accessors = [], []
    for data, fmt, comp, typ, target in ((pos, "<3f", 5126, "VEC3", 34962), (nrm, "<3f", 5126, "VEC3", 34962),
                                         (uv, "<2f", 5126, "VEC2", 34962),
                                         (idx, "<I" if big else "<H", 5125 if big else 5123, "SCALAR", 34963)):
        off, length = add(data, fmt)
        views.append({"buffer": 0, "byteOffset": off, "byteLength": length, "target": target})
        acc = {"bufferView": len(views) - 1, "componentType": comp, "count": len(data), "type": typ}
        if data is pos:
            acc["min"] = [min(p[i] for p in pos) for i in range(3)]
            acc["max"] = [max(p[i] for p in pos) for i in range(3)]
        accessors.append(acc)
    off = len(blob)
    blob.extend(png)
    while len(blob) % 4:
        blob.append(0)
    views.append({"buffer": 0, "byteOffset": off, "byteLength": len(png)})
    gltf = {
        "asset": {"version": "2.0", "generator": "tools/blockbench/pixeltextur.py"},
        "scene": 0, "scenes": [{"nodes": [0]}], "nodes": [{"name": "modell", "mesh": 0}],
        "meshes": [{"name": "modell", "primitives": [{"attributes": {"POSITION": 0, "NORMAL": 1, "TEXCOORD_0": 2}, "indices": 3, "material": 0}]}],
        "materials": [{"name": "pixeltextur", "pbrMetallicRoughness": {"baseColorTexture": {"index": 0}, "metallicFactor": 0, "roughnessFactor": 1}}],
        "textures": [{"source": 0, "sampler": 0}], "samplers": [{"magFilter": 9728, "minFilter": 9728}],
        "images": [{"bufferView": len(views) - 1, "mimeType": "image/png"}],
        "bufferViews": views, "accessors": accessors, "buffers": [{"byteLength": len(blob)}],
    }
    js = json.dumps(gltf, separators=(",", ":")).encode()
    while len(js) % 4:
        js += b" "
    out = struct.pack("<III", 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(blob))
    out += struct.pack("<II", len(js), 0x4E4F534A) + js
    out += struct.pack("<II", len(blob), 0x004E4942) + bytes(blob)
    return out


def bbmodel(name, cubes, model_fn):
    """Blockbench-Datei mit dem Atlas als Textur und Flächen-UVs in Pixeln (in Blockbench direkt weiter bemalbar)."""
    data = model_fn(name, cubes)
    atlas, uvs = textured(name, cubes)
    W, H = atlas.size()
    src = "data:image/png;base64," + base64.b64encode(atlas.png()).decode()
    tex = data["textures"][0]
    tex.update({"name": f"{name}_pixel", "width": W, "height": H, "uv_width": W, "uv_height": H, "source": src})
    data["resolution"] = {"width": W, "height": H}
    for e, per_face in zip(data["elements"], uvs):
        for face, (x, y, w, h) in per_face.items():
            # Blockbench: north/south/east/west von oben nach unten, up/down wie gesehen.
            e["faces"][face] = {"uv": [x, y, x + w, y + h], "texture": 0}
    return data
