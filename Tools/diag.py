#!/usr/bin/env python3
"""Drive the Unity MCP bridge for diagnostic runs.

Reads newline-delimited commands from --commands, sends each to the bridge,
collects responses until the bridge closes the pipe.  Designed to keep
the C# payload safely JSON-encoded so the bridge cannot trip on string
escapes (Chinese characters in particular broke PowerShell's here-string
encoding earlier).
"""

import argparse
import json
import os
import subprocess
import sys
import time


BRIDGE = r"C:\Users\User\unity\Dark Brine_Rot\Tools\unity-mcp-bridge.cmd"


def build_run_command(cs_path: str, request_id: str, title: str = "diag") -> str:
    with open(cs_path, "r", encoding="utf-8") as f:
        code = f.read()
    payload = {"type": "Unity_RunCommand",
               "params": {"Title": title, "Code": code},
               "requestId": request_id}
    return json.dumps(payload, ensure_ascii=False)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--cs", required=True, help="path to C# file to execute")
    ap.add_argument("--id", default="1")
    ap.add_argument("--title", default="diag")
    ap.add_argument("--pre-log", type=int, default=0,
                    help="request N console log lines first")
    ap.add_argument("--post-log", type=int, default=0,
                    help="request N console log lines after")
    ap.add_argument("--post-wait", type=float, default=6.0,
                    help="seconds to wait between run and EOF")
    ap.add_argument("--also-send", nargs="*", default=[],
                    help="extra raw JSON lines to send")
    args = ap.parse_args()

    psi = subprocess.Popen(
        [BRIDGE],
        stdin=subprocess.PIPE,
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
        encoding="utf-8",
        errors="replace",
        text=True,
    )

    lines = []
    lines.append(json.dumps({"type": "set_client_info",
                            "params": {"name": "Mavis", "version": "1.0",
                                       "title": "Mavis"},
                            "requestId": "1"}, ensure_ascii=False))
    if args.pre_log > 0:
        lines.append(json.dumps({"type": "Unity_GetConsoleLogs",
                                 "params": {"maxEntries": args.pre_log,
                                            "logTypes": "[\"all\"]"},
                                 "requestId": "log-pre"}, ensure_ascii=False))
    lines.append(build_run_command(args.cs, args.id, args.title))
    for extra in args.also_send:
        lines.append(extra)
    if args.post_log > 0:
        lines.append(json.dumps({"type": "Unity_GetConsoleLogs",
                                 "params": {"maxEntries": args.post_log,
                                            "logTypes": "[\"all\"]"},
                                 "requestId": "log-post"}, ensure_ascii=False))

    payload = "\n".join(lines) + "\n"
    stdout, stderr = psi.communicate(input=payload, timeout=60)

    print("=== STDERR ===")
    print(stderr.strip() or "(empty)")
    print()
    print("=== STDOUT (parsed) ===")
    for raw in stdout.splitlines():
        if not raw.strip():
            continue
        try:
            obj = json.loads(raw)
        except json.JSONDecodeError:
            print(f"[raw] {raw[:500]}")
            continue

        t = obj.get("type")
        status = obj.get("status")
        if t == "handshake":
            tools = obj.get("tools") or []
            print(f"[handshake] protocol={obj.get('protocol')} "
                  f"v={obj.get('version')} tools={len(tools)} "
                  f"hash={(obj.get('toolsHash') or '')[:16]}")
        elif t == "command_in_progress":
            print(f"[in_progress] {obj.get('message')}")
        elif status == "success":
            res = obj.get("result") or {}
            data = res.get("data") or {}
            if "logs" in data:
                logs = data["logs"]
                print(f"[console] count={data.get('totalCount')} "
                      f"err={data.get('errorCount')} warn={data.get('warningCount')}")
                for log in logs:
                    msg = (log.get("message") or "").replace("\n", " ")[:240]
                    print(f"  [{log.get('type'):7}] {msg}")
            elif res.get("message"):
                print(f"[success] {res.get('message')}")
            else:
                print(f"[success reqId={obj.get('requestId')}] {raw[:500]}")
        elif status == "error":
            err = obj.get("error") or ""
            print(f"[error reqId={obj.get('requestId')}] {err}")
            if obj.get("receivedText"):
                print(f"  received: {obj.get('receivedText')[:240]}")
        else:
            print(f"[other] {raw[:240]}")


if __name__ == "__main__":
    main()