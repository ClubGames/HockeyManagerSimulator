#!/usr/bin/env bash
# CI wrapper (android-emulator-runner runs one shell line). Only the x86_64 build runs: the real arm64 APK under
# the emulator's ARM translation aborts inside the translator itself (an undefined instruction, both with Vulkan
# and OpenGL), which says nothing about the game.
OUT="$RUNNER_TEMP/android-logs"; mkdir -p "$OUT"
STEPS="jint-exec builtin" bash godot/tools/android-emulator-smoke.sh "$X86_APK" x86_64 "$OUT"; echo "x86_64=$?" >> "$RUNNER_TEMP/android-status"
for apk in "$ALT_APKS"/jint-*.apk; do
  [ -f "$apk" ] || continue
  label=$(basename "$apk" .apk)
  STEPS="jint-exec load" NO_MATCH=1 bash godot/tools/android-emulator-smoke.sh "$apk" "$label" "$OUT"; echo "$label=$?" >> "$RUNNER_TEMP/android-status"
done
exit 0
