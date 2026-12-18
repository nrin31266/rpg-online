#!/usr/bin/env bash
# Forced SSH command for the GitHub environment key. Install as root on the VM.
set -euo pipefail
root=/opt/huyenlo
if [[ $SSH_ORIGINAL_COMMAND == "sudo cat /opt/huyenlo/huyenlo-server.json" ]]; then
    exec sudo -n cat "$root/huyenlo-server.json"
fi
if [[ $SSH_ORIGINAL_COMMAND =~ ^deploy\ ([a-f0-9]{40}-[0-9]+)\ ([a-z0-9][a-z0-9.-]+)\ ([01])\ ([01])$ ]]; then
    rev=${BASH_REMATCH[1]}
    host=${BASH_REMATCH[2]}
    api=${BASH_REMATCH[3]}
    game=${BASH_REMATCH[4]}
    dest="$root/releases/$rev"
    sudo -n install -d -m700 "$root/releases"
    sudo -n mkdir "$dest"
    sudo -n tar --no-same-owner -xzf - -C "$dest"
    exec sudo -n bash "$dest/infra/release/deploy.sh" "$host" "$api" "$game"
fi
exit 64
