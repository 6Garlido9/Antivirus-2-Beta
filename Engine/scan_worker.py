"""Command-line bridge from the Win Defender 2 desktop UI to its local core."""

import base64
import sys
import traceback
from pathlib import Path

from wd2core.scanner import scan_file, self_test


def emit(status: str, message: str = "") -> None:
    payload = base64.b64encode(message.encode("utf-8", errors="replace")).decode("ascii")
    print(f"{status}\t{payload}", flush=True)


def main() -> int:
    engine_root = Path(__file__).resolve().parent
    try:
        if sys.version_info < (3, 10):
            emit("ERROR", "Python 3.10 or later is required.")
            return 2

        if len(sys.argv) == 2 and sys.argv[1] == "--selftest":
            outcome = self_test(engine_root)
        elif len(sys.argv) == 2:
            try:
                selected_path = base64.b64decode(sys.argv[1], validate=True).decode("utf-8")
            except Exception:
                emit("ERROR", "The scan worker received an invalid file path.")
                return 2
            outcome = scan_file(engine_root, selected_path)
        else:
            emit("ERROR", "The scan worker received invalid arguments.")
            return 2

        emit(outcome.status, outcome.detail)
        return 0 if outcome.status in ("DETECTED", "NO_DETECTION", "SELFTEST_OK") else 1
    except Exception as exc:
        detail = str(exc).strip() or traceback.format_exc()
        emit("ERROR", detail)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
