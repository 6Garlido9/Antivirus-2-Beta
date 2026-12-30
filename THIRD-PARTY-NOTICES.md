# Third party notices

Win Defender 2 V1.0 is a local application and integration layer. Components below remain third party and keep their original names and notices.

## KicomAV 0.41

- Author and copyright holder: Kei Choi.
- License: MIT. The complete supplied license is in `Engine/KICOMAV-LICENSE`.
- Modified WD2 fork files: `Engine/kicomav/__init__.py`, `Engine/kicomav/kavcore/k2updater.py`, and `Engine/kicomav/kavcore/k2scanner.py`.
- The fork adds WD2 metadata, an offline update guard, and a read-only remediation guard. Original headers and attribution are retained. See `Engine/WD2_FORK_NOTES.md`.
- The remaining Python files are bundled source from KicomAV 0.41 and are not represented as WD2-authored code.

## KicomAV signature data

The signature snapshot under `Signatures` was supplied from the separate `hanul93/kicomav-db` repository. Its README advertises GPL-2 and refers to a `LICENSE` file that was absent from the supplied archive. The nested ReversingLabs rule archive has its own MIT notice. This local project keeps the snapshot for evaluation; its redistribution terms have not been established.

## Python packages

The dependency versions are pinned in `Engine/requirements.lock.txt`. Package metadata and any included license files remain under `Engine/.venv/Lib/site-packages/*.dist-info`. Direct runtime dependencies include Rich, Requests, python-dotenv, yara-python, py7zr, rarfile, and pycabfile, plus their transitive dependencies. The application scan path does not use Requests or call the KicomAV updater.

## Other platform components

The desktop application uses the Windows .NET Framework and Windows Forms supplied by the operating system. No Microsoft Defender files or signatures are included.
