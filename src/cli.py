"""CLI interface for quick lock solving."""

import sys
from src.pipeline import solve_from_pins


def main():
    if len(sys.argv) < 2:
        print("Usage: python -m src.cli PIN1 PIN2 PIN3 ...")
        print("Example: python -m src.cli 5 6 2 2 1 1")
        sys.exit(1)

    pins = [int(p) for p in sys.argv[1:]]
    print(f"Looking up lock: {pins}")

    result = solve_from_pins(pins)

    if result["found_in_db"]:
        print(f"  ✓ Found in database (code: {result['code']})")
        print(f"  Pins from DB: {result['pins']}")
    else:
        print("  ✗ Not found in database")

    if result["solution"]:
        n = len(result["solution"])
        print(f"\n  Solution ({n} move{'s' if n != 1 else ''}, "
              f"{result['solve_ms']:.1f} ms):")
        for i, (disk, direction) in enumerate(result["solution"], 1):
            print(f"    {i:3d}. Plate {disk + 1} → {direction}")
    else:
        print(f"\n  Error: {result['error']}")


if __name__ == "__main__":
    main()
