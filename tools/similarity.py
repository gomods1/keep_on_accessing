"""How alike the two games' shared source files are. usage: python -I tools/similarity.py re/kom1 re/worlds"""
import sys, os, re, difflib
a, b = sys.argv[1:3]
def files(d): return {f: os.path.join(r, f) for r, _, fs in os.walk(d) for f in fs if f.endswith(".cs")}
def norm(p): return [l.strip() for l in open(p, encoding="utf-8-sig") if l.strip() and not l.strip().startswith("using ")]
def members(p):
    t = open(p, encoding="utf-8-sig").read()
    return set(re.findall(r"(?:public|private|protected)[\w\s<>\[\],\.]*?\s(\w+)\s*(?:\(|;|=)", t))
fa, fb = files(a), files(b); rows = []
for f in sorted(set(fa) & set(fb)):
    x, y = norm(fa[f]), norm(fb[f])
    if "TMP" in f or len(x) < 20: continue
    sx, sy = set(x), set(y); mx, my = members(fa[f]), members(fb[f])
    rows.append((len(sx & sy) / max(1, min(len(sx), len(sy))), f, len(x), len(y), len(mx & my), len(mx), len(my)))
for r in sorted(rows, key=lambda r: -r[2]): print("%-26s lines %6d / %6d  common lines %3d%%  members shared %d of %d / %d" % (r[1], r[2], r[3], r[0] * 100, r[4], r[5], r[6]))
