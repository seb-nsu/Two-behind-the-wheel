#!/usr/bin/env python3
"""
Pixeltexturen für Wagen, Gegner und Bosse erzeugen (Grafikplan Schritt 5, 09.12.2026).

Nimmt die Würfel aus den Modell-Skripten (gegner_blockouts.py, fahrzeug_modelle.py, fahrschule_modell.py,
boss_modelle.py) und schreibt jedes Modell mit eigenem Pixel-Atlas (pixeltextur.py) neu: .glb für das Spiel,
.bbmodel zum Weitermalen in Blockbench oder Aseprite. Die Form bleibt gleich, nur die Flächen bekommen Muster.

Der Eiswagen ist in Blockbench gebaut (Zylinder-Räder, gedrehte Markise); bei ihm werden die neun 16-px-Texturen
im .glb ersetzt (Option --eiswagen), statt das Modell neu zu bauen.

Aufruf:  python3 tools/blockbench/pixeltexturen.py [--glb=game/assets/modelle] [--bb=art/blockbench] [--eiswagen] [--nur=NAME,...]
Nach dem Lauf einmal „godot --headless --path game --import“, damit Godot die Atlanten neu auspackt.
"""
import json
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pixeltextur as px  # noqa: E402
from gegner_blockouts import ROOT, model, MODELS as GEGNER  # noqa: E402
from fahrzeug_modelle import MODELS as WAGEN  # noqa: E402
from fahrschule_modell import MODELS as FAHRSCHULE  # noqa: E402
from boss_modelle import MODELS as BOSSE  # noqa: E402

ALLE = {**GEGNER, **WAGEN, **FAHRSCHULE, **BOSSE}


def eiswagen(glb_dir):
    """Ersetzt im Eiswagen (und der Tüte) jedes eingebettete 16×16-Bild durch eine gemusterte Kachel gleicher Größe."""
    for name in ("fahrzeug_eiswagen", "fahrzeug_eiswagen_tuete"):
        path = glb_dir / f"{name}.glb"
        b = path.read_bytes()
        jl = struct.unpack("<I", b[12:16])[0]
        g = json.loads(b[20:20 + jl])
        bin_off = 20 + jl + 8
        blob = bytearray(b[bin_off:bin_off + struct.unpack("<I", b[20 + jl:24 + jl])[0]])
        views = g["bufferViews"]
        new_imgs = {}
        for k, img in enumerate(g.get("images", [])):
            v = views[img["bufferView"]]
            data = bytes(blob[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]])
            rows = px.decode_png(data)
            h, w = len(rows), len(rows[0])
            # Häufigste Farbe → nächste Palettenfarbe; daraus Material raten (Fenster, Reifen, Holz der Waffel …).
            counts = {}
            for row in rows:
                for c in row:
                    counts[c] = counts.get(c, 0) + 1
            base = max(counts, key=counts.get)
            idx = px._nearest(base)
            kind = px.material("", px.PALETTE[idx])
            if px.PALETTE[idx] in ("1a1423", "3b3346"):
                kind = "tyre"
            if px.PALETTE[idx] == "c4895a":
                kind = "waffle"
            tile = waffle(w, h, idx) if kind == "waffle" else px.paint_tile(w, h, idx, kind, "north", k * 7)
            new_imgs[img["bufferView"]] = px.encode_png([[(*px.RGB[c], 255) for c in row] for row in tile])
        # Binärteil neu zusammensetzen, Bild-Views ersetzen, Offsets nachziehen.
        out = bytearray()
        for i, v in enumerate(views):
            off = v.get("byteOffset", 0)
            data = new_imgs.get(i, bytes(blob[off:off + v["byteLength"]]))
            while len(out) % 4:
                out.append(0)
            v["byteOffset"] = len(out)
            v["byteLength"] = len(data)
            out.extend(data)
        while len(out) % 4:
            out.append(0)
        g["buffers"][0]["byteLength"] = len(out)
        js = json.dumps(g, separators=(",", ":")).encode()
        while len(js) % 4:
            js += b" "
        res = struct.pack("<III", 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(out))
        res += struct.pack("<II", len(js), 0x4E4F534A) + js + struct.pack("<II", len(out), 0x004E4942) + bytes(out)
        path.write_bytes(res)
        print(f"{name}: {len(new_imgs)} Texturen ersetzt")


def waffle(w, h, idx):
    """Waffeltüte: Rautengitter in der dunklen Stufe."""
    dark, light = px.shades(idx)
    return [[dark if (x + y) % 4 == 0 or (x - y) % 4 == 0 else (light if (x + y) % 4 == 2 and y % 2 == 0 else idx)
             for x in range(w)] for y in range(h)]


def main():
    opts = dict(a[2:].split("=", 1) if "=" in a else (a[2:], "1") for a in sys.argv[1:] if a.startswith("--"))
    glb_dir = Path(opts.get("glb", ROOT / "game" / "assets" / "modelle"))
    bb_dir = Path(opts.get("bb", ROOT / "art" / "blockbench"))
    nur = set(opts["nur"].split(",")) if "nur" in opts else None
    for name, cubes in ALLE.items():
        if nur and name not in nur:
            continue
        data, png, (w, h), _ = px.glb(name, cubes)
        (glb_dir / f"{name}.glb").write_bytes(data)
        (bb_dir / f"{name}.bbmodel").write_text(json.dumps(px.bbmodel(name, cubes, model), ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        print(f"{name}: Atlas {w}×{h}, {len(cubes)} Würfel")
    if "eiswagen" in opts:
        eiswagen(glb_dir)


if __name__ == "__main__":
    main()
