"""Release check for the mods' strings: every key of each en.txt in all 12 languages, the same {n} placeholders and the same number of \\n.
"tr" is a language of Worlds only; the first game's mod has it too, so the language setting is never half English.
usage: python tools/check_lang.py"""
import sys, os, re
sys.stdout.reconfigure(encoding="utf-8")
SRC = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "src")
LANGS = ["en", "es", "de", "fr", "it", "pl", "pt-br", "tr", "ru", "ja", "ko", "zh-hans"]
PH = re.compile(r"\{\d+\}"); CJK = r"\u3040-\u30ff\u4e00-\u9fff\uac00-\ud7af"
NATIVE = {"obj_" + n for n in "english french italian german spanish japanese korean polish portugese russian chinese".split()}  # each language in its own name
ODD = {"ru": "[" + CJK + "]", "ja": r"[\u0400-\u04ff\uac00-\ud7af]", "zh-hans": r"[\u0400-\u04ff\u3040-\u30ff\uac00-\ud7af]", "ko": r"[\u0400-\u04ff\u3040-\u30ff\u4e00-\u9fff]"}

def load(p):
    t = {}
    if not os.path.exists(p): return None
    for l in open(p, encoding="utf-8"):
        l = l.rstrip("\n")
        if not l.strip() or l.startswith("#") or "=" not in l: continue
        k, v = l.split("=", 1); k = k.strip()
        if k in t: print("   twice:", os.path.relpath(p, SRC), k)
        t[k] = v.strip()
    return t

bad = 0
for proj in ("Framework", "KeepOnMining", "Worlds"):
    base = load(os.path.join(SRC, proj, "Lang", "en.txt"))
    for lang in LANGS:
        t = load(os.path.join(SRC, proj, "Lang", lang + ".txt"))
        if t is None: print(proj, lang, "MISSING FILE"); bad += len(base); continue
        miss = [k for k in base if k not in t]
        # Russian uses _1 for 21, 31... too: its line has the number that English writes out.
        want = lambda k: base[k[:-2]] if lang == "ru" and k in ("mining_rocks_1", "tree_new_1") else base[k]
        ph = [k for k in base if k in t and (sorted(PH.findall(want(k))) != sorted(PH.findall(t[k])) or base[k].count("\\n") != t[k].count("\\n"))]
        extra = [k for k in t if k not in base and not k.endswith("_few")]
        few = [k for k in base if k.endswith("_1") and k != "buf_summary_1" and lang in ("ru", "pl") and k[:-2] + "_few" not in t]
        odd = [k for k in t if k not in NATIVE and re.search(ODD.get(lang, r"[\u0400-\u04ff" + CJK + "]"), t[k])]
        same = [k for k in base if lang != "en" and t.get(k) == base[k] and len(base[k]) > 14 and not k.startswith("scr_title")]
        bad += len(miss) + len(ph) + len(few) + len(odd) + len(extra)
        print(f"{proj:12} {lang:8} {len(t):4} keys, {len(miss)} missing, {len(ph)} mismatches" + "".join(f"; {n} {v[:6]}" for n, v in (("missing", miss), ("mismatch", ph), ("extra", extra), ("no _few", few), ("foreign letters", odd), ("still English", same)) if v))
sys.exit(1 if bad else 0)
