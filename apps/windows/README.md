# NCF Image Upscaler for Windows

Local image enhancement with DirectML GPU acceleration and CPU fallback.
Windows 10 x64 build 19045 with Intel UHD Graphics is tested; Windows 11 and
other GPU vendors have not been validated. Windows is versioned independently
from macOS. Full native interaction/visual parity is not yet verified.

## Install and use

Run the Windows setup executable. The application installs per-user without
administrator privileges **when system prerequisites are already installed**:
.NET Framework 4.8 and a suitable Microsoft Visual C++ 2015–2022 Redistributable
(x64, version 14.29 or newer with the required ORT exports). Setup checks them
before copying the app; startup also checks the native runtime. Installing a
missing system prerequisite may require administrator permission. Get the
[VC++ Runtime from Microsoft](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist).
Python is included. The application is unsigned.

1. Open the application. If models are missing or damaged, visible setup starts
   automatically and prepares the required files from public Hugging Face.
2. Progress, model sizes and Cancel are shown. Every file is verified with SHA-256
   before atomic publication; incomplete files are never used. Ready files are
   reused without network. **Settings → Manage models…** offers an explicit repair/retry action.
3. Open an image or folder, choose Photo / Illustration / Fast and ×1 / ×2 / ×4,
   then Enhance. After preparation, processing requires no network or account.
4. Compare the original/result and choose Save or Save As to export a separate
   PNG. The input is protected, including filesystem aliases.

The installer contains no model weights. Models are not distributed through
GitHub. If Enhance needs an absent or corrupt artifact, it completes visible
preparation first, then starts the local worker only if the same image/preset
is still current. Cancel/error preserves prior results and does not start a
worker or silently retry. The image inference engine never downloads models.

## Settings and optional diagnostics

**Settings** contains device selection, diagnostics and model management.
Choose Automatic (default graphics card), CPU, or a named GPU. Save settings
applies to this window and stores defaults for new windows and future launches.
Other open windows keep their choices. GPU descriptors are resolved on restart;
missing/ambiguous matches use CPU with an explanation instead of a stale index.

**Record diagnostic reports is OFF by default.** Enabling records future attempts
and capability checks. OFF stops new detailed collection and report files,
while preserving export of older reports, including the separate Diagnostics app.
Export is explicit/local; images, source names/paths, raw runtime logs and user/
machine identifiers are excluded. Nothing is transmitted automatically. Normal
progress/errors and minimal execution-provider verification still work when OFF.
See [Settings details](SETTINGS.md).

## GPU and appearance

**GPU On / GPU Off** sits immediately left of Photo / Illustration / Fast.
The button is hidden unless a small, local, weight-free DirectML execution probe
succeeds. GPU On requests DirectML; CPU fallback is explicit if device/session
execution fails. GPU Off forces CPU. The status distinguishes a selected provider
from profiled execution, and labels mixed GPU/CPU nodes. Profiles describe the
first successful forward per session, not every tile or GPU utilization.

GPU performance depends on hardware, model and size. First compilation can take
minutes; a tiny image can be much faster on CPU. No universal speedup is promised.
The 8 GiB process commit guard does not cap device VRAM; Known defects remain open: [NVIDIA silent zero output (#4)](https://github.com/no-colours-fabric/ncf-image-upscaler/issues/4)
and [late CPU retry retaining corrupt GPU tiles (#5)](https://github.com/no-colours-fabric/ncf-image-upscaler/issues/5).
This settings change does not fix them. If a result looks wrong, select CPU
and repeat the image; GPU availability does not establish image correctness.

After **Settings**, choose **Soft**, **Fluent** or **Studio**. The choice is saved
immediately; new windows and future launches use the latest saved choice.
Existing windows keep their appearance. Small toolbar controls, themed dialogs
and a compact caption preserve room for the image. Maximization uses the current
monitor's work area, respecting the taskbar.

## Storage and removal

- Program: `%LOCALAPPDATA%\Programs\NCF Image Upscaler` by default.
- Downloaded models: `%LOCALAPPDATA%\NCF Image Upscaler\models`.
- Private temporary results: `%LOCALAPPDATA%\NCF Image Upscaler\sessions`.
- Preferences: application data under `%LOCALAPPDATA%\NCF Image Upscaler`.
- Save exports belong to the user-selected folder.

Use Windows Installed Apps to uninstall. The uninstaller removes installed program
files and shortcuts; downloaded models, preferences and user images are retained.
Close the app before manually removing its retained application data.

## Limits

DirectML GPU or CPU, with four CPU inference threads. The worker has an 8 GiB committed-memory guard
and checks system memory reserves; large images may fail safely. Photo ×1/×2
uses the untiled native ×2 model; its former tiled path is disabled.
The other presets use tiled native ×4 inference. Processing may be slow; progress
is based on completed tiles, with stage/elapsed time for full-frame processing.

Windows uses separately pinned public ONNX conversions. These differ from the
earlier MLX-FP16-derived local Windows research models. Neither numerical identity
with macOS nor broad photographic quality is claimed. Canonical-folder alias
routing, some native shell/clipboard/accessibility interactions, exact shared
app-icon raster parity and full native desktop flows remain unverified/incomplete.
OS-level network isolation has not been tested. First preparation needs internet.

Build and release instructions are in `docs/windows-build.md` at the repository
root. Model provenance and exact pins are in `models.json` and the included model
cards. Never place model weights in an installer, Git commit or GitHub asset.

Window size is remembered after a window actually closes. New windows open centered in the monitor work area (excluding the taskbar), proportionally reduced if needed. Maximized/minimized windows save their normal restore size; maximized state and screen position are not restored.
