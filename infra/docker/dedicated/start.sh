#!/bin/bash
set -eu
if [[ ! -x ./HuyenLoServer.x86_64 ]]; then
    echo 'Missing Linux Dedicated executable. Run make unity-server and check mount permissions.' >&2
    exit 1
fi
test -w "$HUYENLO_POTION_DIR"
# Unity release players allow plaintext HTTP only on loopback. Keep the relay private.
socat TCP4-LISTEN:5080,bind=127.0.0.1,reuseaddr,fork TCP4:backend:5080 &
echo $! > /tmp/api-relay
rm -f /tmp/world-ready /tmp/economy-ready
# Forward player logs to Docker. Only mark ready after scene loading and API recovery.
exec ./HuyenLoServer.x86_64 -batchmode -nographics -job-worker-count 2 -logFile - --server --port 7770 > >(
    while IFS= read -r line; do
        printf '%s\n' "$line"
        case "$line" in
            *"WORLD_READY zones=8"*) touch /tmp/world-ready ;;
            *"ECONOMY_READY drops="*) touch /tmp/economy-ready ;;
        esac
    done
) 2>&1
