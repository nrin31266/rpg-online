"""Report durations from GitHub's job timestamps and Unity's own player report.

Read the log in memory. Only numbers and a fixed set of labels can reach the summary.
"""
from collections import Counter
from datetime import datetime
import json
import os
import re
import subprocess


def elapsed(start, end):
    return round((datetime.fromisoformat(end) - datetime.fromisoformat(start)).total_seconds(), 2)


def phases(text):
    result = {}
    for label, begin, end in (
        ("LFS", "##[group]Fetching LFS objects", "##[group]Checking out the ref"),
        ("pull", "Pulling from unityci/editor", "Status: Downloaded newer image"),
        ("activation", "Requesting activation", "Activation complete."),
        ("return", "Returning personal license seat", "Successfully returned the entitlement license"),
    ):
        stamps = [next((line.split()[0] for line in text.splitlines() if token in line), None)
                  for token in (begin, end)]
        if all(stamps):
            result[label] = elapsed(*stamps)
    for label, pattern in (
        ("packages", r"Done resolving packages in ([\d.]+) seconds"),
        ("initial refresh", r"Asset Pipeline Refresh .*?Total: ([\d.]+) seconds - Initiated by InitialRefresh"),
        ("script compile", r"AssetDatabase: script compilation time: ([\d.]+)s"),
    ):
        match = re.search(pattern, text)
        if match:
            result[label] = round(float(match[1]), 2)
    export = re.search(r"HL_ZONE_EXPORT_MS=(\d+)", text)
    if export:
        result["zone export"] = int(export[1]) / 1000
    imported = re.search(r"ImportOutOfDateAssets: ([\d.]+)ms", text)
    if imported:
        result["import stale assets"] = round(float(imported[1]) / 1000, 2)
    passes = Counter()
    for api, seconds in re.findall(r"Pass .*?\(\w+, (\w+)\) finished in ([\d.]+) seconds\. Local cache hits", text):
        passes[api] += float(seconds)
    if passes:
        result["shader passes"] = round(sum(passes.values()), 2)
        for api in ("glcore", "vulkan", "metal", "d3d11", "d3d12"):
            if api in passes:
                result[api] = round(passes[api], 2)
    for line in text.splitlines():
        if '##utp:' in line and '"PlayerBuildInfo"' in line:
            try:
                report = json.loads(line.partition('##utp:')[2])
            except json.JSONDecodeError:
                continue
            result["BuildPlayer"] = round(report["duration"] / 1000, 2)
            for step in report["steps"]:
                if step["description"] in ("ProducePlayerScriptAssemblies", "Building scenes",
                                           "Writing asset files", "Postprocess built player",
                                           "Creating compressed player package", "IL2CPP"):
                    result[step["description"]] = round(step["duration"] / 1000, 2)
    return result


def api(path):
    return subprocess.check_output(["gh", "api", "--allow-escape-sequences",
                                    f"repos/{os.environ['GITHUB_REPOSITORY']}/actions/{path}"],
                                   timeout=90, stderr=subprocess.DEVNULL).decode(errors="replace")


def main():
    run, attempt = os.environ["GITHUB_RUN_ID"], os.environ["GITHUB_RUN_ATTEMPT"]
    jobs = json.loads(api(f"runs/{run}/attempts/{attempt}/jobs?per_page=100"))["jobs"]
    with open(os.environ["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as summary:
        print("## Unity · thời gian trên GitHub (giây)\n", file=summary)
        for job in jobs:
            if not job["name"].startswith(("unity (", "publish")) or job["conclusion"] == "skipped":
                continue
            print(f"### {job['name']} · {job['conclusion']}\n", file=summary)
            print("| Bước | Giây |\n|---|---:|", file=summary)
            if job.get("created_at"):
                print(f"| Đợi (gồm thứ tự matrix) | {elapsed(job['created_at'], job['started_at'])} |", file=summary)
            for step in job["steps"]:
                if step["conclusion"] != "skipped" and step["completed_at"] and step["started_at"]:
                    print(f"| {step['name']} | {elapsed(step['started_at'], step['completed_at'])} |", file=summary)
            print(f"| Tổng job | {elapsed(job['started_at'], job['completed_at'])} |", file=summary)
            if job["name"] == "publish":
                continue
            try:
                timings = phases(api(f"jobs/{job['id']}/logs"))
            except (subprocess.SubprocessError, ValueError, KeyError):
                timings = {}
            print("\nCác khoảng sau có thể lồng nhau. Không cộng vào tổng job.\n", file=summary)
            print(" · ".join(f"{k} {v}s" for k, v in timings.items()) or "Chưa đọc được log Unity.", file=summary)
            print(file=summary)


if __name__ == "__main__":
    main()
