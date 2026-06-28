"""Pipeline: API lookup → codec → BFS solver."""

from src.api import suggest_lock
from src.codec import decode_lock_code
from src.solver import solve_bfs


def solve_from_pins(
    pins: list[int],
    manual_couplings: list[list[int]] | None = None,
) -> dict:
    """Try API lookup first, fall back to manual couplings + BFS.

    Returns:
        {
            'found_in_db': bool,
            'code': str | None,
            'pins': list[int],
            'couplings': list[list[int]] | None,
            'solution': list[tuple[int, str]] | None,
            'solve_ms': float,
            'error': str | None,
        }
    """
    import time

    result: dict = {
        "found_in_db": False,
        "code": None,
        "pins": pins,
        "couplings": None,
        "solution": None,
        "solve_ms": 0.0,
        "error": None,
    }

    # --- 1. Try API lookup --------------------------------------------------
    code = suggest_lock(pins)
    if code:
        lock_data = decode_lock_code(code)
        if lock_data:
            result["found_in_db"] = True
            result["code"] = code
            result["couplings"] = lock_data["couplings"]
            # Use the authoritative pins from the database
            result["pins"] = lock_data["pins"]

    # --- 2. Fallback: manual couplings -------------------------------------
    if result["couplings"] is None:
        if manual_couplings is None:
            result["error"] = "Lock not in DB — enter couplings manually"
            return result
        result["couplings"] = manual_couplings

    # --- 3. Solve -----------------------------------------------------------
    t0 = time.perf_counter()
    solution = solve_bfs(result["pins"], result["couplings"])
    result["solve_ms"] = (time.perf_counter() - t0) * 1000

    if solution is None:
        result["error"] = result.get("error") or "No solution found"
    else:
        result["solution"] = solution

    return result
