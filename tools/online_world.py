"""One-time operator setup for a dedicated world. Clients only need huyenlo-server.json."""
import argparse
import hashlib
import ipaddress
import json
import os
from pathlib import Path
import re
import secrets
import ssl
import subprocess
import sys
import tarfile
import tempfile
import zipfile

from build_unity import verify_mac_player

ROOT = Path(__file__).resolve().parents[1]
DOCKER = ROOT / "infra/docker"


def port(value):
    if not 1024 <= int(value) <= 65535:
        raise argparse.ArgumentTypeError("Use a non-privileged port in 1024..65535")
    return int(value)


def package_linux(build, config, output):
    client = build / "Client"
    files = [client / name for name in ("HuyenLo.x86_64", "UnityPlayer.so", "libdecor-0.so.0", "libdecor-cairo.so")]
    if not os.access(files[0], os.X_OK):
        raise ValueError("Build the Linux release Client first")
    data = client / "HuyenLo_Data"
    package_player(client, data, files + [data] + sorted(data.rglob("*")), config, output)


def package_windows(build, config, output):
    client = build / "ClientWindows"
    data = client / "HuyenLo_Data"
    runtime = client / "MonoBleedingEdge"
    files = [client / name for name in ("HuyenLo.exe", "UnityPlayer.dll", "UnityCrashHandler64.exe")]
    if not (runtime / "EmbedRuntime/mono-2.0-bdwgc.dll").is_file():
        raise ValueError("Missing Windows Mono runtime")
    for folder in (data, runtime):
        files.extend([folder, *sorted(folder.rglob("*"))])
    package_player(client, data, files, config, output, windows=True)


def package_macos(build, config, output):
    # Keep the signed bundle intact. Never copy unrelated files from the build directory.
    client = build / "ClientMac"
    bundle = client / "HuyenLo.app"
    verify_mac_player(bundle)
    contents = bundle / "Contents"
    if not (contents / "Frameworks/UnityPlayer.dylib").is_file():
        raise ValueError("Missing macOS player framework")
    package_player(client, contents / "Resources/Data", [bundle] + sorted(bundle.rglob("*")), config, output)


def package_player(client, data, files, config, output, windows=False):
    """Distribute a release player and this world's public config only."""
    assembly = data / "Managed/HuyenLo.Gameplay.Network.dll"
    if not assembly.is_file():
        raise ValueError("Build the release Client first")
    if "HL_CONTROLS".encode("utf-16le") in assembly.read_bytes():
        raise ValueError("A QA player cannot be distributed")
    if (config is not None and config.is_symlink()) or any(p.is_symlink() or "DoNotShip" in p.name or
            p.suffix in {".key", ".pem", ".pfx", ".env"} or
            p.name in {"gm.json", "observer.json", "secrets.json", "huyenlo-server.json"} for p in files):
        raise ValueError("Unexpected private file or link in Client. Use a clean release build.")
    for path in files:
        if not path.is_dir() and not path.is_file():
            raise ValueError(f"Missing runtime file {path.name}")
    if config is None and output is None:  # CI layout check before deployment.
        return
    extension = ".zip" if windows else ".tar.gz"
    if not output.name.endswith(extension) or output.resolve().is_relative_to(client.resolve()):
        raise ValueError(f"Choose a new {extension} path outside the Client build")
    output.parent.mkdir(parents=True, exist_ok=True)

    def linux_mode(info):
        # Windows hosts do not supply POSIX execute bits for the Linux player.
        if info.name == "HuyenLo/HuyenLo.x86_64":
            info.mode = 0o755
        return info

    with tempfile.NamedTemporaryFile(dir=output.parent) as temp:
        if windows:
            with zipfile.ZipFile(temp, "w", zipfile.ZIP_DEFLATED, compresslevel=3) as archive:
                for path in files:
                    if not path.is_dir():
                        archive.write(path, "HuyenLo/" + path.relative_to(client).as_posix())
                archive.write(config, "HuyenLo/huyenlo-server.json")
        else:
            with tarfile.open(fileobj=temp, mode="w:gz", compresslevel=2) as archive:
                for path in files:
                    if path.is_dir():
                        continue
                    archive.add(path, "HuyenLo/" + path.relative_to(client).as_posix(), recursive=False, filter=linux_mode)
                archive.add(config, "HuyenLo/huyenlo-server.json", recursive=False)
        temp.flush()
        os.link(temp.name, output)  # Never overwrite a previous release.
    print("Player archive:", output)


