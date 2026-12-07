#!/usr/bin/env python3
"""
Erzeugt die Gegner-Blockouts (Paket C-08, Plan 3.5) als Blockbench-Dateien (.bbmodel, Format „Generic Model“).

Jedes Modell nutzt eine einzige Textur: die 32-Farben-Palette (docs/art/two-palette-32.png, 32 x 1 Pixel).
Jede Würfelfläche zeigt auf genau ein Palettenpixel. Damit hat jedes Modell nur ein Material, und gltfpack
verschmilzt alles zu einem Mesh, das Godot per MultiMesh hundertfach zeichnen kann.

Maßstab: 16 Einheiten = 1 Meter, Boden bei y = 0 (Möwe: Körpermitte), Front nach -Z.
Aufruf:  python3 tools/blockbench/gegner_blockouts.py [ausgabeordner] [--glb=ordner]
         Standard: .bbmodel nach art/blockbench; mit --glb zusätzlich je ein .glb (wie der Blockbench-glTF-Export:
         ein Mesh, Palette eingebettet, Filter „Nearest“) für game/assets/modelle.
Danach in Blockbench öffnen, prüfen, von Hand nacharbeiten und als glTF exportieren (docs/WERKZEUGE.md).
Das Spiel verschmilzt beim Laden alle Meshes eines Modells, ein Blockbench-Export mit vielen Würfeln geht also auch.
"""
import base64
import json
import struct
import sys
import uuid
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PALETTE_PNG = ROOT / "docs" / "art" / "two-palette-32.png"
PALETTE = (ROOT / "docs" / "art" / "two-palette-32.hex").read_text().split()

# Namen für die Farben, die die Modelle nutzen (Art-Bible Kapitel 2).
TINTE, SCHATTEN, ASPHALT, BETON = "1a1423", "3b3346", "6b6478", "a8a2b3"
SAHNE, SCHOKO, HOLZ, WAFFEL, SAND, HELLSAND, HAUT = "fffaf0", "5a3a2a", "8c5a3c", "c4895a", "e8c48a", "f5deb0", "f2b6a0"
ERDBEERE_D, ERDBEERE, ERDBEERE_H = "8e1f3a", "e0436b", "ff9fb8"
MEER = "2fa3a3"
EIS, HIMMEL, HIMMEL_H = "8fe0d6", "6cc4f0", "c8ecff"
VEILCHEN, VEILCHEN_H = "5b2a86", "a35fe0"
GOLD, ZITRONE, SIGNAL = "f6c13a", "fff08a", "ff7a2e"


def cube(name, color, frm, to, rot=None, origin=None):
    return {"name": name, "color": color, "from": frm, "to": to, "rot": rot, "origin": origin}


def mirror(c):
    """Spiegelt einen Würfel an der Mittelebene x = 0 (linke Seite aus der rechten)."""
    (x0, y0, z0), (x1, y1, z1) = c["from"], c["to"]
    m = dict(c)
    m["name"] = c["name"].replace("_r", "_l")
    m["from"], m["to"] = [-x1, y0, z0], [-x0, y1, z1]
    return m


def sym(*cubes):
    out = []
    for c in cubes:
        out += [c, mirror(c)]
    return out


def gnome_body(tunic=ERDBEERE_D):
    """Gartenzwerg ohne Mütze (die Mütze zeichnet das Spiel in der Eissorten-Farbe)."""
    return [
        *sym(cube("stiefel_r", TINTE, [1, 0, -3], [5, 3, 3])),
        cube("hose", SCHOKO, [-5, 3, -3], [5, 8, 3]),
        cube("kittel", tunic, [-6, 8, -4], [6, 16, 4]),
        cube("guertel", SCHOKO, [-6.5, 10, -4.5], [6.5, 11.5, 4.5]),
        cube("schnalle", GOLD, [-1.5, 10, -5], [1.5, 11.5, -4.5]),
        *sym(cube("arm_r", tunic, [6, 9, -2], [8, 15, 2]), cube("hand_r", HAUT, [6, 7.5, -2], [8, 9, 2])),
        cube("kopf", HAUT, [-4.5, 16, -4.5], [4.5, 23, 4.5]),
        cube("bart", SAHNE, [-5, 13, -5.5], [5, 19, -3.5]),
        cube("nase", ERDBEERE_H, [-1, 18.5, -6], [1, 20.5, -4.5]),
        *sym(cube("auge_r", TINTE, [1.5, 20, -4.75], [3, 21.5, -4.5])),
    ]


