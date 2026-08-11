#!/usr/bin/env python3
"""Small stdio driver for the DecompilerServer MCP executable.

The desktop Codex session does not surface DecompilerServer's MCP tools
directly, so this script speaks the MCP JSON-RPC protocol to the configured
server binary. It keeps one server process alive for a batch of requests.

Usage:
    python tools/decompiler_mcp_client.py requests.json output.json

requests.json: [{"id": 1, "method": "tools/call", "name": "...", "arguments": {...}}, ...]
output.json:   {"responses": [ ... ]}

Override the server path with DECOMPILER_SERVER env var if needed.
"""

from __future__ import annotations

import json
import os
import subprocess
import sys


def main() -> int:
    if len(sys.argv) != 3:
        print(__doc__)
        return 2

    requests_path = sys.argv[1]
    output_path = sys.argv[2]
    server_path = os.environ.get(
        "DECOMPILER_SERVER",
        r"C:\Users\KiM\.codex\mcp-servers\decompiler\DecompilerServer.exe",
    )

    with open(requests_path, "r", encoding="utf-8-sig") as fh:
        requests = json.load(fh)

    proc = subprocess.Popen(
        [server_path],
        stdin=subprocess.PIPE,
        stdout=subprocess.PIPE,
        stderr=subprocess.DEVNULL,
        text=True,
        bufsize=1,
        encoding="utf-8",
    )
    assert proc.stdin is not None and proc.stdout is not None

    def send(obj: dict) -> None:
        proc.stdin.write(json.dumps(obj, ensure_ascii=False) + "\n")
        proc.stdin.flush()

    def read_response(request_id: int) -> dict:
        while True:
            line = proc.stdout.readline()
            if not line:
                raise RuntimeError("DecompilerServer closed stdout unexpectedly")
            try:
                msg = json.loads(line)
            except json.JSONDecodeError:
                continue
            if msg.get("id") == request_id:
                return msg

    try:
        send(
            {
                "jsonrpc": "2.0",
                "id": 0,
                "method": "initialize",
                "params": {
                    "protocolVersion": "2024-11-05",
                    "capabilities": {},
                    "clientInfo": {"name": "codex-shell", "version": "1.0"},
                },
            }
        )
        init_response = read_response(0)
        send({"jsonrpc": "2.0", "method": "notifications/initialized"})

        responses = [init_response]
        for request in requests:
            if request.get("method") == "tools/call":
                payload = {
                    "jsonrpc": "2.0",
                    "id": request["id"],
                    "method": "tools/call",
                    "params": {
                        "name": request["name"],
                        "arguments": request.get("arguments", {}),
                    },
                }
            else:
                payload = {
                    "jsonrpc": "2.0",
                    "id": request["id"],
                    "method": request["method"],
                    "params": request.get("params", {}),
                }
            send(payload)
            responses.append(read_response(request["id"]))

        with open(output_path, "w", encoding="utf-8") as fh:
            json.dump({"responses": responses}, fh, ensure_ascii=False, indent=2)
        return 0
    finally:
        try:
            proc.stdin.close()
        except Exception:
            pass
        proc.terminate()
        try:
            proc.wait(timeout=5)
        except Exception:
            proc.kill()


if __name__ == "__main__":
    sys.exit(main())
