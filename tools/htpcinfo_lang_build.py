# -*- coding: utf-8 -*-
"""Build the HTPCInfo 2.x language files from catavolt's 1.x translation folder.

Strings: every T("de", "en") call in Source/*.cs.
Template: _incoming/translations_catavolt/HTPCInfo/strings_xx.xml (old 1.x MP language
files, numeric ids). The table MAP_IDS maps the English source text to the old numeric id
(chosen by comparing the German strings of 2.0.7 with strings_de.xml and the old file
layout). For each language the text is read from the same id; missing/empty entries and
keys without an old id fall back to German (de) or English.

Output: Source/Language/strings_<code>.xml with named ids (= English source text):
    <Language name="German" code="de">
      <Strings><String id="Active">aktiv</String>...</Strings>
    </Language>

    python tools/htpcinfo_lang_build.py [--report-only]
"""
from __future__ import annotations

import codecs
import glob
import os
import re
import sys
import xml.etree.ElementTree as ET

from htpcinfo_lang_overrides import OVERRIDES

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OLD_DIR = os.path.join(ROOT, "_incoming", "translations_catavolt", "HTPCInfo")
OUT_DIR = os.path.join(ROOT, "Source", "Language")

MAP_IDS = {
    "Loading system data...": None,
    "Active": 682,
    "Device": 540,
    "Display device": 541,
    "Drives": 107,
    "Drive": 547,
    "Interface": 531,
    "Partitions": 533,
    "Read": 537,
    "Type": 653,
    "Drive usage": 535,
    "Write": 538,
    "free": 680,
    "Keyboard": 543,
    "Machine": 500,
    "BIOS": 503,
    "Model": 502,
    "Name": 501,
    "Memory": 520,
    "Pagefile usage": 523,
    "Size": 534,
    "Memory usage": 522,
    "Processor usage": 516,
    "Network": 580,
    "External IP": 147,
    "Workgroup": 581,
    "IP address": 586,
    "Received": 590,
    "Sent": 589,
    "Traffic": 588,
    "Optical drive": 548,
    "Operating system": 550,
    "Version": 551,
    "Pointing device": 544,
    "Processor": 510,
    "Cores": 511,
    "Sensors": 560,
    "Fan": 563,
    "Temperature": 561,
    "Voltage": 562,
    "Sound device": 545,
    "System": 670,
    "TV client": 651,
    "TV device": 542,
    "Signal level": 153,
    "Signal quality": 152,
    "TV server": 650,
    "Uptime": 672,
    "used": 681,
    "MENU: actions   INFO: view   BACK: exit": None,
    "Details": 71,
    "Gauges": 72,
    "Summary": 73,
    "Overview": 70,
    "Flush memory": 0,
    "Flush caches": 1,
    "Empty recycle bin": 3,
    "Kill not responding processes": 2,
    "Synchronize time": 4,
    "Wake computer (WOL)": 5,
    "Safely remove USB devices": 6,
    "Create restore point": 7,
    "Refresh": None,
    "Refreshed": None,
}


def load_pairs():
    seen = []
    for path in sorted(glob.glob(os.path.join(ROOT, "Source", "*.cs"))):
        src = open(path, encoding="utf-8").read()
        for m in re.finditer(r'(?<![A-Za-z0-9_])T\(\s*"((?:[^"\\]|\\.)*)"\s*,\s*"((?:[^"\\]|\\.)*)"\s*\)', src):
            de = codecs.decode(m.group(1), "unicode_escape")
            en = codecs.decode(m.group(2), "unicode_escape")
            if (de, en) not in seen:
                seen.append((de, en))
    return seen


def load_old():
    old = {}
    names = {}
    for path in sorted(glob.glob(os.path.join(OLD_DIR, "strings_*.xml"))):
        code = os.path.basename(path)[8:-4]
        raw = open(path, "rb").read()
        text = None
        for enc in ("utf-8-sig", "utf-8", "cp1253", "cp1252"):
            try:
                text = raw.decode(enc)
                break
            except UnicodeDecodeError:
                continue
        if text is None:
            raise SystemExit("cannot decode " + path)
        text = re.sub(r'^\s*<\?xml[^>]*\?>', '', text, count=1)
        root = ET.fromstring(text)
        names[code] = root.get("name") or code
        d = {}
        for sec in root.findall("Section"):
            for st in sec.findall("String"):
                sid = st.get("id")
                if sid is not None and sid.isdigit():
                    d[int(sid)] = (st.text or "").strip()
        old[code] = d
    return old, names


def main():
    report_only = "--report-only" in sys.argv
    pairs = load_pairs()
    old, names = load_old()
    langs = sorted(old.keys())

    ens = [en for _, en in pairs]
    for code, table in OVERRIDES.items():
        if code not in old:
            raise SystemExit("OVERRIDES for unknown language: %s" % code)
        unknown = [k for k in table if k not in ens]
        if unknown:
            raise SystemExit("OVERRIDES[%s] keys without T pair: %r" % (code, unknown))
    dupes = sorted(set(e for e in ens if ens.count(e) > 1))
    if dupes:
        raise SystemExit("duplicate English keys (T texts must be unique): %s" % dupes)
    missing = [en for _, en in pairs if en not in MAP_IDS]
    if missing:
        raise SystemExit("T pair(s) without MAP_IDS entry: %r" % missing)
    extra = [k for k in MAP_IDS if k not in ens]
    if extra:
        raise SystemExit("MAP_IDS entries without T pair: %r" % extra)

    print("T pairs: %d  languages: %d (%s)" % (len(pairs), len(langs), ", ".join(langs)))
    mapped = sum(1 for en in ens if MAP_IDS[en] is not None)
    print("mapped to an old id: %d  built-in only (de/en): %d" % (mapped, len(ens) - mapped))
    if report_only:
        return 0

    os.makedirs(OUT_DIR, exist_ok=True)
    for code in langs:
        out = {}
        fallback = []
        ov = OVERRIDES.get(code, {})
        for de, en in pairs:
            sid = MAP_IDS[en]
            text = ov.get(en)
            if text is None:
                text = old[code].get(sid, "") if sid is not None else ""
            if not text:
                if code == "de" and sid is None:
                    text = de
                elif sid is not None and code != "de":
                    text = old["en"].get(sid, "") or en
                else:
                    text = en
                fallback.append(en)
            out[en] = text
        root = ET.Element("Language", {"name": names.get(code, code), "code": code})
        strings = ET.SubElement(root, "Strings")
        for de, en in pairs:
            el = ET.SubElement(strings, "String", {"id": en})
            el.text = out[en]
        tree = ET.ElementTree(root)
        ET.indent(tree, space="  ")
        path = os.path.join(OUT_DIR, "strings_%s.xml" % code)
        with open(path, "wb") as fh:
            fh.write(b'<?xml version="1.0" encoding="utf-8"?>\n')
            tree.write(fh, encoding="utf-8", xml_declaration=False)
            fh.write(b"\n")
        print("wrote strings_%s.xml: %d strings, %d fallback (%s)" % (
            code, len(pairs), len(fallback), ", ".join(sorted(set(fallback)))[:90]))
    return 0


if __name__ == "__main__":
    sys.exit(main())
