# Local signature data

No production signature database is included in this repository. Add only rules or databases you own or have permission to use. The application reports an error for deep scans until local signatures are present; it must not treat a missing database as a clean result.

YARA rule files can be placed under `update/yara/common`. Whole-file databases, when licensed for your use, can be placed under `db`. Keep source, version, and license details with every added data set. The local `update.cfg` is only an integrity manifest and is not an authenticity signature.
