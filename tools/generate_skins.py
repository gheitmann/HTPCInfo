#!/usr/bin/env python3
"""Generate per-skin HTPCInfo.xml layouts for all selectable 1.39 skins."""
import json, pathlib, re
ROOT = pathlib.Path(__file__).resolve().parent.parent
MATRIX = pathlib.Path(r"C:\OpenCode\mp-tools\audit\skin_plugin_matrix.json")
SKINS = ROOT / "Skins"
KEEP = {"Apollo", "Backdrop", "Titan"}
TAG_RE = re.compile(r"<(posX|posY|width|height)>(\d+)</\1>")
def main():
    data = json.load(open(MATRIX, encoding="utf-8"))
    made = 0
    for item in data["skins"]:
        skin = item["skin"]
        if skin in KEEP:
            continue
        w, h = [int(x) for x in item["resolution"].split("x")]
        sx, sy = w / 1920.0, h / 1080.0
        text = (SKINS / "Generic" / "HTPCInfo.xml").read_text(encoding="utf-8-sig")
        if sx != 1.0 or sy != 1.0:
            def repl(m):
                tag, v = m.group(1), int(m.group(2))
                if v == 0: return m.group(0)
                f = sx if tag in ("posX", "width") else sy
                return "<%s>%d</%s>" % (tag, max(1, int(round(v * f))), tag)
            text = TAG_RE.sub(repl, text)
        if skin == "aMPed":
            text = text.replace("<controls>", "<controls>" + chr(10) + "    <import>aMPed.settings.xml</import>", 1)
        d = SKINS / skin
        (d / "Media").mkdir(parents=True, exist_ok=True)
        (d / "HTPCInfo.xml").write_text(text, encoding="utf-8")
        for a in ("HTPCInfo_panel.png", "HTPCInfo_focus.png"):
            (d / "Media" / a).write_bytes((SKINS / "Generic" / "Media" / a).read_bytes())
        made += 1
    print("total", made)
if __name__ == "__main__":
    main()
