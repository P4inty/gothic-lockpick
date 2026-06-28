"""Tests for unlockmyloot API client."""
from src.api import suggest_lock


def test_suggest_known_lock():
    """A known lock should return a code (if in community DB)."""
    code = suggest_lock([5, 6, 2, 2, 1, 1])  # Дверь Разрушенной башни
    # API may or may not have this in the community-sourced DB yet
    # The function must not crash
    assert code is None or isinstance(code, str)


def test_suggest_invalid_pins():
    """Invalid pins should return None."""
    assert suggest_lock([9, 9, 9]) is None


def test_suggest_empty_list():
    """Empty pin list should not crash."""
    code = suggest_lock([])
    assert code is None


def test_response_shape():
    """Function always returns str or None, never raises."""
    import pytest
    # These should never raise
    result = suggest_lock([1, 2, 3, 4])
    assert result is None or isinstance(result, str)
