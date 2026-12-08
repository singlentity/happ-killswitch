"""Packs the published Linux/macOS builds into archives with the executable bit set.
Linux:  dist/happ-killswitch-linux-<arch>.tar.gz   (one file)
macOS:  dist/HappKillSwitch-macos-<arch>.tar.gz    (HappKillSwitch.app)
Runs on any OS; only reads build/ and writes dist/."""
import io, os, sys, tarfile, time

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
<key>CFBundleShortVersionString</key><string>4.0</string>
<key>CFBundleVersion</key><string>4.0</string>
<key>LSMinimumSystemVersion</key><string>11.0</string>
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
            with tarfile.open(os.path.join(DIST, "HappKillSwitch-macos-%s.tar.gz" % arch), "w:gz") as t:
                app = "HappKillSwitch.app/Contents/"
                add(t, app + "Info.plist", PLIST.encode())
                with open(os.path.join(ROOT, "unix", "icon.png"), "rb") as f:
                    add(t, app + "Resources/icon.icns", icns(f.read()))
                for name in sorted(os.listdir(d)):
                    add(t, app + "MacOS/" + name, path=os.path.join(d, name), mode=0o755)
    print("PACK OK:", ", ".join(sorted(os.listdir(DIST))))

if __name__ == "__main__":
    sys.exit(main())