MODELS = {
    # Masse. Elite und Inspektor nutzen dasselbe Modell, größer und eingefärbt.
    "gegner_zwerg": gnome_body(),
    # Böller-Zwerg: Zwerg mit Silvesterrakete auf dem Rücken, Zündschnur brennt.
    "gegner_boeller": gnome_body() + [
        cube("rakete", ERDBEERE, [-2, 8, 4], [2, 26, 8]),
        cube("rakete_band", SAHNE, [-2.25, 15, 3.75], [2.25, 17, 8.25]),
        cube("rakete_spitze", ERDBEERE_D, [-1.25, 26, 4.75], [1.25, 28, 7.25]),
        cube("zuendschnur", TINTE, [-0.5, 28, 5.5], [0.5, 30, 6.5]),
        cube("funke", ZITRONE, [-1, 30, 5], [1, 32, 7]),
    ],
    # Mutanten-Möwe: flach, breite Flügel, gelber Schnabel, drittes Auge. Ursprung in der Körpermitte.
    "gegner_moewe": [
        cube("koerper", SAHNE, [-3, -3, -6], [3, 3, 6]),
        cube("kopf", SAHNE, [-2.5, 0, -10], [2.5, 5, -5]),
        cube("schnabel", GOLD, [-1, 1, -14], [1, 3, -10]),
        cube("schnabel_fleck", ERDBEERE, [-1.05, 1, -13], [1.05, 1.8, -12]),
        *sym(cube("auge_r", TINTE, [2.5, 3, -9], [2.75, 4, -8])),
        cube("braue", SCHATTEN, [-3, 4.5, -9.5], [3, 5.5, -8.5]),
        cube("drittes_auge", ERDBEERE, [-0.75, 5, -8], [0.75, 6, -6.5]),
        *sym(cube("fluegel_r", BETON, [3, 0, -3], [14, 1.5, 4]), cube("fluegelspitze_r", TINTE, [14, 0, -2], [16, 1.5, 3])),
        cube("schwanz", BETON, [-2, -1, 6], [2, 1, 10]),
        *sym(cube("fuss_r", SIGNAL, [0.5, -5, 1], [1.5, -3, 2])),
    ],
    # Strandkrabbe: grauer Panzerschild vorn, Scheren, Stielaugen.
    "gegner_krabbe": [
        cube("koerper", ERDBEERE_D, [-9, 3, -6], [9, 10, 7]),
        cube("ruecken", ERDBEERE, [-7, 10, -4], [7, 11, 5]),
        cube("panzer", BETON, [-10, 2, -8], [10, 11, -6]),
        cube("panzer_kante", ASPHALT, [-10, 10, -8.5], [10, 11.5, -6]),
        *sym(
            cube("arm_r", ERDBEERE, [9, 4, -10], [14, 7, -4]),
            cube("schere_r", ERDBEERE, [11, 3, -15], [17, 9, -10]),
            cube("schere_spalt_r", TINTE, [13, 5.5, -15.25], [15, 6.5, -12]),
            cube("stiel_r", ERDBEERE_D, [2, 10, -6], [4, 15, -4]),
            cube("auge_r", SAHNE, [1.5, 15, -6.5], [4.5, 18, -3.5]),
            cube("pupille_r", TINTE, [2.5, 16, -6.75], [3.5, 17, -6.5]),
            cube("bein1_r", ERDBEERE_D, [9, 0, -3], [13, 4, -1]),
            cube("bein2_r", ERDBEERE_D, [9, 0, 1], [13, 4, 3]),
            cube("bein3_r", ERDBEERE_D, [9, 0, 5], [13, 4, 7]),
        ),
    ],
    # Sonnencreme-Spucker: lebende Sonnencreme-Flasche, Düse zeigt nach vorn.
    "gegner_spucker": [
        *sym(cube("fuss_r", HAUT, [1, 0, -3], [4, 2, 2])),
        cube("flasche", HELLSAND, [-6, 2, -4], [6, 22, 4]),
        cube("etikett", SIGNAL, [-6.25, 8, -4.25], [6.25, 15, 4.25]),
        cube("sonne", ZITRONE, [-2, 10, -4.5], [2, 13, -4.25]),
        cube("mund", TINTE, [-2.5, 15.5, -4.4], [2.5, 16.5, -4]),
        *sym(cube("auge_r", SAHNE, [1.5, 17, -4.5], [4, 20, -4]), cube("pupille_r", TINTE, [2.25, 17.5, -4.75], [3.25, 19, -4.5])),
        cube("schulter", HELLSAND, [-4.5, 22, -3], [4.5, 25, 3]),
        cube("deckel", MEER, [-2.5, 25, -2.5], [2.5, 29, 2.5]),
        cube("duese", MEER, [-1, 27, -5], [1, 29, -2.5]),
        *sym(cube("arm_r", HELLSAND, [6, 10, -1], [8, 18, 1])),
    ],
    # Rettungsschwimmer: Muskeln, rote Badehose, Sonnenbrille, Rettungsboje vor dem Bauch.
    "gegner_rettungsschwimmer": [
        *sym(cube("sandale_r", TINTE, [0.5, 0, -3], [5, 1, 2]), cube("bein_r", HAUT, [1, 1, -2], [4.5, 7, 2])),
        cube("badehose", ERDBEERE, [-5.5, 6, -3], [5.5, 11, 3]),
        cube("oberkoerper", HAUT, [-6.5, 11, -3.5], [6.5, 19, 3.5]),
        *sym(cube("arm_r", HAUT, [6.5, 11, -2], [9.5, 19, 2])),
        cube("pfeife", GOLD, [-0.75, 17, -4.25], [0.75, 18.5, -3.5]),
        cube("kopf", HAUT, [-3.5, 19, -3.5], [3.5, 25, 3.5]),
        cube("haare", GOLD, [-3.75, 24, -3.75], [3.75, 26, 3.75]),
        cube("sonnenbrille", TINTE, [-3.75, 21.5, -3.9], [3.75, 23, -3.5]),
        cube("boje", SIGNAL, [-7, 11, -8], [7, 14, -5]),
        cube("boje_band", SAHNE, [-2, 10.75, -8.25], [2, 14.25, -4.75]),
    ],
    # Maulwurf: Grubenhelm mit Lampe, Sonnenbrille, große Grabehände.
    "gegner_maulwurf": [
        *sym(cube("fuss_r", HAUT, [1, 0, -2], [5, 2, 2])),
        cube("koerper", SCHATTEN, [-6, 0, -5], [6, 12, 5]),
        cube("bauch", ASPHALT, [-4, 2, -5.5], [4, 10, -5]),
        cube("kopf", SCHATTEN, [-4.5, 10, -6], [4.5, 17, 3]),
        cube("schnauze", HAUT, [-2, 11.5, -9], [2, 14.5, -6]),
        cube("nase", ERDBEERE_H, [-1.25, 12.5, -10], [1.25, 14.5, -9]),
        cube("sonnenbrille", TINTE, [-4.75, 14.5, -6.25], [4.75, 16, -5.75]),
        cube("helm", GOLD, [-5, 17, -6.5], [5, 19, 3.5]),
        cube("lampe", ZITRONE, [-1, 17.5, -7.5], [1, 19, -6.5]),
        *sym(cube("hand_r", HAUT, [5, 4, -7], [9, 8, -3]), cube("kralle_r", SAHNE, [5, 4, -8], [9, 5, -7])),
    ],
    # Erdhügel des Maulwurfs unter der Erde (wandert über den Boden).
    "gegner_maulwurf_huegel": [
        cube("huegel", HOLZ, [-10, 0, -10], [10, 3, 10]),
        cube("kuppe", WAFFEL, [-7, 3, -7], [7, 5, 7]),
        cube("spitze", SAND, [-3, 5, -3], [3, 6, 3]),
        cube("brocken1", HOLZ, [-13, 0, -3], [-10, 2, 0]),
        cube("brocken2", SCHOKO, [10, 0, 2], [12, 2, 5]),
        cube("brocken3", WAFFEL, [-2, 0, 10], [2, 2, 12]),
    ],
    # Quallen-Pfütze (07.12.2026): flache, glibberige Scheibe mit Kuppel, rosa Nesselrand und zwei Glupschaugen.
    # Liegt flach am Boden (Radius 0,9 m), damit man sie in der Horde als Bodenfalle liest, nicht als Gegner zum Rammen.
    "gegner_qualle": [
        cube("pfuetze", HIMMEL, [-15, 0, -15], [15, 1, 15]),
        cube("pfuetze_x", HIMMEL, [-11, 0, -18], [11, 1, 18]),
        cube("pfuetze_z", HIMMEL, [-18, 0, -11], [18, 1, 11]),
        cube("schirm", EIS, [-10, 1, -10], [10, 5, 10]),
        cube("kuppe", HIMMEL_H, [-6, 5, -6], [6, 8, 6]),
        cube("glanz", SAHNE, [-4, 8, -1], [-1, 8.5, 2]),
        *sym(
            cube("nessel_vorn_r", ERDBEERE_H, [3, 0.5, -17], [6, 2, -15]),
            cube("nessel_seite_r", ERDBEERE_H, [15, 0.5, -3], [17, 2, 0]),
            cube("nessel_hinten_r", ERDBEERE_H, [5, 0.5, 15], [8, 2, 17]),
            cube("auge_r", SAHNE, [2, 5, -9], [5, 9, -7]),
            cube("pupille_r", TINTE, [3, 5.5, -9.25], [4.5, 7.5, -9]),
        ),
        cube("mund", ERDBEERE_D, [-2, 2, -10.25], [2, 3, -10]),
    ],
    # Klammer-Krake (07.12.2026): violetter Kopf, acht Arme als Saugnapf-Kranz, die vorderen zwei greifen nach vorn.
    "gegner_krake": [
        cube("kopf", VEILCHEN, [-6, 6, -5], [6, 18, 6]),
        cube("kopf_kuppe", VEILCHEN, [-5, 18, -4], [5, 21, 5]),
        cube("flecken1", VEILCHEN_H, [2, 14, -5.25], [4, 16, -5]),
        cube("flecken2", VEILCHEN_H, [-5, 17, -2], [-3, 19, 0]),
        *sym(
            cube("auge_r", ZITRONE, [1, 9, -5.5], [5, 13, -5]),
            cube("pupille_r", TINTE, [2, 9.5, -5.75], [4, 11, -5.5]),
            cube("arm_vorn_r", VEILCHEN, [2, 2, -14], [5, 5, -4]),
            cube("napf_vorn_r", ERDBEERE_H, [2.5, 1.5, -13], [4.5, 2, -11]),
            cube("arm_seite_r", VEILCHEN, [5, 0, -3], [15, 3, 0]),
            cube("arm_schraeg_r", VEILCHEN, [5, 0, 2], [13, 3, 5]),
            cube("arm_hinten_r", VEILCHEN, [2, 0, 6], [5, 3, 15]),
            cube("napf_seite_r", ERDBEERE_H, [11, -0.5, -2.5], [13, 0, -0.5]),
        ),
        cube("mund", SCHATTEN, [-1.5, 6.5, -5.25], [1.5, 8, -5]),
    ],
}


