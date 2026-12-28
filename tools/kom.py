"""Build, start, drive and stop the test copies of both games.
usage: python tools/kom.py GAME start [--nobuild] [--fresh | --save NAME] | do "cmd" "cmd" ... [--timeout S] | log [N] | stop      GAME: kom1 | worlds
Commands for "do": src/Framework/Core/Dev.cs. "stop" ends only the process that "start" began (tools/.pid_GAME)."""
import sys, os, shutil, time, uuid, subprocess, ctypes, ctypes.wintypes as W
sys.stdout.reconfigure(encoding="utf-8")
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
C = r"C:\Program Files (x86)\Steam\steamapps\common"
GAMES = {"kom1": ("Keep on Mining!", "3769130", "KeepOnMining"), "worlds": ("Keep on Mining! - Worlds", "4286550", "Worlds")}
SAVE = {"kom1": "Keep on Mining!", "worlds": "Keep on Mining! - Worlds"}
game, what, args = sys.argv[1], sys.argv[2], sys.argv[3:]
name, appid, proj = GAMES[game]; G = os.path.join(C, name); D = os.path.join(G, "BepInEx", "plugins", "KomAccess"); EXE = name + ".exe"
PID = os.path.join(HERE, ".pid_" + game); LOG = os.path.join(D, "KomAccess-speech.log"); u = ctypes.windll.user32

def mine():
    """The pid from start, if that process is still this game."""
    try: pid = int(open(PID).read())
    except OSError: return None
    out = subprocess.run(["tasklist", "/FI", "PID eq %d" % pid, "/FO", "CSV", "/NH"], capture_output=True, text=True).stdout
    return pid if name.lower() in out.lower() else None

def stop():
    pid = mine()
    if pid: subprocess.run(["taskkill", "/PID", str(pid), "/F"], capture_output=True); time.sleep(0.5)
    for f in (PID, os.path.join(G, "steam_appid.txt")):
        if os.path.exists(f): os.remove(f)
    return pid

def windows(pid):
    hs = []
    @ctypes.WINFUNCTYPE(W.BOOL, W.HWND, W.LPARAM)
    def each(h, _):
        p = W.DWORD(); u.GetWindowThreadProcessId(h, ctypes.byref(p))
        if p.value == pid and u.IsWindowVisible(h): hs.append(h)
        return True
    u.EnumWindows(each, 0); return hs

def lines():
    try: return open(LOG, "rb").read().decode("utf-8", "replace").splitlines()
    except OSError: return []

if what == "stop": print("stopped" if stop() else "was not running"); sys.exit()
if what == "log": print("\n".join(lines()[-int(args[0]) if args else -20:])); sys.exit()
if what == "start":
    stop()
    if "--nobuild" not in args:
        r = subprocess.run(["dotnet", "build", os.path.join(ROOT, "src", proj, proj + ".csproj"), "-c", "Debug", "-nologo", "-v", "quiet"], capture_output=True, text=True)
        err = sorted({l.split(" [")[0] for l in r.stdout.splitlines() if ": error" in l})
        if r.returncode or err: print("\n".join(err) or r.stdout[-2000:]); sys.exit(1)
    if "--fresh" in args or "--save" in args:  # test saves only: moved into the library, never deleted
        live = os.path.expandvars(r"%USERPROFILE%\AppData\LocalLow\EagleEye Games\\") + SAVE[game]; lib = os.path.join(os.path.dirname(ROOT), "kom-saves"); os.makedirs(lib, exist_ok=True)
        files = [f for f in (os.listdir(live) if os.path.isdir(live) else []) if not f.startswith("Player")]
        if files:
            keep = os.path.join(lib, "%s_%s" % (game, time.strftime("%Y-%m-%d_%H%M%S"))); os.makedirs(keep)
            for f in files: shutil.move(os.path.join(live, f), keep)
        if "--save" in args: shutil.copytree(os.path.join(lib, args[args.index("--save") + 1]), live, dirs_exist_ok=True)
    if os.path.exists(LOG): os.remove(LOG)
    before = u.GetForegroundWindow()
    open(os.path.join(G, "steam_appid.txt"), "w").write(appid)  # lets the exe start without Steam's launcher; removed by stop
    p = subprocess.Popen([os.path.join(G, EXE), "-screen-fullscreen", "0", "-screen-width", "1280", "-screen-height", "720"], cwd=G)
    open(PID, "w").write(str(p.pid)); end = time.time() + 45; placed = False
    while time.time() < end:
        for h in windows(p.pid):
            if u.GetForegroundWindow() == h or not placed:  # the user keeps the keyboard; the game goes behind
                u.SetWindowPos(h, 1, 0, 0, 0, 0, 0x13); u.SetForegroundWindow(before); placed = True
        if any(" event: " in l for l in lines()): time.sleep(0.3); print("\n".join(lines()[:6])); sys.exit()
        if p.poll() is not None: print("the game closed by itself, code", p.returncode); sys.exit(1)
        time.sleep(0.1)
    print("nothing said after 45 s"); print("\n".join(lines()[-5:])); sys.exit(1)
if what == "do":
    if not mine(): sys.exit("not running: start it first")
    limit = 45.0
    if "--timeout" in args: i = args.index("--timeout"); limit = float(args[i + 1]); del args[i:i + 2]
    start = os.path.getsize(LOG); me = uuid.uuid4().hex; cmd = os.path.join(D, "dev-cmd.txt"); done = os.path.join(D, "dev-done.txt")
    with open(cmd + ".tmp", "w", encoding="utf-8", newline="\n") as f: f.write("\n".join([me] + args) + "\n")
    os.replace(cmd + ".tmp", cmd); end = time.time() + limit; ok = False
    while time.time() < end and not ok:
        try: ok = open(done).read() == me
        except OSError: pass
        time.sleep(0.05)
    time.sleep(0.15)
    with open(LOG, "rb") as f: f.seek(start); print("\n".join(l[13:] for l in f.read().decode("utf-8", "replace").rstrip().splitlines()))
    if not ok: print("NOT FINISHED after %g s" % limit); sys.exit(1)
