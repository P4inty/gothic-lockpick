"""API client for unlockmyloot.com lock database."""

import requests

API_BASE = "https://api.unlockmyloot.com"
HEADERS = {
    "Origin": "https://unlockmyloot.com",
    "User-Agent": "GothicLockpickOverlay/1.0",
}

# Curated known locks from unlockmyloot KNOWN_LOCKS (client-side cache).
# fp = "N.p1p2...", code = base64url lock code.
KNOWN_LOCKS: dict[str, str] = {
    "6.562211":  "aUkAACUBAAJikA",      # Дверь Разрушенной башни
    "5.63217":   "SojAgCBDQA",          # Сундук Скатти
    "4.7761":    "LagFFgA",             # Сундук Кор Галома
    "6.665714":  "a2YMQAAIiECEAA",      # Сундук в спальне Кор Галома
    "6.151726":  "YQY0gBgAAGACIE",      # Сундук в кузнице Болотного лагеря
    "5.37265":   "RY2VUBQAiA",          # Склад Рисового лорда (3-й этаж)
    "6.215431":  "YiNAIJpEEAiAAA",      # Дверь в покои Гомеза
    "4.1311":    "IIAKWgA",             # Сундук в тронном зале у Гомеза
    "6.141571":  "YMTCAKIgIEBiAA",      # Дверь в темнице с призраком
    "7.1131767": "gBDXAECQhAAQAQAIRAA",  # Ключ от темницы Арлина
    "6.732626":  "bI02qgAAIBgEAg",      # Винный погреб Гомеза
    "5.61217":   "SgjQQDUgCI",          # Сундук в ногах Гомеза
    "6.317122":  "ZDAkKqACQECQAA",      # Сундук у стены в покоях Гомеза
    "7.7647275": "jV46BEAAIAAAJLASAAA",  # Сундук у кровати Ворона
    "5.77772":   "TbYwABSyBC",          # Дверь в комнату Арто
    "6.433216":  "ZpEUEAAAgASIAk",      # Сундук у дальней кровати Арто
    "6.265657":  "Y2WYAEGAAIGEAY",      # Сундук у ближней кровати Арто
    "6.127765":  "YHayiAREIAIABE",      # Дверь на этаже спален покоев
    "5.45777":   "RzbBFITEQQ",          # Сундук у дальней кровати (спальни)
    "6.363777":  "ZVbYAEKEBgECAA",      # Сундук у ближней кровати (спальни)
    "6.764554":  "bVyMKQAAGQAAWA",      # Левый сундук в башне Ворона
    "6.722137":  "bEhYigAEVCQEAA",      # Правый сундук в башне Ворона
    "6.235761":  "YqahUKAAACIIAA",      # Сундук у лестницы (2-й этаж)
    "5.27567":   "Q6XCAhAglI",          # Второй сундук на 2-м этаже
    "5.22657":   "QmzSSoBAAg",          # Сундук у входа (3-й этаж)
    "5.37131":   "RYIBEylAIA",          # Пустой сундук (3-й этаж)
    "7.4667174": "h24ZgUAAEAQgAwAKQAA", # Сундук с эликсирами (4-й этаж)
    "6.572357":  "aYqYiAQgCACABA",      # Сундук с едой (4-й этаж)
    "6.541162":  "aMCmkAAGBBYAAA",      # Сундук на вершине башни Ворона
    "6.517764":  "aDasBgBgCAACCA",      # Ящик у огненного ящера
    "5.43725":   "RrGUCRKQIQ",          # Сундук в подвале таверны
    "6.244627":  "Yt05ARCBAAARCA",      # (additional known lock)
}


def _make_fingerprint(pins: list[int]) -> str:
    """Build unlockmyloot fingerprint: 'N.p1p2...'"""
    return f"{len(pins)}.{''.join(str(p) for p in pins)}"


def suggest_lock(pins: list[int], timeout: float = 5.0) -> str | None:
    """Look up a lock code for the given pin positions.

    Checks local KNOWN_LOCKS cache first, then queries the community API.

    Args:
        pins: Pin positions (1..7), one per plate.
        timeout: Request timeout in seconds.

    Returns:
        Lock code string (base64url) if found, None otherwise.
    """
    fp = _make_fingerprint(pins)

    # 1. Local curated cache
    if fp in KNOWN_LOCKS:
        return KNOWN_LOCKS[fp]

    # 2. Community API
    try:
        resp = requests.get(
            f"{API_BASE}/suggest",
            params={"pins": fp},
            headers=HEADERS,
            timeout=timeout,
        )
        data = resp.json()
        if data.get("found") and data.get("code"):
            return data["code"]
    except Exception:
        pass

    return None

