#!/usr/bin/env python3
"""Pull the Elliott engine out of a TideWatch HTML file and fingerprint it.

    python freeze.py path/to/tidewatch-elliott-scanner.html            # print the fingerprint
    python freeze.py path/to/tidewatch-elliott-scanner.html --write    # write ../engine/ (refuses to overwrite)

The engine is the first plain <script> block: everything from the EWT banner to window.EWT.
Line endings are normalised to LF first, so a Windows checkout gives the same fingerprint."""
import hashlib, json, pathlib, re, sys

HERE = pathlib.Path(__file__).resolve().parent
ENGINE_DIR = HERE.parent / "engine"

def extract(html_path):
    text = pathlib.Path(html_path).read_bytes().decode("utf-8").replace("\r\n", "\n")
    m = re.search(r"<script>\n(.*?)</script>", text, re.S)
    if not m or "window.EWT = {" not in m.group(1):
        raise SystemExit("no engine block found: the first <script> does not define window.EWT")
    v = re.search(r"const APP_VERSION='([^']+)'", text)
    return m.group(1), (v.group(1) if v else "unknown")

def sha(code):
    return hashlib.sha256(code.encode("utf-8")).hexdigest()

def load_frozen():
    """The frozen engine, checked against its recorded hash. Any change stops the run."""
    meta = json.loads((ENGINE_DIR / "FROZEN.json").read_text(encoding="utf-8"))
    code = (ENGINE_DIR / meta["file"]).read_bytes().decode("utf-8").replace("\r\n", "\n")
    if sha(code) != meta["sha256"]:
        raise SystemExit("the frozen engine file no longer matches its recorded hash; stop and restore it")
    return code, meta

if __name__ == "__main__":
    code, ver = extract(sys.argv[1])
    print(f"version {ver}\nsha256  {sha(code)}")
    if "--write" in sys.argv:
        if (ENGINE_DIR / "FROZEN.json").exists():
            raise SystemExit("already frozen")
        ENGINE_DIR.mkdir(exist_ok=True)
        name = f"tidewatch-engine-{ver}.js"
        (ENGINE_DIR / name).write_bytes(code.encode("utf-8"))
        (ENGINE_DIR / "FROZEN.json").write_text(json.dumps({"version": ver, "file": name, "sha256": sha(code)}, indent=1) + "\n")
