#!/usr/bin/env python3
# SPDX-License-Identifier: GPL-3.0-or-later
"""P1 gate checks against a running Jellyfin 12 (see lab/p1-gate.sh). Reads the server's generated admin sign-in
from stdin as labkit's `server creds --pipe jf12` writes it ({"jf12": {"user", "password"}}); never prints it, nor
the server's address. Everything the gate adds (channel, plug-in, user) is removed again at the end."""
import argparse, functools, http.server, json, os, pathlib, secrets, shutil, socket, subprocess, sys, tempfile
import threading, time, urllib.error, urllib.parse, urllib.request

ap = argparse.ArgumentParser()
for a in ("server", "zip", "version", "guid", "name", "release"):
    ap.add_argument("--" + a, required=True)
args = ap.parse_args()
J = args.server.rstrip("/")
NAME, GUID, VERSION = args.name, args.guid, args.version
CH = "alpha" if "-alpha." in VERSION else "beta"
creds = json.load(sys.stdin)["jf12"]
results = []


def ok(msg):
    results.append(("ok", msg)); print(f"  ok  {msg}", flush=True)


def fail(msg):
    results.append(("FAIL", msg)); print(f"FAIL  {msg}", flush=True)
    raise SystemExit(1)


HDR = 'MediaBrowser Client="icesuite-server-gate", Device="lab", DeviceId="icesuite-server-gate", Version="1"'


def call(method, path, body=None, token=None, expect=None):
    data = None if body is None else json.dumps(body).encode()
    req = urllib.request.Request(J + path, data=data, method=method)
    if data is not None:
        req.add_header("Content-Type", "application/json")
    if token is not False:
        req.add_header("Authorization", HDR + (f', Token="{token}"' if token else ""))
    try:
        with urllib.request.urlopen(req, timeout=30) as r:
            status, raw = r.status, r.read()
    except urllib.error.HTTPError as e:
        status, raw = e.code, e.read()
    if expect is not None and status not in (expect if isinstance(expect, tuple) else (expect,)):
        fail(f"{method} {path.split('?')[0]}: HTTP {status}, expected {expect}")
    try:
        return status, json.loads(raw) if raw else None
    except ValueError:
        return status, raw.decode(errors="replace")


def sign_in(user, pw):
    _, r = call("POST", "/Users/AuthenticateByName", {"Username": user, "Pw": pw}, expect=200)  # pii-scan: allow (Jellyfin API path)
    return r["AccessToken"], r["User"]["Id"]


def wait_up(timeout=240):
    end = time.time() + timeout
    while time.time() < end:
        try:
            s, r = call("GET", "/System/Info/Public", token=False)
            if s == 200 and isinstance(r, dict) and isinstance(r.get("Version"), str):
                return r["Version"]
        except (urllib.error.URLError, OSError):
            pass
        time.sleep(2)
    fail("server did not come back")


def restart(token):
    call("POST", "/System/Restart", token=token, expect=(200, 204))
    time.sleep(8)
    return wait_up()


def plugin_state(token):
    _, plugins = call("GET", "/Plugins", token=token, expect=200)
    g = GUID.replace("-", "")
    for p in plugins:
        if p["Id"].replace("-", "") == g:
            return p
    return None


# --- the test channel: a throwaway icesuite-release site, as tools/test-jellyfin-install.sh builds it -----------
T = pathlib.Path(tempfile.mkdtemp(prefix="icesuite-server-gate-"))
host = urllib.parse.urlparse(J).hostname
route = subprocess.run(["ip", "-o", "route", "get", socket.gethostbyname(host)], capture_output=True, text=True, check=True).stdout.split()
bind = route[route.index("src") + 1]
srv = http.server.ThreadingHTTPServer((bind, 0), functools.partial(http.server.SimpleHTTPRequestHandler, directory=str(T / "site")))
fetched = []
class Quiet(http.server.SimpleHTTPRequestHandler):
    def log_message(self, fmt, *a):
        fetched.append(self.path)
srv.RequestHandlerClass = functools.partial(Quiet, directory=str(T / "site"))
BASE = f"http://{bind}:{srv.server_address[1]}"
rel = pathlib.Path(args.release)
cfg = json.loads((rel / "config.json").read_text()); cfg["base_url"] = BASE + "/"
(T / "config.json").write_text(json.dumps(cfg, indent=2))
for d in ("catalog", "icons", "keys"):
    (T / d).mkdir()
for d in ("icons", "keys"):
    for f in (rel / d).iterdir():
        shutil.copy(f, T / d / f.name)
