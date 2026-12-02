from __future__ import annotations

import json
import subprocess
import time
from pathlib import Path
from typing import Any


class SimulationGateway:
    """
    Persistent Node.js subprocess gateway talking JSON Lines to `tools/sim-gateway.ts`.
    Includes request correlation IDs, crash auto-recovery, and overhead telemetry.
    """

    def __init__(self, repo_root: Path, timeout_sec: float = 15.0) -> None:
        self.repo_root = repo_root
        self.timeout_sec = timeout_sec
        self._proc: subprocess.Popen[str] | None = None
        self._req_counter = 0
        self.total_requests = 0
        self.total_evals = 0
        self.total_wall_ms = 0.0
        self.total_sim_ms = 0.0
        self._start()

    def _start(self) -> None:
        gateway_path = self.repo_root / "tools" / "sim-gateway.ts"
        self._proc = subprocess.Popen(
            [
                "node",
                "--experimental-strip-types",
                "--no-warnings=ExperimentalWarning",
                str(gateway_path),
            ],
            cwd=str(self.repo_root),
            stdin=subprocess.PIPE,
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
            text=True,
            encoding="utf-8",
            bufsize=1,
        )

    def close(self) -> None:
        if self._proc is not None:
            try:
                if self._proc.stdin:
                    self._proc.stdin.close()
                self._proc.terminate()
                self._proc.wait(timeout=3)
            except Exception:
                pass
            self._proc = None

    def __enter__(self) -> SimulationGateway:
        return self

    def __exit__(self, *args: object) -> None:
        self.close()

    def _send(self, payload: dict[str, Any]) -> dict[str, Any]:
        if self._proc is None or self._proc.poll() is not None:
            self._start()
        assert self._proc is not None and self._proc.stdin is not None and self._proc.stdout is not None

        self._req_counter += 1
        req_id = f"req-{self._req_counter}"
        payload["reqId"] = req_id

        t0 = time.perf_counter()
        try:
            self._proc.stdin.write(json.dumps(payload, separators=(",", ":")) + "\n")
            self._proc.stdin.flush()
            line = self._proc.stdout.readline()
            if not line:
                raise RuntimeError("Gateway EOF — restarting worker")
            resp = json.loads(line)
            if resp.get("reqId") != req_id:
                raise RuntimeError(f"Correlation mismatch: expected {req_id}, got {resp.get('reqId')}")
            self.total_requests += 1
            self.total_wall_ms += (time.perf_counter() - t0) * 1000.0
            return resp
        except Exception:
            self.close()
            self._start()
            raise

    def ping(self) -> dict[str, Any]:
        return self._send({"op": "ping"})

    def evaluate(
        self,
        puzzle: dict[str, Any],
        actions: list[dict[str, Any]],
        *,
        capture_hashes: bool = False,
        capture_snapshots: bool = False,
        capture_telemetry: bool = False,
        include_ledgers: bool = False,
        include_causal_events: bool = False,
    ) -> dict[str, Any]:
        resp = self._send(
            {
                "op": "evaluate",
                "puzzle": puzzle,
                "actions": actions,
                "options": {
                    "captureHashes": capture_hashes,
                    "captureSnapshots": capture_snapshots,
                    "captureTelemetry": capture_telemetry,
                    "includeLedgers": include_ledgers,
                    "includeCausalEvents": include_causal_events,
                },
            }
        )
        self.total_evals += 1
        self.total_sim_ms += float(resp.get("simMs", 0.0))
        return resp

    def evaluate_batch(
        self,
        puzzle: dict[str, Any],
        action_lists: list[list[dict[str, Any]]],
        *,
        capture_hashes: bool = False,
    ) -> list[dict[str, Any]]:
        if not action_lists:
            return []
        resp = self._send(
            {
                "op": "evaluateBatch",
                "puzzle": puzzle,
                "actionLists": action_lists,
                "options": {"captureHashes": capture_hashes},
            }
        )
        results = resp.get("results", [])
        self.total_evals += len(results)
        for r in results:
            self.total_sim_ms += float(r.get("simMs", 0.0))
        return results

    def overhead_summary(self) -> dict[str, float]:
        overhead = max(0.0, self.total_wall_ms - self.total_sim_ms)
        return {
            "total_requests": float(self.total_requests),
            "total_evals": float(self.total_evals),
            "total_wall_ms": round(self.total_wall_ms, 3),
            "total_sim_ms": round(self.total_sim_ms, 3),
            "ipc_overhead_ms": round(overhead, 3),
            "ms_per_eval": round(self.total_wall_ms / max(1, self.total_evals), 4),
        }
