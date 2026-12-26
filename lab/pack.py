#!/usr/bin/env python3
# SPDX-License-Identifier: GPL-3.0-or-later
"""Zip a published plug-in the way icesuite-release's jellyfin-plugin.yml does: the publish folder without
*.deps.json, plus meta.json; named <slug>_<four-part version>.zip, with SHA256SUMS.
   lab/pack.py PUBLISH_DIR NAME SLUG GUID VERSION OUT_DIR"""
import datetime, hashlib, json, pathlib, re, sys, zipfile

pub, name, slug, guid, version, out = sys.argv[1:7]
m = re.fullmatch(r"(\d+)\.(\d+)\.(\d+)-(alpha|beta)\.(\d{1,2})", version)
if not m or not 1 <= int(m[5]) <= 99:
    sys.exit(f"bad version {version}")
pv = f"{m[1]}.{m[2]}.{m[3]}.{int(m[5]) if m[4] == 'alpha' else 100 + int(m[5])}"
meta = {"guid": guid, "name": name, "version": pv, "targetAbi": "12.0.0.0",
        "timestamp": datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "category": "General", "owner": "Stealthx3", "description": "P1 gate plug-in, made from the template.",
        "overview": "", "changelog": ""}
outd = pathlib.Path(out); outd.mkdir(parents=True, exist_ok=True)
zp = outd / f"{slug}_{pv}.zip"
with zipfile.ZipFile(zp, "w", zipfile.ZIP_DEFLATED) as z:
    for f in sorted(pathlib.Path(pub).iterdir()):
        if f.is_file() and not f.name.endswith(".deps.json"):
            z.write(f, f.name)
    z.writestr("meta.json", json.dumps(meta, indent=2))
(outd / "SHA256SUMS").write_text(f"{hashlib.sha256(zp.read_bytes()).hexdigest()}  {zp.name}\n")
print(f"  ok  {zp.name}: {', '.join(zipfile.ZipFile(zp).namelist())}")
