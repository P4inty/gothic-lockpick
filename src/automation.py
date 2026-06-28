"""Keyboard automation for Gothic Remake lockpicking.

Game controls:
  W/S — navigate plates (up/down)
  A/D — rotate selected plate (left/right)

Returns a log of keys pressed for debugging.
"""

import time

KEY_UP = "w"
KEY_DOWN = "s"
KEY_LEFT = "d"       # D → pin left (-1)
KEY_RIGHT = "a"      # A → pin right (+1)

PRESS_DELAY = 0.03
MOVE_DELAY = 0.08
NAV_DELAY = 0.04


def execute_solution(
    moves: list[tuple[int, str]],
    n_plates: int | None = None,
    up_key: str = "w",
    down_key: str = "s",
    left_key: str = "d",
    right_key: str = "a",
    press_delay: float = PRESS_DELAY,
    move_delay: float = MOVE_DELAY,
    nav_delay: float = NAV_DELAY,
    start_plate: int = 0,
) -> list[str]:
    """Execute moves. Returns log of keys pressed."""
    if not moves:
        return ["(no moves)"]

    import keyboard as kb

    if n_plates is None:
        n_plates = max(d for d, _ in moves) + 1

    time.sleep(0.8)

    current = start_plate
    log = []

    for i, (disk, direction) in enumerate(moves):
        dir_key = right_key if direction == "L" else left_key

        # Navigate — NEVER wrap, just go up or down
        nav_keys = []
        if disk > current:
            for _ in range(disk - current):
                kb.press(up_key)
                time.sleep(press_delay)
                kb.release(up_key)
                time.sleep(nav_delay)
                nav_keys.append(up_key.upper())
        elif disk < current:
            for _ in range(current - disk):
                kb.press(down_key)
                time.sleep(press_delay)
                kb.release(down_key)
                time.sleep(nav_delay)
                nav_keys.append(down_key.upper())
        current = disk

        # Rotate
        kb.press(dir_key)
        time.sleep(press_delay)
        kb.release(dir_key)
        time.sleep(move_delay)

        entry = f"{i+1}. {'+' + ','.join(nav_keys) + ' + ' if nav_keys else ''}{dir_key.upper()}"
        log.append(entry)

    return log


def execute_solution_threaded(
    moves: list[tuple[int, str]],
    n_plates: int | None = None,
    up_key: str = "w",
    down_key: str = "s",
    left_key: str = "d",
    right_key: str = "a",
    press_delay: float = PRESS_DELAY,
    move_delay: float = MOVE_DELAY,
    nav_delay: float = NAV_DELAY,
    start_plate: int = 0,
    abort_flag=None,
    step_callback=None,
) -> list[str]:
    """Execute moves in a thread. Supports abort + progress callback."""
    if not moves:
        return ["(no moves)"]

    import keyboard as kb

    if n_plates is None:
        n_plates = max(d for d, _ in moves) + 1

    time.sleep(0.8)

    current = start_plate
    log = []

    for i, (disk, direction) in enumerate(moves):
        if abort_flag and abort_flag.is_set():
            log.append(f"{i+1}. ABORTED")
            break

        dir_key = right_key if direction == "L" else left_key

        nav_keys = []
        if disk > current:
            for _ in range(disk - current):
                kb.press(up_key)
                time.sleep(press_delay)
                kb.release(up_key)
                time.sleep(nav_delay)
                nav_keys.append(up_key.upper())
        elif disk < current:
            for _ in range(current - disk):
                kb.press(down_key)
                time.sleep(press_delay)
                kb.release(down_key)
                time.sleep(nav_delay)
                nav_keys.append(down_key.upper())
        current = disk

        kb.press(dir_key)
        time.sleep(press_delay)
        kb.release(dir_key)
        time.sleep(move_delay)

        entry = f"{i+1}. {'+' + ','.join(nav_keys) + ' + ' if nav_keys else ''}{dir_key.upper()}"
        log.append(entry)

        if step_callback:
            step_callback(i + 1)

    return log
