#!/usr/bin/env bash
# Called only from the disposable Linux build job.
set -euo pipefail
[[ ${RUNNER_ENVIRONMENT:-} == github-hosted && ${RUNNER_OS:-} == Linux && ${GITHUB_ACTIONS:-} == true ]] || exit 64

disk() {
    df -h .
    printf 'Disk · %s · %s free\n\n' "$1" "$(df -h --output=avail . | tail -1)" >> "$GITHUB_STEP_SUMMARY"
}
case "$1" in
    prepare)
        disk checkout
        # All project LFS pointers, including assets outside Assets/. Leave art sources as pointers.
        git lfs pull --include='apps/game-unity/**' --exclude=''
        pointers=$(git lfs ls-files -I 'apps/game-unity/**')
        if grep -q '^[a-f0-9]* - ' <<< "$pointers"; then
            echo "::error::Unresolved Unity LFS pointer"
            exit 1
        fi
        disk LFS
        # Initial floor: image layers + extraction (~26 GiB), restored caches (16 GiB),
        # intermediates, cache packing and outputs (22 GiB). Prefer a clean failure to ENOSPC.
        for dir in /usr/local/lib/android /opt/ghc /usr/local/.ghcup; do
            (( $(df -B1 --output=avail . | tail -1) >= 64 * 1024**3 )) && break
            [[ -d "$dir" ]] || continue
            sudo rm -rf -- "$dir"
            disk "$dir"
        done
        (( $(df -B1 --output=avail . | tail -1) >= 64 * 1024**3 ))
        ;;
    pull)
        docker pull "$IMAGE"
        echo "IMAGE_ID=$(docker image inspect "$IMAGE" --format '{{.Id}}')" >> "$GITHUB_ENV"
        echo "CHOWN=$(id -u):$(id -g)" >> "$GITHUB_ENV"
        docker image inspect "$IMAGE" --format 'Image · {{.Size}} bytes' >> "$GITHUB_STEP_SUMMARY"
        disk Docker
        ;;
    probe)
        # CLI v0.1.83 mounts host HOME at /root. Validate the specific subdirectory without
        # giving this probe the runner's home, credentials or a Unity seat.
        mkdir -p "$HOME/.cache/unity3d/bee"
        docker run --rm --network none --entrypoint /bin/sh \
          -v "$HOME/.cache/unity3d/bee:/root/.cache/unity3d/bee" "$IMAGE" \
          -ec 'test "$HOME" = /root; test -w "$HOME/.cache/unity3d/bee"; stat -c "%n uid=%u gid=%g mode=%a" "$HOME/.cache/unity3d/bee"'
        disk restore
        (( $(df -B1 --output=avail . | tail -1) >= 22 * 1024**3 ))
        ;;
    ownership)
        bee="$HOME/.cache/unity3d/bee"
        [[ -d "$bee" && ! -L "$bee" && ! -L apps/game-unity/Library ]]
        stat -c '%n uid=%u gid=%g mode=%a' "$bee" apps/game-unity/Library
        # GameCI chowns the project, but not the separate Bee CAS created as container root.
        sudo chown -Rh -- "$CHOWN" "$bee"
        test -r "$bee" && test -w "$bee" && test -w apps/game-unity/Library
        echo "Bee files after build: $(find "$bee" -type f | wc -l)" >> "$GITHUB_STEP_SUMMARY"
        disk build
        ;;
    final) disk final ;;
    *) exit 64 ;;
esac
