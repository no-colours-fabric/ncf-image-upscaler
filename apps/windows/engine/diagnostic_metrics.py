"""Bounded, sampled aggregates only: never image pixels, names or paths."""

import threading

import numpy as np
import psutil

from gpu_devices import video_memory
from job_guard import system_memory


def pixels(array):
    h, w = array.shape[:2]
    sy, sx = max(1, h // 128), max(1, w // 128)
    sample = array[::sy, ::sx]
    finite = np.isfinite(sample)
    safe = sample[finite]
    return dict(
        shape=list(array.shape),
        sampled=True,
        sample_stride=[sy, sx],
        minimum=float(safe.min()) if safe.size else None,
        maximum=float(safe.max()) if safe.size else None,
        mean=float(safe.mean(dtype=np.float64)) if safe.size else None,
        finite_fraction=float(finite.mean()),
        black_fraction=float(np.all(sample <= 0, axis=2).mean()),
    )


class Metrics:
    def __init__(self, emit, device_id, gpu):
        self.emit, self.device_id, self.gpu = emit, device_id, gpu
        self.stop = threading.Event()
        self.thread = None
        self.black_tiles = 0

    def snapshot(self):
        try:
            info = psutil.Process().memory_info()._asdict()
            values = {
                name: int(info[name])
                for name in ["wset", "peak_wset", "private", "pagefile", "peak_pagefile"]
                if name in info
            }
            self.emit(
                "diagnostic",
                kind="memory",
                process_memory=values,
                system_memory=system_memory(),
                gpu_memory=video_memory(self.device_id) if self.gpu else dict(requested=False),
            )
        except Exception:
            pass

    def begin(self):
        self.snapshot()

        def loop():
            while not self.stop.wait(1):
                self.snapshot()

        self.thread = threading.Thread(target=loop, daemon=True)
        self.thread.start()

    def finish(self):
        self.stop.set()
        if self.thread:
            self.thread.join(timeout=2)
        self.snapshot()

    def tile(self, kind, region, value, input_value=None):
        try:
            self._tile(kind, region, value, input_value)
        except Exception:
            self.emit("diagnostic", kind="metrics_unavailable", region=region)

    def _tile(self, kind, region, value, input_value=None):
        stats = pixels(value)
        self.emit("diagnostic", kind=kind, region=region, stats=stats)
        if (
            kind == "tile_written"
            and stats["black_fraction"] >= 0.999
            and input_value is not None
            and pixels(input_value)["mean"] > 1
        ):
            self.black_tiles += 1
            self.emit(
                "diagnostic",
                kind="dark_output_warning",
                region=region,
                message=(
                    "Sampled output is nearly black despite non-dark input; "
                    "retained for diagnosis, not automatically classified as an invalid image"
                ),
            )
