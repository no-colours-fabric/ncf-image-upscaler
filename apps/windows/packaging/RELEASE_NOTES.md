# NCF Image Upscaler for Windows 0.3.0

## Changes

- Settings now provides Automatic, CPU or a named graphics card. Saved choices
  are resolved by hardware descriptor after restart; a missing or ambiguous
  device uses CPU with an explanation.
- Diagnostic reports are optional and OFF by default. Existing reports remain
  available for manual export, including reports from the older Diagnostics app.
  No automatic upload, images, original names/paths or raw logs in the ZIP.
- Compact Settings: CPU retry below device selection, report/export buttons in
  one row and model management below. No technical hardware/status paragraphs.
- Remember the normal size of the last closed window; open centered and reduce
  proportionally to the monitor work area when needed. Closing cancellation
  does not change the saved size. Maximized state is not restored.

## Known GPU issues

**This release does not fix the observed NVIDIA MX110/DirectML problems.**
Photo can return a black image without reporting an error (#4). A later GPU
error and CPU retry can leave previously corrupted GPU tiles in the final image
(#5). If affected, choose Processor (CPU) in Settings and repeat the entire
image. Successful device detection and an exit0 do not guarantee image quality.

- https://github.com/no-colours-fabric/ncf-image-upscaler/issues/4
- https://github.com/no-colours-fabric/ncf-image-upscaler/issues/5

## Installation and verification limits

Per-user x64 installation; no models in the installer or GitHub assets. Missing
models are prepared visibly/cancellably from pinned Hugging Face artifacts before
inference. Verified caches need no network. ORT telemetry remains disabled.

Existing .NET Framework4.8 and Microsoft Visual C++ x64 Runtime14.29+ with the
required exports are prerequisites. Installing a missing system prerequisite
may require administrator permission. Python is included; setup is unsigned.

Tested Windows10 x64 build19045. Local evidence distinguishes controlled WPF
layout/settings/lifecycle checks from small real CPU enhancements and weight-free
GPU capability processes. Prior Intel UHD model execution evidence is separate;
no new NVIDIA correctness, Windows11, full native parity or OS network-block
claim is made. Runtime/model versions are unchanged from Windows0.2.0.

Uninstall keeps models, preferences, diagnostics and user originals/results.
Windows releases do not replace the latest macOS release.
