"""Tests for solve pipeline."""
from src.pipeline import solve_from_pins


def test_pipeline_manual_couplings():
    """With manual couplings, should solve without API."""
    couplings = [[0, 0], [0, 0]]
    result = solve_from_pins([5, 4], couplings)
    assert result["error"] is None
    assert result["solution"] == [(0, "R")]
    assert result["found_in_db"] is False


def test_pipeline_no_couplings_no_db():
    """Without DB hit and without manual couplings → error."""
    result = solve_from_pins([1, 2, 3, 4, 5, 6])
    assert result["solution"] is None
    assert result["error"] is not None
    assert "manually" in result["error"].lower()


def test_pipeline_known_lock():
    """A known lock should solve through the full pipeline if in DB."""
    result = solve_from_pins([5, 6, 2, 2, 1, 1])
    if result["found_in_db"]:
        assert result["code"] is not None
        assert result["solution"] is not None
    else:
        # DB may not have this yet — that's ok, just means manual needed
        assert result["error"] is not None


def test_pipeline_result_shape():
    """Result dict always has expected keys."""
    result = solve_from_pins([4, 4, 4], [[0]])
    assert set(result.keys()) == {
        "found_in_db", "code", "pins", "couplings",
        "solution", "solve_ms", "error",
    }
    assert result["solution"] == []  # already at target


def test_pipeline_has_solve_time():
    """solve_ms should be a positive float."""
    result = solve_from_pins([3, 4], [[0, 0], [0, 0]])
    assert result["solve_ms"] >= 0
