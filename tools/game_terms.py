"""The games' own words in every language, from the decompiled LocalizationScript.cs of each game (re/, never published).
Writes re/loc/<game>.json: a list of {language: text}, one per label. usage: python tools/game_terms.py | python tools/game_terms.py find REGEX [LANG ...]"""
import sys, os, re, json
sys.stdout.reconfigure(encoding="utf-8")
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT = os.path.join(ROOT, "re", "loc")
FLAG = {"English": "en", "French": "fr", "Italian": "it", "German": "de", "Spanish": "es", "Japanese": "ja", "Korean": "ko", "Polish": "pl", "Portugese": "pt-br", "Russian": "ru",
        "Turkish": "tr", "SimplefiedChinese": "zh-hans", "Chinese": "zh-hans"}
IF = re.compile(r"^\s*(?:else )?if \((?:LocalizationScript\.)?is(\w+)\)"); SET = re.compile(r'^\s*([\w.\[\]]+) \+?= .*?"((?:[^"\\]|\\.)*)"')

def parse(path):
    rows, lang, depth, seen = {}, None, 0, {}
    for l in open(path, encoding="utf-8-sig"):
        if l.startswith("\tpublic void ") or l.startswith("\tprivate void "): fn = l.split("(")[0].split()[-1]; seen = {}
        m = IF.match(l)
        if m and m.group(1) in FLAG: lang = FLAG[m.group(1)]; continue
        m = SET.match(l)
        if m and lang:
            k = (fn, m.group(1)); n = seen[k + (lang,)] = seen.get(k + (lang,), 0) + 1
            rows.setdefault(k + (n,), {})[lang] = re.sub(r"<[^>]+>", "", m.group(2))
    return [dict(t, _=k[1]) for k, t in rows.items()]

if len(sys.argv) > 2:
    rx = re.compile(sys.argv[2], re.I); langs = sys.argv[3:]
    for g in ("kom1", "worlds"):
        seen = set()
        for t in json.load(open(os.path.join(OUT, g + ".json"), encoding="utf-8")):
            e = t.get("en", "")
            if e in seen or not rx.search(e): continue
            seen.add(e); print(g, "|", " | ".join(k + ": " + v for k, v in t.items() if k != "_" and (not langs or k in langs or k == "en")))
else:
    os.makedirs(OUT, exist_ok=True)
    for g in ("kom1", "worlds"):
        r = parse(os.path.join(ROOT, "re", g, "LocalizationScript.cs"))
        json.dump(r, open(os.path.join(OUT, g + ".json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0); print(g, len(r), "labels,", sum(len(t) > 9 for t in r), "in most languages")