slug = NAME.lower()
(T / "catalog" / f"{slug}.json").write_text(json.dumps({
    "slug": slug, "name": NAME, "summary": "P1 gate", "homepage": "https://example.invalid/" + slug, "license": "GPL-3.0-or-later",
    "icon": "icons/icetube.svg", "formats": {"jellyfin": {"guid": GUID, "category": "General", "target_abi": "12.0.0.0",
                                                         "image": "icons/icetube-plugin.png", "owner": "Stealthx3"}}}))
env = dict(os.environ, GIT_AUTHOR_NAME="test", GIT_AUTHOR_EMAIL="test@example.invalid", GIT_COMMITTER_NAME="test",  # pii-scan: allow (reserved .invalid test identity for the throwaway git commits)
           GIT_COMMITTER_EMAIL="test@example.invalid", ICESUITE_REMOTE=str(T / "remote.git"))  # pii-scan: allow (same)
sh = functools.partial(subprocess.run, check=True, env=env, capture_output=True, text=True)
sh(["git", "init", "-q", "--bare", str(T / "remote.git")])
sh(["git", "init", "-q", "-b", "gh-pages", str(T / "seed")])
(T / "seed" / "README.md").write_text("seed\n")
sh(["git", "-C", str(T / "seed"), "add", "-A"]); sh(["git", "-C", str(T / "seed"), "commit", "-qm", "seed"])
sh(["git", "-C", str(T / "seed"), "push", "-q", str(T / "remote.git"), "gh-pages"])
ice = [sys.executable, str(rel / "tools" / "icesuite.py"), "--config", str(T / "config.json"), "--site", str(T / "site")]
sh(ice + ["sync"])
sh(ice + ["publish-jellyfin", "--app", slug, "--channel", CH, "--version", VERSION, "--commit", "gate", "--dry-run", args.zip])
zipname = pathlib.Path(args.zip).name
(T / "site" / "assets").mkdir(exist_ok=True); shutil.copy(args.zip, T / "site" / "assets" / zipname)
mpath = T / "site" / "jellyfin" / CH / "manifest.json"
manifest = json.loads(mpath.read_text())
for p in manifest:
    p["versions"][0]["sourceUrl"] = f"{BASE}/assets/{zipname}"
mpath.write_text(json.dumps(manifest, indent=2))
PV = next(p for p in manifest if p["guid"] == GUID)["versions"][0]["version"]
threading.Thread(target=srv.serve_forever, daemon=True).start()
MANIFEST = f"{BASE}/jellyfin/{CH}/manifest.json"
ok(f"test channel ({CH}) written by publish-jellyfin --dry-run: {NAME} {PV}, served to the guest")

# --- the gate ----------------------------------------------------------------------------------------------
sv = wait_up()
if not sv.startswith("12."):
    fail(f"expected Jellyfin 12.x, got {sv}")
