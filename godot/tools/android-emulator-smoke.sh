#!/usr/bin/env bash
# Runs the exported Android preview in an emulator (CI only) and reports what logcat saw.
#   android-emulator-smoke.sh <apk> <label> <out-dir>
# Two launches: a plain start (main menu only) and --device-match-smoke (played match, period, shootout).
# A crash shows as the process disappearing before the expected line; the log tail goes into the annotations.
set -uo pipefail
APK="$1"; LABEL="$2"; OUT="$3"
PKG=com.clubgames.hockeymanager.godotpreview
ACTIVITY="$PKG/com.godot.game.GodotApp"
mkdir -p "$OUT"
echo "ABIs: $(adb shell getprop ro.product.cpu.abilist | tr -d '\r')"
adb uninstall "$PKG" >/dev/null 2>&1 || true
if ! adb install -r -g "$APK" > "$OUT/$LABEL-install.txt" 2>&1; then
  echo "::error title=Android $LABEL install failed::$(tr '\n' ' ' < "$OUT/$LABEL-install.txt" | cut -c1-600)"
  exit 1
fi
failed=0
run() {
  local name="$1" limit="$2" expected="$3"; shift 3
  local log="$OUT/$LABEL-$name.log"
  adb shell am force-stop "$PKG"; adb logcat -c
  if [ $# -gt 0 ]; then
    adb shell am start -n "$ACTIVITY" --esa command_line_params "$(IFS=,; echo "$*")" > /dev/null
  else
    adb shell am start -n "$ACTIVITY" > /dev/null
  fi
  local t=0 status=timeout
  while [ "$t" -lt "$limit" ]; do
    sleep 5; t=$((t + 5))
    adb logcat -d -v brief > "$log" 2>/dev/null
    if grep -q "$expected" "$log"; then status=passed; break; fi
    if [ "$t" -gt 10 ] && ! adb shell pidof "$PKG" > /dev/null 2>&1; then
      sleep 2; adb logcat -d -v brief > "$log" 2>/dev/null
      grep -q "$expected" "$log" && status=passed || status=died
      break
    fi
  done
  echo "== $LABEL $name: $status after ${t}s"
  # the app's own lines and anything fatal around it
  grep -E "godot|mono|DOTNET|Godot|FATAL|AndroidRuntime|DEBUG  |libc  |crash|SIGSEGV|SIGABRT|backtrace|Exception|ActivityManager: (Process|Force)" "$log" | tail -n 120
  if [ "$status" != passed ]; then
    failed=1
    local detail
    detail=$(grep -E "Device smoke|Match start|Shootout start|Exception|FATAL|SIGSEGV|SIGABRT|Abort|signal [0-9]+|#0[0-9] pc|ERROR|died|ANR" "$log" | tail -n 40 | cut -c1-220 | tr '\n' '|' | cut -c1-3900)
    echo "::error title=Android $LABEL $name: $status after ${t}s::$detail"
  else
    echo "::notice title=Android $LABEL $name passed::$(grep -E "Device smoke" "$log" | tail -n 30 | cut -c1-200 | tr '\n' '|' | cut -c1-3900)"
  fi
}
run start 120 "Main menu ready"
run match 900 "Device match smoke passed" -- --device-match-smoke
exit "$failed"
