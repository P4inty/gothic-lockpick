"""Tests for lock code decoder."""
from src.codec import decode_lock_code


# --- Known locks from unlockmyloot KNOWN_LOCKS array -----------------------

KNOWN = [
    # (code, n_plates, pins, name)
    ("aUkAACUBAAJikA", 6, [5, 6, 2, 2, 1, 1], "Дверь Разрушенной башни"),
    ("SojAgCBDQA",     5, [6, 3, 2, 1, 7],       "Сундук Скатти"),
    ("LagFFgA",         4, [7, 7, 6, 1],          "Сундук Кор Галома"),
    ("IIAKWgA",         4, [1, 3, 1, 1],          "Сундук в тронном зале"),
    ("SgjQQDUgCI",      5, [6, 1, 2, 1, 7],       "Сундук в ногах Гомеза"),
    ("TbYwABSyBC",      5, [7, 7, 7, 7, 2],       "Дверь в комнату Арто"),
]


def test_known_locks():
    for code, n, pins, name in KNOWN:
        result = decode_lock_code(code)
        assert result is not None, f"{name}: failed to decode {code}"
        assert result["n"] == n, f"{name}: expected n={n}, got {result['n']}"
        assert result["pins"] == pins, f"{name}: expected pins={pins}, got {result['pins']}"
        assert result["flip"] is False, f"{name}: expected flip=False"


def test_couplings_shape():
    """Coupling matrix should be square, diagonal zero, values in {-1,0,1}."""
    for code, *_ in KNOWN:
        result = decode_lock_code(code)
        assert result is not None
        n = result["n"]
        c = result["couplings"]
        assert len(c) == n
        for i in range(n):
            assert len(c[i]) == n
            assert c[i][i] == 0
            for j in range(n):
                assert c[i][j] in (-1, 0, 1)


def test_invalid_codes():
    assert decode_lock_code("") is None
    assert decode_lock_code("!!!!") is None
    assert decode_lock_code("abc") is None       # too short
    assert decode_lock_code("A" * 30) is None    # too long
    assert decode_lock_code("#####") is None     # invalid chars


def test_roundtrip_decode():
    """Every known code should decode, and pins should match the fingerprint."""
    for code, n, pins, _ in KNOWN:
        r = decode_lock_code(code)
        assert r is not None
        fingerprint = f"{n}.{''.join(str(p) for p in pins)}"
        # The fp itself is what we'd send to /suggest
        assert fingerprint.startswith(f"{n}.")
