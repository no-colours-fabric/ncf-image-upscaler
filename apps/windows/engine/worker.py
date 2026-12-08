"""Local Windows worker. Processing never downloads models or dependencies."""

import argparse
import hashlib
import json
import math
import os
import sys
import threading
import time
from pathlib import Path

EMIT_LOCK = threading.RLock()


def emit(event, **data):
    with EMIT_LOCK:
        print(json.dumps({"event": event, **data}, ensure_ascii=True), flush=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "--model-root",
        type=Path,
        default=Path(os.environ["LOCALAPPDATA"]) / "NCF Image Upscaler/models",
    )
    parser.add_argument("--input", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--model", choices=["photo", "illustration", "fast"], required=True)
    parser.add_argument("--scale", type=int, choices=[1, 2, 4], required=True)
    parser.add_argument("--backend", choices=["auto", "cpu"], default="auto")
    parser.add_argument("--device-id", type=int, default=0)
    parser.add_argument("--no-cpu-retry", action="store_true")
    parser.add_argument("--diagnostics", action="store_true")
    args = parser.parse_args()
    if args.device_id < 0:
        raise RuntimeError("GPU adapter index must be non-negative")
    from ncf_image_upscaler.imaging import open_image, validate_paths
    from runtime_policy import configure_runtime

    ort = configure_runtime()

    validate_paths(args.input, args.output, False)
    bundle = Path(__file__).resolve().parents[1]
    key = ("photo4" if args.scale == 4 else "photo2") if args.model == "photo" else args.model
    registry = {
        item["id"]: item for item in json.loads((bundle / "resources/models.json").read_text())
    }
    spec = registry[key]
    native = spec["native_scale"]
    model = args.model_root / (key + "-" + spec["sha256"] + ".onnx")
    if not model.is_file():
        raise RuntimeError(
            "The selected model is not installed. "
            "Open Settings > Manage models and choose Download / Repair Models."
        )
    image, _ = open_image(args.input)
    width, height = image.size
    input_mode = image.mode
    image.close()
    total = 1 if key == "photo2" else math.ceil(width / 256) * math.ceil(height / 256)
    emit(
        "started",
        width=width,
        height=height,
        total=total,
        requested_backend=args.backend,
        device_id=args.device_id if args.backend != "cpu" else None,
        mode=input_mode,
        model=args.model,
        scale=args.scale,
        backend="Preparing local backend",
    )
    if hashlib.sha256(model.read_bytes()).hexdigest() != spec["sha256"]:
        raise RuntimeError(
            "The installed model failed its integrity check. "
            "Open Settings > Manage models and choose Download / Repair Models."
        )

    metrics = None
    if args.diagnostics:
        from diagnostic_metrics import Metrics
        from gpu_devices import inventory

        try:
            emit("diagnostic", kind="hardware", inventory=inventory())
        except Exception as error:
            emit("diagnostic", kind="hardware_unavailable", error_type=type(error).__name__)
        metrics = Metrics(emit, args.device_id, args.backend != "cpu")
        metrics.begin()
    try:
        return process(
            args, ort, model, key, native, total, input_mode, emit, metrics, spec["sha256"]
        )
    finally:
        if metrics:
            metrics.finish()


def process(args, ort, model, key, native, total, input_mode, emit, metrics, model_hash):
    from execution_backend import ExecutionBackend
    from ncf_image_upscaler.imaging import upscale_image

    session = ExecutionBackend(
        ort, model, args.backend, args.output, emit, args.device_id, not args.no_cpu_retry
    )
    emit(
        "ready",
        total=total,
        backend=session.backend,
        fallback_reason=session.fallback_reason,
        inference_mode="full_frame" if key == "photo2" else "tiled",
    )
    from onnx_engine import OnnxEngine

    started = time.perf_counter()
    emit("phase", phase="preparing_image")
    result = upscale_image(
        args.input,
        args.output,
        OnnxEngine(session, key, native, total, emit, metrics),
        scale=args.scale,
    )
    emit(
        "completed",
        path=str(result.path),
        width=result.output_size[0],
        height=result.output_size[1],
        seconds=round(time.perf_counter() - started, 3),
        alpha=result.has_alpha,
        model=args.model,
        scale=args.scale,
        backend=session.backend,
        node_events=session.node_events,
        profile_note=session.profile_note,
        profile_scope="first successful forward per session",
        fallback_reason=session.fallback_reason,
        dark_tiles=metrics.black_tiles if metrics else 0,
        artifact=key,
        artifact_sha256=model_hash,
    )
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except Exception as error:
        emit("error", message=str(error), error_type=type(error).__name__)
        import traceback

        traceback.print_exc(file=sys.stderr)
        sys.exit(1)