def uid():
    return str(uuid.uuid4())


def element(c):
    idx = PALETTE.index(c["color"])
    # Ein Palettenpixel je Fläche, mit kleinem Rand gegen Nachbarfarben.
    uv = [idx + 0.25, 0.25, idx + 0.75, 0.75]
    face = {"uv": uv, "texture": 0}
    frm, to = c["from"], c["to"]
    origin = c["origin"] or [(frm[i] + to[i]) / 2 for i in range(3)]
    e = {
        "name": c["name"], "box_uv": False, "render_order": "default", "locked": False, "export": True,
        "scope": 0, "allow_mirror_modeling": True, "from": frm, "to": to, "autouv": 0, "color": idx % 8,
        "origin": origin, "faces": {f: dict(face) for f in ("north", "east", "south", "west", "up", "down")},
        "type": "cube", "uuid": uid(),
    }
    if c["rot"]:
        e["rotation"] = c["rot"]
    return e


def texture():
    data = base64.b64encode(PALETTE_PNG.read_bytes()).decode()
    return {
        "name": "two-palette-32", "path": "", "folder": "", "namespace": "", "id": "0", "group": "", "scope": 0,
        "width": 32, "height": 1, "uv_width": 32, "uv_height": 1, "particle": False, "use_as_default": False,
        "layers_enabled": False, "sync_to_project": "", "file_format": "png", "render_mode": "default",
        "render_sides": "auto", "wrap_mode": "limited", "pbr_channel": "color", "fps": 7, "force_translucent": False,
        "frame_time": 1, "frame_order_type": "loop", "frame_order": "", "frame_interpolate": False, "visible": True,
        "internal": True, "saved": True, "uuid": uid(), "source": f"data:image/png;base64,{data}",
    }


