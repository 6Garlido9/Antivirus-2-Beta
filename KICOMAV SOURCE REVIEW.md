# KicomAV 0.41 source review for Win Defender 2 V1.0

## Scope

The supplied KicomAV source was reviewed as text and is kept under its original `kicomav` package name. Its included MIT license and original file headers remain present. The initial static review found no obvious hidden upload, persistence, or dropper behavior; this is not a security audit and does not prove the source is safe.

## WD2 changes

The local fork adds WD2 distribution metadata, blocks signature/package update entry points when `WD2_LOCAL_ONLY=1`, and blocks `disinfect=True` requests when `WD2_NO_REMEDIATION=1`. WD2's own `Engine/wd2core` layer supplies local rules, calls `scan_file(..., disinfect=False)`, and reports detected, no-detection, and error states. The self-test checks the local YARA path and verifies both guards.

## Operating limits

- The scan worker does not call network update APIs. The optional public hash lookup is a separate browser action.
- The daemon and client components are not launched by WD2.
- File parsing occurs under the current Windows user's account. It is not a sandbox or security boundary.
- Archive parsing may use temporary files. Some archive support can rely on local helper programs; no guarantee is made that all parsers are isolated.
- Detection depends on the bundled database and parser coverage. A no-detection result is not proof of safety.
- The KicomAV database snapshot has unresolved redistribution terms; see `SIGNATURE DATA NOTICE.txt`.

## License handling

KicomAV's MIT license and upstream author credit remain in `Engine/KICOMAV-LICENSE` and the source headers. WD2 fork changes are described in `Engine/WD2_FORK_NOTES.md`. No claim is made that third-party KicomAV code or signature data was originally authored by Win Defender 2.
