"""CI only, on a throwaway Mac: real pf. An open connection to the "server" must survive switching
protection on, everything else must be closed, and "off" must bring the internet back.
Usage: sudo python3 tests/mac-pf.py <path to happ-killswitch>"""
import json, os, socket, subprocess, sys, tempfile

if os.environ.get("CI") != "true" or sys.platform != "darwin":
    sys.exit("This test changes the firewall: it runs only in CI on macOS.")
APP, SERVER, OTHER = sys.argv[1], "1.1.1.1", "8.8.8.8"

def apply(action):
    ep = {"address": SERVER, "port": 80, "protocol": "tcp"}
    rule = {"Id": "server0", "Remote": SERVER, "Protocol": "tcp", "Port": 80, "LocalPort": 0}
    d = {"action": action, "lang": "en", "tunnel": None, "tunnelAddrs": [], "endpoints": [ep], "rules": [rule]}
    with tempfile.NamedTemporaryFile("w", suffix=".json", delete=False) as f: json.dump(d, f)
    try: subprocess.run([APP, "--apply", f.name], check=True, timeout=60)
    finally: os.unlink(f.name)

def ask(s):
    s.sendall(b"GET / HTTP/1.1\r\nHost: 1.1.1.1\r\nConnection: keep-alive\r\n\r\n")
    return s.recv(4096).startswith(b"HTTP/1.1")

def reaches(host, port):
    try: socket.create_connection((host, port), 5).close(); return True
    except OSError: return False

res = []
def check(ok, name): res.append((ok, name))

live = socket.create_connection((SERVER, 80), 10); live.settimeout(10)
check(ask(live), "before: connection to the server works")
check(reaches(OTHER, 443), "before: another address is reachable")
try:
    apply("on")
    try: alive = ask(live)
    except OSError: alive = False
    check(alive, "on: the already open connection survives")
    check(reaches(SERVER, 80), "on: a new connection to the server works (reconnect)")
    check(not reaches(OTHER, 443), "on: another address is blocked")
finally:
    apply("off")
check(reaches(OTHER, 443), "off: the internet is back")
for ok, name in res: print("ok  " if ok else "FAIL", name)
sys.exit(0 if all(ok for ok, _ in res) else 1)
