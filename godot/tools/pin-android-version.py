#!/usr/bin/env python3
"""Pin the Android export presets to a build-specific versionCode.

Every preview run used to ship the preset file exactly as committed, where no
Android preset declares package/version_code or package/version_name. Godot then
falls back to its own default, every APK carries the SAME version code, and the
phone refuses each new APK as an update of the installed one — "недействительный
pакет" — even with the fixed public test key and v1+v2 signatures. A new package
can only install over an installed one when its version code is strictly higher.

This rewrites only the ephemeral CI working copy with a version derived from the
GitHub run number (monotonic across builds, inside the Android window of
[1, 2147483647]) and is idempotent, so rerunning it never duplicates stamps.
The committed preset file always stays clean.
"""
import re
import sys

MAX_CODE = 2147483647


def main() -> None:
    code_arg = sys.argv[1] if len(sys.argv) > 1 else "0"
    try:
        code = int(code_arg)
    except ValueError:
        code = 1
    code = max(2, min(code, MAX_CODE))
    path = "godot/export_presets.cfg"
    with open(path, encoding="utf-8") as f:
        text = f.read()
    # Idempotent: remove any previously injected stamp so the file never grows one.
    text = re.sub(r'package/version_code="[^"]*"\r?\n', "", text)
    text = re.sub(r'package/version_name="[^"]*"\r?\n', "", text)

    inject = f'package/version_code="{code}"\npackage/version_name="1.0.{code}"\n'
    lines = text.splitlines(keepends=True)
    out = []
    android_preset = False
    injected = 0
    for line in lines:
        # The bare "[preset.N]" section restores the flag; name= decides if this is Android.
        if re.match(r"^\[preset\.\d+\]\s*$", line):
            android_preset = False
        elif line.startswith("name=") and re.search(r"android", line, re.IGNORECASE):
            android_preset = True
        if re.match(r"^\[preset\.\d+\.options\]\s*$", line) and android_preset:
            out.append(line)
            out.append(inject)
            injected += 1
            android_preset = False
            continue
        out.append(line)
    if injected == 0:
        sys.exit("no Android preset found in " + path)
    with open(path, "w", encoding="utf-8") as f:
        f.write("".join(out))
    print(
        f"pinned Android versionCode={code} (version_name=1.0.{code}) "
        f"into {injected} Android preset(s)"
    )


if __name__ == "__main__":
    main()
