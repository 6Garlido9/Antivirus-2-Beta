"""Win Defender 2 scan policy around the locally bundled KicomAV fork.

WD2 owns this integration layer. The underlying detection engine remains
derived from KicomAV and is credited in the adjacent third-party notices.
"""

from __future__ import annotations

import os
import tempfile
from dataclasses import dataclass
from pathlib import Path
from typing import Optional


SELFTEST_MARKER = "WD2_SELFTEST_7F91A6"
SELFTEST_RULE_NAME = "WinDefender2.SelfTest"


@dataclass(frozen=True)
class ScanOutcome:
    status: str
    detail: str = ""


def _configure_local_engine(engine_root: Path, self_test: bool) -> Path:
    app_root = engine_root.parent
    rules_root = app_root / "Signatures" / "update"
    plugin_root = engine_root / "kicomav" / "plugins"

    if not plugin_root.joinpath("kicom.lst").is_file():
        raise RuntimeError("The local KicomAV plugin manifest is missing.")
    if not rules_root.is_dir():
        raise RuntimeError("The local signature snapshot is missing.")

    # The desktop app uses only bundled rules. It never calls either updater.
    # These fork-level guards also reject accidental update/remediation calls.
    os.environ["WD2_LOCAL_ONLY"] = "1"
    os.environ["WD2_NO_REMEDIATION"] = "1"
    os.environ["SYSTEM_RULES_BASE"] = str(rules_root)
    os.environ["USER_RULES_BASE"] = str(engine_root / "selftest-rules") if self_test else ""
    os.environ["KICOMAV_SUPPRESS_WARNINGS"] = "1"
    return plugin_root


def _has_local_signature_data(app_root: Path) -> bool:
    db_root = app_root / "Signatures" / "db"
    update_root = app_root / "Signatures" / "update"
    if any((db_root / name).is_file() for name in ("adware.mdb", "emalware.mdb")):
        return True
    yara_root = update_root / "yara"
    if yara_root.is_dir():
        supported = {".yar", ".yara", ".yac", ".yarc", ".zip"}
        if any(path.is_file() and path.suffix.lower() in supported for path in yara_root.rglob("*")):
            return True
    kicomav_root = update_root / "kicomav"
    if kicomav_root.is_dir() and any(path.is_file() for path in kicomav_root.rglob("*")):
        return True
    return False


def _scan_with_engine(engine_root: Path, target: Path, self_test: bool):
    plugin_root = _configure_local_engine(engine_root, self_test)
    from kicomav import Scanner

    with Scanner(plugins_path=str(plugin_root), verbose=False) as scanner:
        return scanner, scanner.scan_file(str(target), disinfect=False)


def scan_file(engine_root: Path, selected_path: str) -> ScanOutcome:
    """Scan one user-selected file with bundled local signatures only."""
    engine_root = Path(engine_root).resolve()
    target = Path(selected_path).expanduser().resolve(strict=True)
    if not target.is_file():
        return ScanOutcome("ERROR", "The selected path is not a regular file.")
    if not _has_local_signature_data(engine_root.parent):
        return ScanOutcome(
            "ERROR",
            "No local signature data is installed. Add signature files you have permission to use under Signatures. This starter cannot assess the file yet.",
        )

    _, result = _scan_with_engine(engine_root, target, self_test=False)
    if result.error:
        return ScanOutcome("ERROR", result.error)
    if result.infected:
        return ScanOutcome("DETECTED", result.malware_name or "Unknown detection")
    return ScanOutcome(
        "NO_DETECTION",
        "The local scan completed without a matching signature. This is not proof that the file is safe.",
    )


def self_test(engine_root: Path) -> ScanOutcome:
    """Exercise the local YARA path and WD2's offline/read-only policy."""
    engine_root = Path(engine_root).resolve()
    with tempfile.TemporaryDirectory(prefix="wd2-selftest-") as temporary:
        target = Path(temporary) / "wd2-selftest.txt"
        target.write_text(
            "Win Defender 2 harmless scanner self-test marker: " + SELFTEST_MARKER + "\n",
            encoding="utf-8",
        )

        scanner, result = _scan_with_engine(engine_root, target, self_test=True)
        if result.error:
            return ScanOutcome("ERROR", result.error)
        if not result.infected or result.malware_name != SELFTEST_RULE_NAME:
            return ScanOutcome("SELFTEST_FAIL", result.malware_name or "The local YARA test rule did not match.")

        # Check that the modified fork blocks the two sensitive actions even
        # when a caller asks for them. The file is the harmless marker above.
        blocked_scan = scanner.scan_file(str(target), disinfect=True)
        if not blocked_scan.error or "read-only policy" not in blocked_scan.error:
            return ScanOutcome("SELFTEST_FAIL", "The read-only remediation guard did not block the request.")
        if not target.is_file():
            return ScanOutcome("SELFTEST_FAIL", "The harmless test file was unexpectedly changed.")

        import requests
        import urllib.request
        from kicomav.kavcore.k2updater import update

        network_calls = []
        def network_forbidden(*args, **kwargs):
            network_calls.append(args[0] if args else "network")
            raise AssertionError("The WD2 self-test caught an attempted network update.")

        original_get = requests.get
        original_urlretrieve = urllib.request.urlretrieve
        requests.get = network_forbidden
        urllib.request.urlretrieve = network_forbidden
        try:
            blocked_update = update()
        finally:
            requests.get = original_get
            urllib.request.urlretrieve = original_urlretrieve

        if network_calls or blocked_update.success or not any("local-only policy" in item for item in blocked_update.errors):
            return ScanOutcome("SELFTEST_FAIL", "The offline update guard did not block the request.")

        return ScanOutcome(
            "SELFTEST_OK",
            "The local KicomAV/YARA path detected WD2's harmless test marker. The fork also blocked update and cleanup requests. No malware sample was used.",
        )
