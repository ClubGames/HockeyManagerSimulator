#!/usr/bin/env bash
# Runs a test command and, if it fails, repeats the tail of its output as a GitHub annotation
# (the job log is not always downloadable; annotations are).
set -o pipefail
log=$(mktemp)
"$@" 2>&1 | tee "$log"
status=${PIPESTATUS[0]}
if [ "$status" -ne 0 ]; then
  msg=$(tail -n 40 "$log" | cut -c1-400 | sed -e 's/%/%25/g' -e 's/\r//g' | awk '{printf "%s%%0A", $0}')
  echo "::error title=$1 failed::$msg"
fi
exit "$status"
