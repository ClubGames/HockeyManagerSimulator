#!/usr/bin/env bash
# CI wrapper (android-emulator-runner runs one shell line). Only the x86_64 build runs: the real arm64 APK under
# the emulator's ARM translation aborts inside the translator itself (an undefined instruction, both with Vulkan
# and OpenGL), which says nothing about the game.
OUT="$RUNNER_TEMP/android-logs"; mkdir -p "$OUT"
for apk in "$ALT_APKS"/jint-*.apk; do
  [ -f "$apk" ] || continue
  label=$(basename "$apk" .apk)
  STEPS="jint-exec load" NO_MATCH=1 bash godot/tools/android-emulator-smoke.sh "$apk" "$label" "$OUT"; echo "$label=$?" >> "$RUNNER_TEMP/android-status"
done
# The released arm64 APK is not run (see above) but must install: the package manager parses the manifest,
# checks the signature and the native libraries just as a phone does.
if [ -f "${ARM_APK:-}" ]; then
  adb uninstall com.clubgames.hockeymanager.godotpreview >/dev/null 2>&1 || true
  if adb install "$ARM_APK" > "$OUT/arm64-install.txt" 2>&1; then
    echo "::notice title=Android arm64 APK installs::$(tr '\n' ' ' < "$OUT/arm64-install.txt" | cut -c1-300)"
    echo "arm64-install=0" >> "$RUNNER_TEMP/android-status"
  else
    echo "::error title=Android arm64 APK install failed::$(tr '\n' ' ' < "$OUT/arm64-install.txt" | cut -c1-600)"
    echo "arm64-install=1" >> "$RUNNER_TEMP/android-status"
  fi
fi
# the shipped configuration last: heap probes, then match, period and shootout
STEPS="jint-exec builtin" bash godot/tools/android-emulator-smoke.sh "$X86_APK" x86_64 "$OUT"; echo "x86_64=$?" >> "$RUNNER_TEMP/android-status"
exit 0