def model(name, cubes):
    elements = [element(c) for c in cubes]
    return {
        "meta": {"format_version": "5.0", "model_format": "free", "box_uv": False},
        "name": name, "model_identifier": "", "visible_box": [1, 1, 0], "variable_placeholders": "",
        "variable_placeholder_buttons": [], "timeline_setups": [], "unhandled_root_fields": {},
        "resolution": {"width": 32, "height": 1}, "elements": elements, "groups": [],
        "outliner": [e["uuid"] for e in elements], "textures": [texture()],
    }


# Flächen eines Würfels: Normale und die vier Ecken (0 = from, 1 = to je Achse), gegen den Uhrzeigersinn von außen.
FACES = [
    ((0, 0, -1), [(1, 0, 0), (0, 0, 0), (0, 1, 0), (1, 1, 0)]),  # north (-Z, vorn)
    ((0, 0, 1), [(0, 0, 1), (1, 0, 1), (1, 1, 1), (0, 1, 1)]),   # south
    ((1, 0, 0), [(1, 0, 1), (1, 0, 0), (1, 1, 0), (1, 1, 1)]),   # east
    ((-1, 0, 0), [(0, 0, 0), (0, 0, 1), (0, 1, 1), (0, 1, 0)]),  # west
    ((0, 1, 0), [(0, 1, 1), (1, 1, 1), (1, 1, 0), (0, 1, 0)]),   # up
    ((0, -1, 0), [(0, 0, 0), (1, 0, 0), (1, 0, 1), (0, 0, 1)]),  # down
]


