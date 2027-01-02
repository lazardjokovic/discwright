#!/bin/bash
# Starts the published Linux app and waits for its window, then closes it.
#   the-linux-window-opens.sh <the file>
# Fails when it dies or shows no window in thirty seconds.
set -u
"$1" &
app=$!

for _ in $(seq 60); do
    kill -0 "$app" 2>/dev/null || { echo "It ended before it showed a window."; exit 1; }
    if xdotool search --onlyvisible --name '^DiscWright$' >/dev/null 2>&1; then
        echo "It opened."
        kill "$app"
        exit 0
    fi
    sleep 0.5
done

kill "$app"
echo "No window in thirty seconds."
exit 1
