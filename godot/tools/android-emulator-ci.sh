#!/usr/bin/env bash
# CI wrapper (android-emulator-runner runs one shell line). Only the x86_64 build runs: the real arm64 APK under
# the emulator's ARM translation aborts inside the translator itself (an undefined instruction, both with Vulkan
# and OpenGL), which says nothing about the game.
OUT="$RUNNER_TEMP/android-logs"; mkdir -p "$OUT"
bash godot/tools/android-emulator-smoke.sh "$X86_APK" x86_64 "$OUT"; echo "x86_64=$?" >> "$RUNNER_TEMP/android-status"
exit 0