def glb(cubes):
    """Ein Mesh, ein Material mit der Palette. Einheiten in Metern (16 Blockbench-Einheiten = 1 m)."""
    pos, nrm, uv, idx = [], [], [], []
    for c in cubes:
        lo = [v / 16 for v in c["from"]]
        hi = [v / 16 for v in c["to"]]
        u = (PALETTE.index(c["color"]) + 0.5) / len(PALETTE)
        for n, corners in FACES:
            base = len(pos)
            for corner in corners:
                pos.append([hi[i] if corner[i] else lo[i] for i in range(3)])
                nrm.append(list(n))
                uv.append([u, 0.5])
            idx += [base, base + 1, base + 2, base, base + 2, base + 3]
    blob = bytearray()

    def add(data, fmt):
        off = len(blob)
        blob.extend(b"".join(struct.pack(fmt, *row) if isinstance(row, list) else struct.pack(fmt, row) for row in data))
        while len(blob) % 4:
            blob.append(0)
        return off, len(blob) - off

    views, accessors = [], []
    for data, fmt, comp, typ, target in ((pos, "<3f", 5126, "VEC3", 34962), (nrm, "<3f", 5126, "VEC3", 34962),
                                         (uv, "<2f", 5126, "VEC2", 34962), (idx, "<H", 5123, "SCALAR", 34963)):
        off, length = add(data, fmt)
        views.append({"buffer": 0, "byteOffset": off, "byteLength": length, "target": target})
        acc = {"bufferView": len(views) - 1, "componentType": comp, "count": len(data), "type": typ}
        if data is pos:
            acc["min"] = [min(p[i] for p in pos) for i in range(3)]
            acc["max"] = [max(p[i] for p in pos) for i in range(3)]
        accessors.append(acc)
    png = PALETTE_PNG.read_bytes()
    off = len(blob)
    blob.extend(png)
    while len(blob) % 4:
        blob.append(0)
    views.append({"buffer": 0, "byteOffset": off, "byteLength": len(png)})
    gltf = {
        "asset": {"version": "2.0", "generator": "tools/blockbench/gegner_blockouts.py"},
        "scene": 0, "scenes": [{"nodes": [0]}], "nodes": [{"name": "modell", "mesh": 0}],
        "meshes": [{"name": "modell", "primitives": [{"attributes": {"POSITION": 0, "NORMAL": 1, "TEXCOORD_0": 2}, "indices": 3, "material": 0}]}],
        "materials": [{"name": "two-palette-32", "pbrMetallicRoughness": {"baseColorTexture": {"index": 0}, "metallicFactor": 0, "roughnessFactor": 1}}],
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


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    glb_dir = next((Path(a[6:]) for a in sys.argv[1:] if a.startswith("--glb=")), None)
    out = Path(args[0]) if args else ROOT / "art" / "blockbench"
    out.mkdir(parents=True, exist_ok=True)
    for name, cubes in MODELS.items():
        (out / f"{name}.bbmodel").write_text(json.dumps(model(name, cubes), ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        if glb_dir:
            glb_dir.mkdir(parents=True, exist_ok=True)
            (glb_dir / f"{name}.glb").write_bytes(glb(cubes))
        print(f"{name}: {len(cubes)} Würfel, {len(cubes) * 12} Dreiecke")


if __name__ == "__main__":
    main()
