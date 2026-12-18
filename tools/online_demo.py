"""Local demo operator console. The key and trusted certificate stay on the operator host."""
import argparse
from http.client import HTTPSConnection
import json
from pathlib import Path
import socket
import ssl
import time
import uuid

ACTIONS = {"safe": "Gỡ kẹt về Vân Khê Thôn, giữ nguyên HP, MP và tiến trình"}


class Panel:
    def __init__(self, file):
        if file.stat().st_mode & 0o077:
            raise ValueError("Operator file must be private (0600)")
        self.config = json.loads(file.read_text())
        self.context = ssl.create_default_context(cadata=self.config["certificate"])

    def call(self, path, payload=None):
        c = self.config
        # Connect only via loopback. Validate the certificate against the actual LAN address.
        conn = HTTPSConnection(c["host"], c["port"], context=self.context, timeout=6)
        try:
            with socket.create_connection(("127.0.0.1", c["port"]), timeout=6) as local:
                conn.sock = self.context.wrap_socket(local, server_hostname=c["host"])
                conn.request("POST" if payload else "GET", "/ops/" + path, json.dumps(payload) if payload else None,
                             {"X-Operator": c["key"], "Content-Type": "application/json"})
                response = conn.getresponse()
                if response.status != 200:
                    raise RuntimeError(f"HTTP {response.status} · Kiểm tra quyền, phiên và giao dịch đang chờ")
                result = json.load(response)
                if result.get("world", c["world"]) != c["world"]:
                    raise RuntimeError("Sai thế giới")
                return result
        finally:
            conn.close()


def request(player, action, reason):
    assert action in ACTIONS
    return dict(id=str(uuid.uuid4()), action=action, reason=reason,
                **{k: player[k] for k in ("characterId", "generation", "revision", "map", "epoch")})


def motion_events(trace):
    previous = None
    for sample in trace:
        events = []
        if previous:
            if sample["grounded"] != previous["grounded"]:
                events.append("Tiếp đất" if sample["grounded"] else "Rời mặt đất")
            if sample["airJumps"] > previous["airJumps"]:
                events.append("Nhảy trên không")
            if sample["hunt"] != previous["hunt"]:
                events.append("Đổi điểm săn")
        if events or not previous or sample is trace[-1]:
            yield sample, " · ".join(events)
        previous = sample


def show_reports(reports, detailed=False):
    if not reports:
        print("Không có trong 100 báo cáo gần nhất. Tra log theo mã.")
    for report in reports:
        print("Báo lỗi {id} · #{characterId} · phiên {generation} · {map} · lần vào {epoch}"
              " · tick {serverTick} · ACK {acknowledged}".format(**report))
        trace = report.get("trace")
        if not trace:
            print("Không có mẫu di chuyển.")
            continue
        print(f'{len(trace)} mẫu · Y thấp nhất {min(s["y"] for s in trace):.2f}'
              f' · Y cao nhất {max(s["y"] for s in trace):.2f}')
        print("   Tick     ACK       X       Y      Vy   Chạm đất   Nhảy đôi   Lượt săn")
        events = {sample["tick"]: label for sample, label in motion_events(trace)}
        for sample in trace:
            if detailed or sample["tick"] in events:
                contact = "Có" if sample["grounded"] else "Không"
                print("  {tick:6} {ack:6} {x:7.2f} {y:7.2f} {vy:7.2f}   {contact:6} "
                      "      {airJumps:2}         {hunt:3}   {label}".format(
                          contact=contact, label=events.get(sample["tick"], ""), **sample))


def show(status, selected):
    live = status.get("live") or {}
    print("\n", status["world"], "· tick", live.get("tick", "Mất kết nối Dedicated"))
    for p in live.get("players", []):
        print("#{characterId} {name} · cấp {level} · phái {classId} · {map} · HP {hp} MP {mp} · {gold} Vàng"
              " · phiên {generation} · vùng {epoch} · rev {revision} · bận {busy} · chờ {pending}".format(**p))
        if selected == p["characterId"] and "acknowledged" in p:
            print("  ({x:.2f}, {y:.2f}) · ACK {acknowledged} · yêu cầu {request} · {quest} bước {step}"
                  " · quyền ghi {leaseSeconds:.1f}s · nối lại {reconnecting} · tỷ thí {dueling}".format(**p))
    for report in status.get("reports", [])[:5]:
        print("Báo lỗi {id} · #{characterId} · phiên {generation} · {map} · tick {serverTick} · ACK {acknowledged}"
              .format(**report))
    for row in status["requests"][:8]:
        print(row["created_at"], row["actor"], row["status"], row["id"], row["payload"])
        if selected:
            print(row["before_state"], "→", row["after_state"])
    for row in status["events"]:
        print(row["at"], row["kind"], row["id"], row["result"])
    return next((p for p in live.get("players", []) if p["characterId"] == selected), None)


def run(panel):
    selected = pending = None
    while True:
        try:
            player = show(panel.call(f"world?characterId={selected}" if selected else "world"), selected)
            gm = panel.config["role"] == "gm"
            if pending:
                print("Chưa rõ kết quả", pending["id"], "· retry để gửi lại đúng mã")
            elif gm and player and player["map"] != "mock_vankhe":
                print("Hỗ trợ", " / ".join(ACTIONS))
            choice = input("ID nhân vật hoặc mã báo lỗi · a tất cả · Enter cập nhật · q thoát > ").strip()
            if choice == "q":
                return
            if len(choice) == 32 and all(c in "0123456789abcdef" for c in choice.lower()):
                # A client-supplied marker may match multiple players. Never select a GM target from it.
                selected = None
                hits = panel.call("reports/" + choice)["reports"]
                show_reports(hits)
                if input("d xem từng mẫu · Enter quay lại > ").strip() == "d":
                    show_reports(hits, detailed=True)
                    input("Enter để quay lại bảng theo dõi")
            elif choice.isdecimal() and len(choice) <= 19:
                selected = int(choice)
            elif choice == "a":
                selected = None
            elif choice == "retry" and pending:
                print(panel.call("support", pending))
                pending = None
            elif choice in ACTIONS and player and gm and not pending:
                if player["map"] == "mock_vankhe":
                    print("Nhân vật đã ở Vân Khê Thôn")
                    continue
                if player["busy"]:
                    print("Nhân vật đang bận")
                    continue
                print(player["name"], "#", selected, player["map"], "→", ACTIONS[choice])
                reason = input("Lý do > ").strip()
                if reason and input(f"Nhập lại ID {selected} để xác nhận > ") == str(selected):
                    pending = request(player, choice, reason)
                    print(panel.call("support", pending))
                    pending = None
                    time.sleep(2.5)
        except RuntimeError as error:
            print(error)
            pending = None
            input("Enter cập nhật")
        except OSError as error:
            print("Mất kết nối API", error)
            time.sleep(2)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("credentials", type=Path, help="Private path to observer.json or gm.json")
    run(Panel(parser.parse_args().credentials))
