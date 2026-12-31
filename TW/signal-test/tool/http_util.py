"""Small shared pieces: asking for a key without showing it, and polite JSON requests. Standard library only."""
import getpass, json, os, time, urllib.error, urllib.parse, urllib.request

def get_key(env, label):
    k = os.environ.get(env, "").strip() or getpass.getpass(f"{label} key (typed here only, not shown or saved): ").strip()
    if not k: raise SystemExit(f"no {label} key given")
    return k

def test_base(env, real):
    """Tests may point a provider at this computer only, so a key can never be sent anywhere else."""
    b = os.environ.get(env)
    if not b: return real
    if urllib.parse.urlparse(b).hostname != "127.0.0.1": raise SystemExit(f"{env} may only point at 127.0.0.1")
    return b

def get(url, headers, tries=6, wait=600, sleep=time.sleep):
    """Returns (status, body bytes). Waits and retries on rate limits, server errors and dropped connections."""
    for n in range(tries):
        try:
            q = urllib.request.Request(url, headers={"User-Agent": "signal-test/1"})
            for k, v in headers.items(): q.add_unredirected_header(k, v)      # a redirect must not carry the key elsewhere
            with urllib.request.urlopen(q, timeout=60) as r:
                return r.status, r.read()
        except urllib.error.HTTPError as e:
            if e.code not in (429, 500, 502, 503, 504): return e.code, e.read()
            pause, why = (wait if e.code == 429 else 30), f"HTTP {e.code}"
        except (urllib.error.URLError, TimeoutError, ConnectionError) as e:
            pause, why = 30, str(e)
        if n < tries - 1:
            print(f"  {why}; waiting {pause:.0f} s", flush=True); sleep(pause)
    raise SystemExit(f"gave up after {tries} tries ({why}). Nothing is lost: run the same command again to carry on.")
