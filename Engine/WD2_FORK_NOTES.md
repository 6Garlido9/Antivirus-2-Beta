# Win Defender 2 local engine fork notes

This folder contains the KicomAV 0.41 scanning-source subset under its original package name. Win Defender 2's own policy and orchestration live in `wd2core` and `scan_worker.py`. The upstream CLI and daemon modules are not included or launched.

## Local changes

- `kicomav/__init__.py` adds WD2 distribution metadata while preserving KicomAV's original author and version fields.
- `kicomav/kavcore/k2updater.py` refuses package and signature network updates when `WD2_LOCAL_ONLY=1` is set. The WD2 worker sets this flag before importing the engine.
- `kicomav/kavcore/k2scanner.py` refuses `disinfect=True` when `WD2_NO_REMEDIATION=1` is set. The WD2 worker sets this flag and always requests `disinfect=False`.
- `wd2core/scanner.py` validates local assets, supplies the local signature path, runs one-file scans, and implements a harmless self-test for the YARA path and both policy guards.
- `scan_worker.py` is the small process boundary used by the desktop UI. It accepts a base64-encoded local path, emits one structured status record, and does not call network update APIs.

## Boundaries

The fork still uses KicomAV parsers and plugins. It is not a newly written antivirus engine, a sandbox, or an independently audited security boundary. A selected file is parsed under the current Windows user's account. Archive scanning may use temporary files and parser helpers. Keep Microsoft Defender enabled and use a disposable virtual machine for untrusted samples if isolation is needed.

KicomAV's original MIT license and attribution remain in `KICOMAV-LICENSE` and the source headers. These notes describe WD2 changes; they do not replace the upstream license.
