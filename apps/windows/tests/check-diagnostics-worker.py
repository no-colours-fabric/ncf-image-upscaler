"""Bounded diagnostics checks using the bundled runtime and existing model cache."""

import argparse
import hashlib
import json
import os
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image

from diagnostic_metrics import Metrics
from gpu_devices import inventory, video_memory
from onnx_engine import OnnxEngine

p = argparse.ArgumentParser()
p.add_argument("--bundle", type=Path, required=True)
p.add_argument("--model-root", type=Path, required=True)
p.add_argument("--output", type=Path, required=True)
a = p.parse_args()
a.output.mkdir(parents=True, exist_ok=False)
rows = []


def check(ok, name):
    assert ok, name
    rows.append(dict(check=name, passed=True))


hardware = inventory()
(a.output / "hardware.json").write_text(json.dumps(hardware, indent=2))
check(bool(hardware["adapters"]), "real DXGI inventory")
check(
    all("luid" not in str(row).lower() for row in hardware["adapters"]), "no adapter LUID exported"
)
(a.output / "gpu-memory.json").write_text(json.dumps(video_memory(0), indent=2))


class Simulated:
    calls = 0

    def run(self, _, data):
        self.calls += 1
        value = data["input"]
        return [np.zeros((1, 3, value.shape[2] * 4, value.shape[3] * 4), np.float32)]


events = []
m = Metrics(lambda event, **data: events.append(dict(event=event, **data)), 0, False)
arr = np.full((25, 257, 3), 123, np.uint8)
result = OnnxEngine(Simulated(), "fast", 4, 2, lambda *args, **kw: None, m).upscale(arr)
check(m.black_tiles == 2, "controlled black output warnings at both non-dark tiles")
check(
    any(e.get("region", {}).get("x") == 256 and e["kind"] == "tile_written" for e in events),
    "second tile has exact input x=256",
)
check(
    any(e["kind"] == "native_output_bottom_right" for e in events),
    "native assembled quadrants logged before save",
)
check(result.shape == (100, 1028, 3) and not result.any(), "warnings do not alter or reject pixels")
m.black_tiles = 0
OnnxEngine(Simulated(), "fast", 4, 1, lambda *args, **kw: None, m).upscale(
    np.zeros((9, 7, 3), np.uint8)
)
check(m.black_tiles == 0, "legitimate black input does not get suspicious-dark warning")

image = Image.new("RGBA", (33, 25))
y, x = np.indices((25, 33))
arr = np.stack(
    [(x * 17) % 256, (y * 19) % 256, ((x + y) * 29) % 256, (x * 11 + y * 17) % 256], axis=2
).astype("uint8")
image = Image.fromarray(arr, "RGBA")
source = a.output / "Unicode исходник с пробелами.png"
image.save(source)
source_sha = hashlib.sha256(source.read_bytes()).hexdigest()


def run(name, backend, device, preset, scale, more=(), cancel=False):
    output = a.output / (name + ".png")
    cmd = [
        sys.executable,
        str(a.bundle / "engine/launcher.py"),
        "--input",
        str(source),
        "--output",
        str(output),
        "--model",
        preset,
        "--scale",
        str(scale),
        "--backend",
        backend,
        "--device-id",
        str(device),
        "--diagnostics",
        "--model-root",
        str(a.model_root),
        *more,
    ]
    proc = subprocess.Popen(
        cmd,
        stdin=subprocess.PIPE,
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
        text=True,
        encoding="utf-8",
        env={**os.environ, "PYTHONDONTWRITEBYTECODE": "1"},
    )
    log, err = proc.communicate("cancel\n" if cancel else "", timeout=180)
    records = [json.loads(line) for line in log.splitlines() if line.startswith("{")]
    (a.output / (name + ".jsonl")).write_text(log, encoding="utf-8")
    # Developer-only raw stderr stays outside exported user ZIP.
    (a.output / (name + ".stderr.txt")).write_text(err, encoding="utf-8")
    end = next((e for e in records if e["event"] == "completed"), None)
    if cancel:
        check(
            proc.returncode != 0
            and not output.exists()
            and any(e["event"] == "cancelled" for e in records),
            name + " cancelled without final PNG",
        )
    elif name == "invalid-device":
        check(
            proc.returncode != 0
            and not output.exists()
            and any(e["event"] == "error" for e in records),
            name + " fails without CPU retry",
        )
    else:
        check(proc.returncode == 0 and end is not None, name + " completed")
        with Image.open(output) as out:
            out.load()
            check(
                out.size == (33 * scale, 25 * scale) and out.mode == "RGBA",
                name + " decoded dimensions/mode",
            )
            expected = (
                image.getchannel("A")
                if scale == 1
                else image.getchannel("A").resize(out.size, Image.Resampling.LANCZOS)
            )
            check(out.getchannel("A").tobytes() == expected.tobytes(), name + " alpha exact")
        if backend != "cpu":
            check(
                end["node_events"].get("DmlExecutionProvider", 0) > 0,
                name + " measured actual DML nodes",
            )
        else:
            check(
                end["node_events"].get("CPUExecutionProvider", 0) > 0, name + " measured CPU nodes"
            )
        check(
            any(e.get("kind") == "tile_written" for e in records),
            name + " tile statistics delivered",
        )
        check(
            any(e.get("kind") == "memory" and "private" in e["process_memory"] for e in records),
            name + " Windows private and working-set counters delivered",
        )
    check(
        any(e.get("kind") == "guard_exit" for e in records),
        name + " child exit and queried Job commit counters retained",
    )
    check(hashlib.sha256(source.read_bytes()).hexdigest() == source_sha, name + " source unchanged")
    return end


summary = []
summary.append(run("gpu0-fast", "auto", 0, "fast", 2, ("--no-cpu-retry",)))
if any(row["device_id"] == 1 and not row["software"] for row in hardware["adapters"]):
    summary.append(run("gpu1-fast", "auto", 1, "fast", 4, ("--no-cpu-retry",)))
summary.append(run("cpu-photo2", "cpu", 0, "photo", 2))
run("invalid-device", "auto", 99, "fast", 1, ("--no-cpu-retry",))
run("cancelled", "auto", 0, "fast", 1, cancel=True)
(a.output / "report.json").write_text(
    json.dumps(
        dict(
            origin=(
                "bundled runtime, real small worker/guard/DXGI runs plus "
                "explicitly controlled dark-array checks; not native desktop input"
            ),
            checks=rows,
            completed=summary,
        ),
        indent=2,
    ),
    encoding="utf-8",
)
print(json.dumps(dict(passed=len(rows), completed=[e["backend"] for e in summary]), indent=2))
