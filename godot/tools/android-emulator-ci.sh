#!/usr/bin/env bash
# CI wrapper (android-emulator-runner runs one shell line): the x86_64 build natively, then the real arm64 APK
# through the emulator's ARM translation (informational: a failure there may be the translator's).
OUT="$RUNNER_TEMP/android-logs"; mkdir -p "$OUT"
bash godot/tools/android-emulator-smoke.sh emulator/HockeyManagerGodotEmulator-x86_64.apk x86_64 "$OUT"; echo "x86_64=$?" >> "$RUNNER_TEMP/android-status"
if adb shell getprop ro.product.cpu.abilist | grep -q arm64; then
  # Vulkan does not survive the translator (VkThread aborts at start), so this run uses OpenGL
  ENGINE_ARGS=--rendering-driver,opengl3 bash godot/tools/android-emulator-smoke.sh preview/HockeyManagerGodotPreview-Android-arm64.apk arm64-translated "$OUT"; echo "arm64=$?" >> "$RUNNER_TEMP/android-status"
else
  echo "::warning title=Android arm64::this emulator image has no ARM translation; only the x86_64 build ran"
fi
exit 0
