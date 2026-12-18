#!/usr/bin/env bash
# Run on the VM as root, from the unpacked release. Keep world state outside releases.
set -Eeuo pipefail
umask 077
root=/opt/huyenlo
cd "$(dirname "$0")/../.."
release=$PWD
rev=${release##*/}
[[ $release = "$root/releases/$rev" && $rev =~ ^[a-f0-9]{40}-[0-9]+$ ]]
exec 9>"$root/deploy.lock"
flock -n 9 || { echo "Another deployment is running" >&2; exit 1; }
previous=$(readlink -e "$root/current" || true)
state=$root/state
mkdir -p "$state/tls" "$root/backups"
host=${1:?public DNS required}
[[ $host =~ ^[a-z0-9][a-z0-9.-]+$ ]]
if [[ ! -f $state/world.env ]]; then
    [[ ! -e $state/tls/leaf.key && ! -e $state/tls/leaf.pem ]]
    openssl req -x509 -newkey rsa:3072 -nodes -days 365 -subj "/CN=$host" -addext "subjectAltName=DNS:$host" \
        -keyout "$state/tls/leaf.key" -out "$state/tls/leaf.pem" 2>/dev/null
    cat >"$state/world.env" <<ENV
HUYENLO_PG_PASSWORD=$(openssl rand -hex 32)
HUYENLO_JWT_SECRET=$(openssl rand -hex 32)
HUYENLO_INTERNAL_SECRET=$(openssl rand -hex 32)
HUYENLO_SERVER_ID=vankhe
HUYENLO_BIND_ADDRESS=0.0.0.0
HUYENLO_PUBLIC_GAME_HOST=$host
HUYENLO_API_PORT=8443
HUYENLO_PUBLIC_GAME_PORT=7770
HUYENLO_CERT_DIR=$state/tls
ENV
fi
grep -Fxq "HUYENLO_PUBLIC_GAME_HOST=$host" "$state/world.env"
openssl x509 -in "$state/tls/leaf.pem" -checkend 86400 -noout
compose() {
    local base=$1
    shift
    docker compose -p hl-world-vankhe --env-file "$state/world.env" --env-file "$base/images.env" \
        -f "$base/infra/docker/docker-compose.yml" -f "$base/infra/docker/online.compose.yml" \
        -f "$base/infra/release/images.yml" "$@"
}
ready() {
    local tries=0
    until curl -fsS --max-time 4 --cacert "$state/tls/leaf.pem" --resolve "$host:8443:127.0.0.1" \
        "https://$host:8443/health" | python3 -c 'import json,sys; h=json.load(sys.stdin); sys.exit(not(h["worldReady"] and h["database"]=="ok" and h["world"]=="vankhe"))'
    do
        (( ++tries < 20 )) || return 1
        sleep 2
    done
}
if [[ ${2:-} = rollback ]]; then
    test -f images.env
    compose "$release" up -d --no-build --wait --wait-timeout 120
    ready
    ln -sfn "$release" "$root/current"
    exit
fi
test ! -e images.env
if [[ -z $previous && $2 = 0 && $3 = 0 ]]; then
    echo "Compose-only deployment requires an existing release. Run all first." >&2
    exit 1
fi
api=$rev
game=$rev
builds=()
if [[ -z $previous || $2 = 1 ]]; then
    builds+=(backend)
else
    api=$(sed -n 's/^API_REV=//p' "$previous/images.env")
fi
if [[ -z $previous || $3 = 1 ]]; then
    test -x Server/HuyenLoServer.x86_64
    chmod -R a+rX Server
    builds+=(dedicated)
else
    game=$(sed -n 's/^GAME_REV=//p' "$previous/images.env")
fi
printf 'API_REV=%s\nGAME_REV=%s\nHUYENLO_BUILD_DIR=%s/releases/%s\n' "$api" "$game" "$root" "$game" >images.env
compose "$release" config --format json | python3 -c '
import json, sys
ports = json.load(sys.stdin)["services"]["postgres"].get("ports", [])
if [(p.get("host_ip"), str(p.get("published")), p.get("target"), p.get("protocol")) for p in ports] != [
    ("127.0.0.1", "5432", 5432, "tcp")
]:
    sys.exit("Expected PostgreSQL only on 127.0.0.1:5432/tcp")
'
# Refuse a conflicting listener before Compose attempts to recreate PostgreSQL.
binding=$(compose "$release" port postgres 5432 2>/dev/null || true)
if [[ $binding != "127.0.0.1:5432" ]]; then
    listeners=$(ss -H -lnt 'sport = :5432')
    if [[ -n $listeners ]]; then
        echo "TCP 5432 is already in use on the VM." >&2
        exit 1
    fi
fi
if (( ${#builds[@]} )); then compose "$release" build "${builds[@]}"; fi
if [[ -n $previous ]]; then
    backup=$root/backups/$rev.dump
    compose "$previous" exec -T postgres pg_dump -Fc -U huyenlo huyenlo >"$backup.tmp"
    compose "$previous" exec -T postgres pg_restore -l <"$backup.tmp" >/dev/null
    mv "$backup.tmp" "$backup"
fi
if compose "$release" up -d --no-build --wait --wait-timeout 150 &&
    [[ $(compose "$release" port postgres 5432) = "127.0.0.1:5432" ]] && ready; then
    ln -sfn "$release" "$root/current"
else
    echo "Deployment unhealthy. Keeping database and restoring previous services." >&2
    if [[ -n $previous ]]; then
        compose "$previous" up -d --no-build --wait --wait-timeout 150
        ready
    fi
    exit 1
fi
pin=$(openssl x509 -in "$state/tls/leaf.pem" -outform DER | sha256sum | cut -d' ' -f1)
printf '{"world":"vankhe","apiUrl":"https://%s:8443","gamePort":7770,"certificateSha256":"%s"}\n' "$host" "$pin" >"$root/huyenlo-server.json"
echo "World ready $rev"