ok(f"Jellyfin {sv} is up")
admin, _ = sign_in(creds["user"], creds["password"])
ok("admin signed in with the current Authorization header")
_, repos_before = call("GET", "/Repositories", token=admin, expect=200)
user_id = None
installed = False
try:
    call("POST", "/Repositories", repos_before + [{"Name": "IceSuite gate (" + CH + ")", "Url": MANIFEST, "Enabled": True}], token=admin, expect=(200, 204))
    _, pk = call("GET", "/Packages", token=admin, expect=200)
    if not any(p["guid"].replace("-", "") == GUID.replace("-", "") and any(v["version"] == PV for v in p["versions"]) for p in pk):
        fail("the server doesn't list the plug-in from the channel")
    ok(f"the server lists {NAME} {PV} from the channel")
    q = urllib.parse.urlencode({"assemblyGuid": GUID, "version": PV, "repositoryUrl": MANIFEST})
    call("POST", f"/Packages/Installed/{urllib.parse.quote(NAME)}?{q}", token=admin, expect=(200, 204))
    installed = True
    for _ in range(60):
        if any(zipname in f for f in fetched):
            break
        time.sleep(1)
    else:
        fail("the server never downloaded the zip")
    ok("the server downloaded the zip from the channel")
    time.sleep(3)
    restart(admin)
    admin, _ = sign_in(creds["user"], creds["password"])
    st = plugin_state(admin)
    if not st or st["Version"] != PV or st["Status"] != "Active":
        fail(f"plug-in not active after restart: {st and (st['Version'], st['Status'])}")
    ok(f"{NAME} {PV} installed and Active")

    s, page = call("GET", f"/web/ConfigurationPage?name={urllib.parse.quote(NAME)}", token=admin)
    if s != 200 or GUID not in str(page):
        fail(f"settings page: HTTP {s}")
    ok("its settings page is served and carries its ID")

    cfg_path = f"/Plugins/{GUID}/Configuration"
    _, cfg0 = call("GET", cfg_path, token=admin, expect=200)
    good = dict(cfg0, CompanionUrl="https://companion.example.test", CompanionToken="gate-" + secrets.token_hex(4),
                ExpectedCompanionVersion="0.1.0", CacheDays=14)
    call("POST", cfg_path, good, token=admin, expect=(200, 204))
    _, cfg1 = call("GET", cfg_path, token=admin, expect=200)
    if any(cfg1[k] != good[k] for k in ("CompanionUrl", "CompanionToken", "ExpectedCompanionVersion", "CacheDays")):
        fail("saved settings didn't read back")
    ok("settings saved and read back")
    bad = dict(cfg1, CompanionUrl="http://companion.example.test")
    s, _ = call("POST", cfg_path, bad, token=admin)
    _, cfg2 = call("GET", cfg_path, token=admin, expect=200)
    if 200 <= s < 300 or cfg2["CompanionUrl"] != good["CompanionUrl"]:
        fail(f"a public http:// companion address was accepted (HTTP {s})")
    ok(f"a public http:// companion address is refused (HTTP {s}) and the saved settings are unchanged")

    pw = "gate-" + secrets.token_urlsafe(12)
    uname = "icesuite-gate-" + secrets.token_hex(3)
    _, u = call("POST", "/Users/New", {"Name": uname, "Password": pw}, token=admin, expect=200)  # pii-scan: allow (Jellyfin API path)
    user_id = u["Id"]
    user, _ = sign_in(uname, pw)
    ok("an ordinary (non-administrator) user created and signed in")
    s, _ = call("GET", f"/{NAME}/Status", token=False)
    if s != 401:
        fail(f"status without a sign-in: HTTP {s}")
    ok("user endpoint refuses an anonymous call (401)")
    _, status = call("GET", f"/{NAME}/Status", token=user, expect=200)
    if status.get("Name") != NAME or not status.get("CompanionConfigured"):
        fail(f"status: {status}")
    ok(f"user endpoint answers the ordinary user (200): {status}")
    s, _ = call("GET", f"/{NAME}/Companion", token=user)
    if s != 403:
        fail(f"admin endpoint gave the ordinary user HTTP {s}")
    ok("admin endpoint refuses the ordinary user (403)")
    _, comp = call("GET", f"/{NAME}/Companion", token=admin, expect=200)
    if str(comp.get("State")) not in ("Unreachable", "2"):
        fail(f"companion check: {comp}")
    ok(f"admin endpoint answers the administrator (200): state {comp['State']}, \"{comp['Message']}\"")

    _, tasks = call("GET", "/ScheduledTasks", token=admin, expect=200)
    task = next((t for t in tasks if t.get("Key") == f"{NAME}CacheExpiry"), None)
    if not task:
        fail("scheduled task not listed")
    call("POST", f"/ScheduledTasks/Running/{task['Id']}", token=admin, expect=(200, 204))
    for _ in range(30):
        _, t = call("GET", f"/ScheduledTasks/{task['Id']}", token=admin, expect=200)
        if t.get("State") == "Idle" and t.get("LastExecutionResult"):
            break
        time.sleep(1)
    res = (t.get("LastExecutionResult") or {}).get("Status")
    if res != "Completed":
        fail(f"scheduled task result: {res}")
    ok(f"scheduled task \"{task['Name']}\" listed and ran: {res}")
finally:
    print("== Clean-up", flush=True)
    try:
        if user_id:
            call("DELETE", f"/Users/{user_id}", token=admin)
        if installed:
            st = plugin_state(admin)
            if st:
                call("DELETE", f"/Plugins/{GUID}/{st['Version']}", token=admin)
        call("POST", "/Repositories", repos_before, token=admin)
        restart(admin)
        admin, _ = sign_in(creds["user"], creds["password"])
        _, repos_after = call("GET", "/Repositories", token=admin)
        st = plugin_state(admin)
        _, users = call("GET", "/Users", token=admin)
        clean = st is None and repos_after == repos_before and not any(u["Name"].startswith("icesuite-gate-") for u in users)
        print(f"  {'ok' if clean else 'FAIL'}  removed again: plug-in {'gone' if st is None else st['Status']}, "
              f"repositories {'as before' if repos_after == repos_before else 'CHANGED'}, gate user gone", flush=True)
        if not clean:
            results.append(("FAIL", "clean-up"))
    finally:
        srv.shutdown(); shutil.rmtree(T, ignore_errors=True)

bad = [m for s, m in results if s == "FAIL"]
print(f"p1 gate: {'pass' if not bad else 'FAIL'} ({sum(1 for s, _ in results if s == 'ok')} checks)")
sys.exit(1 if bad else 0)
