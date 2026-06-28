"""Tests for BFS lockpick solver."""
from src.solver import solve_bfs


def test_already_solved():
    """Already at target → empty solution."""
    result = solve_bfs([4, 4, 4], [[0, 0, 0], [0, 0, 0], [0, 0, 0]])
    assert result == []


def test_simple_no_couplings():
    """2 disks, no couplings. Disk 0 at 5 → one move R."""
    couplings = [[0, 0], [0, 0]]
    result = solve_bfs([5, 4], couplings)
    assert result == [(0, "R")]


def test_one_disk():
    """One disk from 1 → 4 needs 3×L."""
    result = solve_bfs([1], [[0]])
    assert result is not None
    assert len(result) == 3
    assert all(d == 0 and m == "L" for d, m in result)


def test_coupled_same_direction():
    """Disk 0 coupled to disk 1 same direction.
    Start [5,4], moving 0 R → [4,3], then 1 L → [4,4]."""
    couplings = [[0, 1], [0, 0]]
    result = solve_bfs([5, 4], couplings)
    assert result is not None
    assert len(result) >= 2


def test_coupled_opposite():
    """Disk 0 coupled opposite to disk 1."""
    couplings = [[0, -1], [0, 0]]
    result = solve_bfs([5, 3], couplings)
    assert result is not None


def test_coupling_matrix_shape():
    """Full coupling matrix from a known lock should work."""
    # 4-plate lock from codec test: pins [7,7,6,1] ("Сундук Кор Галома")
    from src.codec import decode_lock_code

    data = decode_lock_code("LagFFgA")
    assert data is not None
    result = solve_bfs(data["pins"], data["couplings"])
    assert result is not None
    # Should find a solution


def test_solution_reaches_target():
    """Verify that executing the solution actually reaches all-4."""
    pins = [5, 2, 7, 1, 4]
    couplings = [[0, 0, 0, 0, 0] for _ in range(5)]
    result = solve_bfs(pins, couplings)
    assert result is not None

    # Simulate
    state = list(pins)
    for disk, direction in result:
        delta = 1 if direction == "L" else -1
        state[disk] += delta
        # Apply couplings
        for other in range(len(pins)):
            if other == disk:
                continue
            c = couplings[disk][other]
            if c == 1:
                state[other] += delta
            elif c == -1:
                state[other] -= delta
    assert state == [4, 4, 4, 4, 4]


def test_max_states_limit():
    """max_states should abort on impossibly large search."""
    # Intentionally impossible starting from extremes with no couplings
    result = solve_bfs([1] * 8, [[0] * 8 for _ in range(8)], max_states=100)
    assert result is None  # Should abort before finding solution
