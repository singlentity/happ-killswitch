"""Packs the published Linux/macOS builds into archives with the executable bit set.
Linux:  dist/happ-killswitch-linux-<arch>.tar.gz   (one file)
macOS:  dist/HappKillSwitch-macos-<arch>.tar.gz    (HappKillSwitch.app, only on a Mac)
Apple Silicon refuses to start unsigned programs, so the app is signed with codesign
(ad-hoc) and is never packed on a system that cannot sign it."""
import io, os, re, shutil, subprocess, sys, tarfile, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BUILD, DIST = os.path.join(ROOT, "build"), os.path.join(ROOT, "dist")

PLIST = """<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleName</key><string>Kill Switch</string>
<key>CFBundleDisplayName</key><string>Kill Switch</string>
<key>CFBundleIdentifier</key><string>io.github.happ-killswitch</string>
<key>CFBundleExecutable</key><string>happ-killswitch</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleShortVersionString</key><string>@VERSION@</string>
<key>CFBundleVersion</key><string>@VERSION@</string>
<key>LSMinimumSystemVersion</key><string>12.0</string>
<key>NSHighResolutionCapable</key><true/>
<key>CFBundleIconFile</key><string>icon</string>
</dict></plist>
"""

def icns(png):
    """Apple icon file with one 512 px PNG entry (ic09)."""
    import struct
    entry = b"ic09" + struct.pack(">I", len(png) + 8) + png
    return b"icns" + struct.pack(">I", len(entry) + 8) + entry

def add(tar, arc, data=None, path=None, mode=0o644):
    if path is not None:
        with open(path, "rb") as f: data = f.read()
    info = tarfile.TarInfo(arc); info.size = len(data); info.mode = mode; info.mtime = int(time.time())
    tar.addfile(info, io.BytesIO(data))

def version():
    with open(os.path.join(ROOT, "src", "Core.cs"), encoding="utf-8") as f:
        return re.search(r'string Version = "([0-9.]+)"', f.read()).group(1)

def mac_app(arch, published):
    """Builds and signs HappKillSwitch.app, then packs it."""
    work = os.path.join(BUILD, "app-" + arch)
    shutil.rmtree(work, ignore_errors=True)
    app = os.path.join(work, "HappKillSwitch.app")
    macos, res = os.path.join(app, "Contents", "MacOS"), os.path.join(app, "Contents", "Resources")
    os.makedirs(macos); os.makedirs(res)
    with open(os.path.join(app, "Contents", "Info.plist"), "w", encoding="utf-8") as f:
        f.write(PLIST.replace("@VERSION@", version()))
    with open(os.path.join(ROOT, "unix", "icon.png"), "rb") as src, open(os.path.join(res, "icon.icns"), "wb") as dst:
        dst.write(icns(src.read()))
    for name in sorted(os.listdir(published)):
        target = os.path.join(macos, name)
        shutil.copyfile(os.path.join(published, name), target); os.chmod(target, 0o755)
    # libraries first, the bundle (with its main program) last
    for name in sorted(os.listdir(macos)):
        if name.endswith(".dylib"):
            subprocess.check_call(["codesign", "--force", "--sign", "-", os.path.join(macos, name)])
    subprocess.check_call(["codesign", "--force", "--sign", "-", app])
    subprocess.check_call(["codesign", "--verify", "--deep", "--strict", "--verbose=2", app])
    out = os.path.join(DIST, "HappKillSwitch-macos-%s.tar.gz" % arch)
    subprocess.check_call(["tar", "--no-xattrs", "--no-mac-metadata", "-czf", out, "-C", work, "HappKillSwitch.app"])

def main():
    os.makedirs(DIST, exist_ok=True)
    for arch in ("x64", "arm64"):
        src = os.path.join(BUILD, "linux-" + arch, "happ-killswitch")
        if os.path.exists(src):
            with tarfile.open(os.path.join(DIST, "happ-killswitch-linux-%s.tar.gz" % arch), "w:gz") as t:
                add(t, "happ-killswitch", path=src, mode=0o755)
                add(t, "happ-killswitch.png", path=os.path.join(ROOT, "unix", "icon.png"))
        d = os.path.join(BUILD, "osx-" + arch)
        if os.path.isdir(d):
            if sys.platform == "darwin": mac_app(arch, d)
            else: print("SKIPPED macOS %s: it can only be signed on a Mac (GitHub workflow \"macOS\")" % arch)
    print("PACK OK:", ", ".join(sorted(os.listdir(DIST))))

if __name__ == "__main__":
    sys.exit(main())
