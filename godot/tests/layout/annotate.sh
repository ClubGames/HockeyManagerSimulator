#!/usr/bin/env bash
set -euo pipefail
name="$1"
part="$2"
if [[ "$name" == *_scaled ]]; then
  convert "$RUNNER_TEMP/layout-captures/$name.png" -resize 50% -quality 25 "$RUNNER_TEMP/$name.jpg"
else
  convert "$RUNNER_TEMP/layout-captures/$name.png" -quality 25 "$RUNNER_TEMP/$name.jpg"
fi
encoded=$(base64 -w0 "$RUNNER_TEMP/$name.jpg")
count=$(( (${#encoded} + 3799) / 3800 ))
if [ "$count" -gt 30 ]; then echo "Screenshot too large for review: $count chunks"; exit 1; fi
for ((i=part*10;i<count && i<(part+1)*10;i++)); do echo "::notice title=layout-$name-$i::${encoded:i*3800:3800}"; done
