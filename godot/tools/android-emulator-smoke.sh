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
# ENGINE_ARGS: comma-separated engine options put before the user's (e.g. --rendering-driver,opengl3)
run() {
  local name="$1" limit="$2" expected="$3"; shift 3
  local log="$OUT/$LABEL-$name.log" params="${ENGINE_ARGS:-}"
  for a in "$@"; do params="${params:+$params,}$a"; done
  adb shell am force-stop "$PKG"; adb logcat -c
  if [ -n "$params" ]; then
    adb shell am start -n "$ACTIVITY" --esa command_line_params "$params" > /dev/null
  else
    adb shell am start -n "$ACTIVITY" > /dev/null
  fi
  local t=0 status=timeout pids="" pid
  while [ "$t" -lt "$limit" ]; do
    sleep 5; t=$((t + 5))
    pid=$(adb shell pidof "$PKG" 2>/dev/null | tr -d '\r ')
    if [ -n "$pid" ] && ! echo " $pids " | grep -q " $pid "; then pids="$pids $pid"; fi
    adb logcat -d -v brief > "$log" 2>/dev/null
    if grep -q "$expected" "$log"; then status=passed; break; fi
    if [ "$t" -gt 10 ] && [ -z "$pid" ]; then
      sleep 2; adb logcat -d -v brief > "$log" 2>/dev/null
      grep -q "$expected" "$log" && status=passed || status=died
      break
    fi
  done
  adb logcat -d -v brief > "$log" 2>/dev/null
  local alt; alt=$(echo $pids | tr ' ' '|'); [ -n "$alt" ] || alt=none
  # the game's own lines (by pid) and the crash dump, without Godot's leak report at exit
  grep -E "\( *($alt)\)|F/DEBUG|F/libc" "$log" | grep -v -E "Unreferenced static string|Pages in use exist|were leaked at exit|ObjectDB instances leaked|resources still in use|string_name.cpp|paged_allocator.h|HostConnection|dequeueBuffer|QueuePresentKHR|command_queue_execute" > "$log.app"
  echo "== $LABEL $name: $status after ${t}s (pids:$pids)"
  tail -n 150 "$log.app"
  local detail; detail=$(grep -v -E "^F/DEBUG.*(    r|rax|rdi|rbp|r8 |r12)" "$log.app" | tail -n 45 | cut -c1-200 | tr '\n' '|' | cut -c1-3900)
  if [ "$status" != passed ]; then
    failed=1
    echo "::error title=Android $LABEL $name: $status after ${t}s::$detail"
  else
    echo "::notice title=Android $LABEL $name passed after ${t}s::$(grep -E "Device smoke|Match start|Shootout start|probe" "$log.app" | tail -n 30 | cut -c1-200 | tr '\n' '|' | cut -c1-3900)"
  fi
}
run start 120 "Main menu ready"
run probe 600 "Jint probe passed" -- --jint-probe --gc-probe
run probe-quiet 600 "Jint probe passed" -- --jint-probe --gc-probe --no-sound-render
# Diagnosis: the same probe with Mono's GC switched to non-concurrent mark (wrap.<pkg> sets the environment of a
# debuggable app's process; needs root, which the google_apis emulator image grants).
if adb root >/dev/null 2>&1 && sleep 3 && adb wait-for-device && adb shell setprop "wrap.$PKG" "'MONO_GC_PARAMS=major=marksweep logwrapper'"; then
  run probe-serial-gc 600 "Jint probe passed" -- --jint-probe --gc-probe
  adb shell setprop "wrap.$PKG" "''"
fi
run match 900 "Device match smoke passed" -- --device-match-smoke
exit "$failed"