def configure(args):
    bind = ipaddress.IPv4Address(args.bind)
    public = args.host or str(bind)
    if not re.fullmatch(r"[a-z0-9][a-z0-9-]{0,30}", args.name):
        raise ValueError("Use a short lowercase world name")
    if args.cert_dir:
        if not args.host or not re.fullmatch(r"[A-Za-z0-9.-]+", public):
            raise ValueError("Supply the public DNS name matching the hosted certificate")
    elif not (bind.is_loopback or bind in ipaddress.ip_network('10.0.0.0/8') or
              bind in ipaddress.ip_network('172.16.0.0/12') or bind in ipaddress.ip_network('192.168.0.0/16')) or public != str(bind):
        raise ValueError("For a LAN certificate use a private IPv4 address. For hosting supply DNS and TLS.")
    if not (args.build / "Server/HuyenLoServer.x86_64").is_file():
        raise ValueError("Missing Dedicated build")
    if args.demo and (args.cert_dir or args.host or args.https == args.ops_port):
        raise ValueError("Demo uses a private LAN certificate and a separate operator port")
    group = "demo" if args.demo else "world"
    directory = args.state.resolve()
    world = (directory / "demo" if args.demo else directory) / args.name
    world.mkdir(parents=True, exist_ok=True, mode=0o700)
    if world.stat().st_mode & 0o077 or world.is_symlink():
        raise ValueError("World directory must be private (0700)")
    credentials = world / "secrets.json"
    if not credentials.exists():
        with credentials.open("x") as f:
            names = ["JWT_SECRET", "INTERNAL_SECRET", "PG_PASSWORD"]
            if args.demo:
                names.extend(["DEMO_GM", "DEMO_OBSERVER"])
            json.dump({k: secrets.token_hex(32) for k in names}, f)
    keys = json.loads(credentials.read_text())
    tls = args.cert_dir.resolve() if args.cert_dir else world / "tls"
    cert, key = tls / "leaf.pem", tls / "leaf.key"
    client = dict(world=args.name, gamePort=args.udp, apiUrl=f"https://{public}:{args.https}")
    if not args.cert_dir:
        tls.mkdir(mode=0o700, exist_ok=True)
        if not cert.exists() and not key.exists():
            subprocess.run(["openssl", "req", "-x509", "-newkey", "rsa:3072", "-nodes", "-days", "365",
                            "-subj", f"/CN={public}", "-addext", f"subjectAltName=IP:{public}",
                            "-keyout", str(key), "-out", str(cert)], check=True, stdout=subprocess.DEVNULL,
                           stderr=subprocess.PIPE)
        check = subprocess.run(["openssl", "x509", "-in", str(cert), "-noout", "-checkip", public],
                               check=True, capture_output=True, text=True)
        if "does match certificate" not in check.stdout:
            raise ValueError("LAN address changed. Review the certificate and issue an updated client config.")
        der = ssl.PEM_cert_to_DER_cert(cert.read_text())
        client["certificateSha256"] = hashlib.sha256(der).hexdigest()
    ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER).load_cert_chain(cert, key)
    subprocess.run(["openssl", "x509", "-in", str(cert), "-noout", "-checkend", "0"], check=True)
    settings = dict(keys, SERVER_ID=args.name, BUILD_DIR=str(args.build.resolve()), BIND_ADDRESS=str(bind),
                    PUBLIC_GAME_HOST=public, API_PORT=str(args.https), PUBLIC_GAME_PORT=str(args.udp),
                    CERT_DIR=str(tls))
    if args.demo:
        settings.update(PG_DB="huyenlo_demo", OPS_PORT=str(args.ops_port))
        for role in ("gm", "observer"):
            file = world / (role + ".json")
            file.write_text(json.dumps(dict(world=args.name, role=role, port=args.ops_port,
                host=public, certificate=cert.read_text(), key=keys["DEMO_" + role.upper()])))
    # Do not pick up any dev/QA database settings or shared keys from the shell.
    env = {k: v for k, v in os.environ.items() if not k.startswith("HUYENLO_")}
    env.update({"HUYENLO_" + k: v for k, v in settings.items()})
    command = ["docker", "compose", "--env-file", os.devnull, "-p", "hl-" + group + "-" + args.name,
               "-f", str(DOCKER / "docker-compose.yml"), "-f", str(DOCKER / "online.compose.yml")]
    if args.demo:
        command.extend(["-f", str(DOCKER / "demo.compose.yml")])
    subprocess.run(command + ["config", "-q"], env=env, check=True)
    if args.start:
        subprocess.run(command + ["up", "-d", "--build", "--wait", "--wait-timeout", "180"], env=env, check=True)
    output = world / "huyenlo-server.json"
    output.write_text(json.dumps(client, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("Copy only this public file next to each game executable:", output)
    if args.package:
        package_linux(args.build, output, args.package)
    if args.package_windows:
        package_windows(args.build, output, args.package_windows)
    if args.package_macos:
        package_macos(args.build, output, args.package_macos)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--name", required=True)
    parser.add_argument("--bind", required=True, help="Private LAN IPv4 on this computer, or hosted listener")
    parser.add_argument("--build", required=True, type=Path, help="Parent of Server/")
    parser.add_argument("--state", type=Path, default=Path.home()/".local/share/huyenlo-worlds")
    parser.add_argument("--udp", type=port, default=7770)
    parser.add_argument("--https", type=port, default=8443)
    parser.add_argument("--host", help="DNS name for hosted service")
    parser.add_argument("--cert-dir", type=Path, help="Dedicated TLS directory containing leaf.pem and leaf.key")
    parser.add_argument("--demo", action="store_true", help="Isolated database and local operator panel")
    parser.add_argument("--ops-port", type=port, default=8444)
    parser.add_argument("--start", action="store_true", help="Build and start after validation")
    parser.add_argument("--package", type=Path, help="Create a Linux release .tar.gz with the public config")
    parser.add_argument("--package-windows", type=Path, help="Create a Windows x64 .zip with the public config")
    parser.add_argument("--package-macos", type=Path, help="Create an Apple silicon demo .tar.gz with the public config")
    os.umask(0o077)
    try:
        configure(parser.parse_args())
    except (OSError, ValueError, subprocess.CalledProcessError) as exc:
        sys.exit(str(exc))
