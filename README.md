# Antivirus 2 Beta · Win Defender 2 starter core

**A local Windows file-scanner starter for builders who want to make their own tools.** V1.0 pairs a small WinForms front end with a Python scan-policy layer and a modified, credited KicomAV engine.

This is a learning and extension core, not a finished antivirus, a sandbox, or a replacement for Microsoft Defender. It ships without malware signatures because the license for the supplied signature snapshot is unresolved. The self-test works without signature data; actual scans report an error until you add rules you have permission to use.

## What is here

- `WinDefender2.cs` — the Windows desktop UI, local hash check, manifest status, and opt-in public hash lookup.
- `Engine/wd2core/` — Win Defender 2's scan orchestration and offline/read-only policy.
- `Engine/scan_worker.py` — a small process bridge used by the UI.
- `Engine/kicomav/` — the KicomAV 0.41 scanning-source subset used by this desktop core, retained under its upstream name and MIT notice.
- `Engine/selftest-rules/` — a harmless WD2-only YARA marker for the self-test.
- `examples/yara/` — a generic rule template with a harmless marker.
- `Signatures/` — empty slots for signature data you own or may use.

## Build on Windows

1. Install Python 3.10 or later and the Windows .NET Framework compiler.
2. From the repository root, create the local Python environment and install pinned packages:

   ```powershell
   py -3.13 -m venv Engine\.venv
   Engine\.venv\Scripts\python.exe -m pip install -r Engine\requirements.lock.txt
   ```

3. Build the desktop app:

   ```powershell
   & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /codepage:65001 /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /out:"Win Defender 2.exe" .\WinDefender2.cs
   ```

4. Verify the local worker without a malware sample:

   ```powershell
   Engine\.venv\Scripts\python.exe Engine\scan_worker.py --selftest
   ```

The self-test checks the local YARA path and verifies that the WD2 fork blocks update and cleanup requests. It does not measure malware detection coverage.

The upstream KicomAV README is included for attribution and reference. This starter does not include KicomAV's CLI or daemon components.

## Add your own rules

Use the harmless example in `examples/yara/basic-rule-template.yar` as a starting point. Review and test each rule, keep its provenance and license, then place rules you are allowed to use under `Signatures\update\yara\common`. The app never downloads signature updates. A manifest hash match checks local consistency only; it does not authenticate a publisher.

Do not commit signature databases or rules from another project unless their licenses allow redistribution. The earlier local `kicomav-db` snapshot is intentionally absent from this public starter.

## Safety and privacy limits

- The selected file is read by parsers under the current Windows user's account. It is not executed by the UI, but parsing is not sandboxed and archive handling may use temporary files.
- No automatic deletion, quarantine, disinfection, or network signature update is exposed by the WD2 scan path.
- A no-match result means only that the installed rules did not match. Keep Microsoft Defender enabled.
- Optional VirusTotal lookup sends the file's SHA-256 hash to a public service after confirmation. It does not send the file bytes; the service may store the query.

## Licensing

The MIT license at the repository root applies to original Win Defender 2 code and project materials. KicomAV source retains its own MIT license and author credit. Other package notices are in `THIRD-PARTY-NOTICES.md`.
