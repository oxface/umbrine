"""Canonicalize unsigned, locally built snapshot packages for locked consumer restores.

Keep entry content unchanged, sort names, use fixed ZIP metadata and stored entries.
ZIP_STORED avoids compression-library differences between build environments.
Never apply this to signed or remotely published packages.
"""
from pathlib import Path
import sys
import zipfile

path = Path(sys.argv[1])
with zipfile.ZipFile(path) as archive:
    entries = {name: archive.read(name) for name in archive.namelist()}
if any(name.lower().endswith('.signature.p7s') for name in entries):
    raise SystemExit('Refusing to rewrite a signed NuGet package.')
output = path.with_suffix('.normalized')
with zipfile.ZipFile(output, 'w', compression=zipfile.ZIP_STORED) as archive:
    for name, content in sorted(entries.items()):
        entry = zipfile.ZipInfo(name, date_time=(1980, 1, 1, 0, 0, 0))
        entry.create_system = 3
        entry.external_attr = 0o100644 << 16
        archive.writestr(entry, content)
output.replace(path)
