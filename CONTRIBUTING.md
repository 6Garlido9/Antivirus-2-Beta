# Contributing

This repository is a builder starter. Keep changes small, explain scan coverage precisely, and retain every third-party notice.

## Before opening a change

- Run `Engine\.venv\Scripts\python.exe Engine\scan_worker.py --selftest`.
- Run Python syntax checks for changed worker or engine modules.
- Build the WinForms app with the command in `README.md` when C# changes.
- Use harmless marker files for tests. Do not add or distribute malware samples.
- Do not add signature data unless its source and redistribution license are clear.
- Keep network updates, automatic cleanup, and sandbox claims out of the scan path unless separately designed and reviewed.

## Detection claims

Describe which rule set or scan path produced a match. A no-match result is not proof of safety, and the self-test is not a detection-coverage benchmark.
