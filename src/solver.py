"""BFS solver for Gothic Remake lockpick puzzles.

Target state: every pin at position 4.
Moves: select a disk, press L (+1) or R (-1).
A move is invalid if any affected disk leaves the range 1..7.
"""

from collections import deque


def solve_bfs(
    pins: list[int],
    couplings: list[list[int]],
    max_states: int = 200_000,
) -> list[tuple[int, str]] | None:
    """Find shortest sequence of moves to reach all-4 target.

    Args:
        pins: Starting pin positions (1..7), one per disk.
        couplings: n×n matrix. couplings[i][j]:
                   1  = j moves same direction as i
                   -1 = j moves opposite direction
                   0  = no coupling
        max_states: Abort if BFS queue exceeds this (avoid runaway).

    Returns:
        List of (disk_index, 'L'|'R') moves, or None if unsolvable.
    """
    n = len(pins)
    target = tuple([4] * n)
    start = tuple(pins)

    if start == target:
        return []

    visited = {start}
    queue: deque[tuple[tuple[int, ...], list[tuple[int, str]]]] = deque()
    queue.append((start, []))

    while queue:
        if len(visited) > max_states:
            return None

        state, path = queue.popleft()

        for direction, delta in [("L", 1), ("R", -1)]:
            for disk in range(n):
                # --- apply move -------------------------------------------------
                new = list(state)
                valid = True

                # Selected disk
                np_val = state[disk] + delta
                if not (1 <= np_val <= 7):
                    continue
                new[disk] = np_val

                # Coupled disks
                for other in range(n):
                    if other == disk:
                        continue
                    c = couplings[disk][other]
                    if c != 0:
                        coupled_delta = delta if c == 1 else -delta
                        no_val = state[other] + coupled_delta
                        if not (1 <= no_val <= 7):
                            valid = False
                            break
                        new[other] = no_val

                if not valid:
                    continue

                nt = tuple(new)
                if nt == target:
                    return path + [(disk, direction)]

                if nt not in visited:
                    visited.add(nt)
                    queue.append((nt, path + [(disk, direction)]))

    return None
