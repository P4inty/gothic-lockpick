"""UnlockMyLoot lock code decoder. Converts base64url lock codes to (pins, couplings)."""

CODE_ABC = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_"


def decode_lock_code(code: str) -> dict | None:
    """Decode an unlockmyloot.com lock code.

    Bit-packed format (from unlockmyloot decodeConfigV2):
      - Each char encodes 6 bits via CODE_ABC
      - Header:  n_plates(3 bits, value+3) | flip(1 bit)
      - Pins:    n * 3 bits (value+1 → 1..7)
      - Couplings: n*(n-1) * 2 bits (0=none, 1=same, 2=opposite)

    Returns dict(n, flip, pins, couplings) or None on decode failure.
    """
    if not (5 <= len(code) <= 24):
        return None

    # --- extract bitstream ------------------------------------------------
    bits = []
    for ch in code:
        v = CODE_ABC.find(ch)
        if v < 0:
            return None
        for b in range(5, -1, -1):
            bits.append((v >> b) & 1)

    pos = 0

    def read(w: int) -> int:
        nonlocal pos
        v = 0
        for _ in range(w):
            v = (v << 1) | bits[pos]
            pos += 1
        return v

    # --- header -----------------------------------------------------------
    n = read(3) + 3
    if n < 3 or n > 8:
        return None

    expected_bits = 4 + n * 3 + n * (n - 1) * 2
    if len(bits) < expected_bits:
        return None

    flip = read(1) == 1

    # --- pins -------------------------------------------------------------
    pins: list[int] = []
    for _ in range(n):
        p = read(3)
        if p > 6:
            return None
        pins.append(p + 1)

    # --- coupling matrix --------------------------------------------------
    couplings = [[0] * n for _ in range(n)]
    for i in range(n):
        for j in range(n):
            if i == j:
                continue
            t = read(2)
            if t > 2:
                return None
            couplings[i][j] = {0: 0, 1: 1, 2: -1}[t]

    return {"n": n, "flip": flip, "pins": pins, "couplings": couplings}
