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
  case "$name" in step-*|load-*)
    # probes: one summary line each (annotations are capped at 10 per type and step)
    echo "$name: $status after ${t}s; $(grep -E "GC probe|Step probe|Assertion|FORTIFY|Fatal signal" "$log.app" | tail -n 5 | sed -E 's/^[A-Z]\/[^:]*: //' | cut -c1-110 | tr '\n' ';')" >> "$OUT/$LABEL-summary.txt"
    return ;;
  esac
  if [ "$status" != passed ]; then
    failed=1
    echo "::error title=Android $LABEL $name: $status after ${t}s::$detail"
  else
    # where a played match's frame goes (PerfMeter, once a second): a few samples of the play and of the fast play
    grep -q "к/с" "$log.app" && echo "::notice title=Android $LABEL $name frame::$(grep -E "match play (3|8|15) s|fast play (10|40|90) s" "$log.app" | sed -E 's/^[A-Z]\/[^:]*: //' | cut -c1-600 | tr '\n' '|' | cut -c1-3900)"
    echo "::notice title=Android $LABEL $name passed after ${t}s::$(grep -E "Device smoke|Match start|Shootout start|probe" "$log.app" | tail -n 30 | cut -c1-200 | tr '\n' '|' | cut -c1-3900)"
  fi
}
run start 120 "Main menu ready"
for step in ${STEPS:-jint-new jint-exec jint-v8math modkernel mods-list builtin}; do
  run "step-$step" 90 "Step probe passed" -- --gc-probe --no-sound-render "--probe-step=$step"
done
[ -f "$OUT/$LABEL-summary.txt" ] && echo "::notice title=Android $LABEL probes::$(cut -c1-380 "$OUT/$LABEL-summary.txt" | tr '\n' '|' | cut -c1-4000)"
[ -n "${NO_MATCH:-}" ] || run match 2700 "Device match smoke passed" -- --device-match-smoke
exit "$failed"
