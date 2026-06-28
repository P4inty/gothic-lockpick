"""mitmproxy addon: randomize X-Device-Hash on requests to supabase.co.

Usage:
    mitmdump -s device_spoof.py --mode upstream:https://jpzxoaumwnmtyhcjhsvq.supabase.co
"""

import random
import string
from mitmproxy import http


def _random_hash() -> str:
    """Generate a random hex hash matching the device_hash format."""
    return "".join(random.choices(string.hexdigits.lower(), k=64))


def request(flow: http.HTTPFlow) -> None:
    if "supabase.co" in flow.request.pretty_host:
        flow.request.headers["X-Device-Hash"] = _random_hash()
