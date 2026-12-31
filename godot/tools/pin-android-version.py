#!/usr/bin/env python3
"""Pin the Android export presets to a build-specific version.

Godot's Android export reads `version/code` (bare number) and `version/name`
(quoted string) from the preset's [preset.N.options] section; it writes those
values into the built APK. Preview builds used to carry none, Godot fell back to
its own default (code 1), and every new APK had the same version as the one
already installed — the phone refused to install it ("недействительный пакет")
even with the fixed public test key. A new package can only install over the
existing one when its version code is strictly higher.

Rewrites only the ephemeral CI working copy with a code derived from the GitHub
run number (~monotonic across builds, inside the Android window of
[1, 2147483647]). Idempotent — reruns never duplicate stamps. The committed
preset file stays untouched.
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
    # never 0/1: previous preview installs already carry code 1
    code = max(2, min(code, MAX_CODE))
    path = "godot/export_presets.cfg"
    with open(path, encoding="utf-8") as f:
        text = f.read()
    # Drop any previously injected stamp so the file never grows one.
    text = re.sub(r'version/code\s*=\s*\d+\r?\n', "", text)
    text = re.sub(r'version/name\s*=\s*"[^"]*"\r?\n', "", text)

    inject = f'version/code={code}\nversion/name="1.0.{code}"\n'
    lines = text.splitlines(keepends=True)
    out = []
    android_preset = False
    injected = 0
    for line in lines:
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
    print(f"pinned versionCode={code} (version_name=1.0.{code}) into {injected} Android preset(s)")


if __name__ == "__main__":
    main()
