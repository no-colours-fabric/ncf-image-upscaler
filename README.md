# NCF Image Upscaler

**Free, local AI image enhancement for macOS and Windows.**

NCF Image Upscaler brings native applications to Apple Silicon Macs and Windows
PCs. Enhance photos and illustrations on your own computer, preserve transparent
edges and partial alpha, and save the result as a separate PNG.

| macOS | Windows |
| --- | --- |
| **[Download for Apple Silicon](https://github.com/no-colours-fabric/ncf-image-upscaler/releases/download/v0.4.0/NCFImageUpscaler-0.4.0-arm64.dmg)** · [Installation](#download-for-mac) | **[Download for Windows x64](https://github.com/no-colours-fabric/ncf-image-upscaler/releases/download/windows-v0.3.0/NCFImageUpscaler-0.3.0-windows-x64-setup.exe)** · [Installation](#windows) |

### What you can do

- **Enhance photos and illustrations.** Choose Photo, Illustration, or Fast and
  enhance at ×1, ×2, or ×4.
- **Browse and compare.** Open an image or folder, compare the original and
  enhanced result, and zoom into details.
- **Preserve transparency.** Keep RGBA and partial alpha without adding a background.
- **Save safely.** Export separate PNGs without replacing the original image.
- **Work locally.** Image processing runs on your computer without accounts,
  subscriptions, activation, telemetry, or hosted inference. Model setup requires
  an internet connection; processing works offline once models are ready.

### Made for each platform

- **macOS:** native Apple Silicon app with an MLX engine and a command-line tool
  for scripted workflows.
- **Windows:** native app with DirectML GPU and CPU processing. Choose a device
  in Settings, switch GPU on or off when available, and select Soft, Fluent, or
  Studio appearance. Window size and appearance are remembered. Optional local
  diagnostic reports are off by default.

![NCF Image Upscaler on macOS showing an original and enhanced RGBA sample](docs/assets/app-preview.jpg)

*macOS interface with a synthetic transparency sample, enhanced locally at ×4.*

## Download for Mac

**[Download NCF Image Upscaler 0.4.0 for Apple Silicon](https://github.com/no-colours-fabric/ncf-image-upscaler/releases/download/v0.4.0/NCFImageUpscaler-0.4.0-arm64.dmg)** · [All releases and checksums](https://github.com/no-colours-fabric/ncf-image-upscaler/releases)

Requires **macOS 14 or later** and **Apple Silicon** (M1 or later).
No separate Python or Xcode installation is needed. There are no accounts,
subscriptions, or activation.

1. Open the DMG and drag **NCF Image Upscaler** into **Applications**.
2. Open the app. It installs its bundled engine locally on the first launch.
3. Choose **Download Models** in the setup window. All presets total about 78 MB;
   this is an explicit download. After setup, processing works offline.
4. Open an image or folder, select a model and scale, click **Enhance**, then **Save**.

**Not notarized by Apple.** This build uses a local ad-hoc signature rather than
an Apple Developer ID signature. If macOS blocks the first launch and you trust
the downloaded release, use **System Settings → Privacy & Security → Open Anyway**,
then confirm **Open**. See [Apple's instructions](https://support.apple.com/en-us/102445).
The release includes a SHA-256 checksum. Do not override a malware or damaged-app warning.

Open **NCF Image Upscaler → Models…** to check models, finish downloading them, or retry
an interrupted download. The app never downloads models when you start inference.
Intel Macs and Linux are not supported. See [limitations](#limitations).

## Windows

**[NCF Image Upscaler for Windows 0.3.0 — GPU/CPU installer](https://github.com/no-colours-fabric/ncf-image-upscaler/releases/download/windows-v0.3.0/NCFImageUpscaler-0.3.0-windows-x64-setup.exe)** · [Windows checksums](https://github.com/no-colours-fabric/ncf-image-upscaler/releases/download/windows-v0.3.0/SHA256SUMS.txt)

This independently versioned Windows application is **unsigned**. Open an image
or folder, select a preset and scale, compare the result, and use Save or Save As
to export a separate PNG. In Settings, choose Automatic, CPU, or a named GPU;
manage models and opt in to local diagnostic reports. Choose Soft, Fluent, or
Studio appearance from the toolbar. Window size and appearance are remembered.
See the [Windows guide](apps/windows/README.md) and [build guide](docs/windows-build.md).

The installer contains the application and Python runtime, **no model weights**.
Missing models are prepared automatically from Hugging Face in a visible,
cancellable setup before image inference. Verified caches need no network;
**Settings → Manage models…** remains available for repair/retry.
No manual model downloads or Python commands are needed. Windows 10 x64 build
19045 is the tested environment;
DirectML execution has been checked on Intel UHD Graphics, with CPU fallback.
Windows 11 and other GPU vendors have not been broadly validated.
GPU speedups depend on hardware and workload; initial compilation can be slow.
The app installs per-user; system .NET Framework 4.8 and Microsoft Visual C++ x64
Runtime prerequisites must be present. Installing missing prerequisites may need
administrator permission; see the Windows guide.
Known NVIDIA MX110 issues can produce black or partially black results. If affected,
select CPU in Settings and repeat the entire image. See [issue #4](https://github.com/no-colours-fabric/ncf-image-upscaler/issues/4) and [issue #5](https://github.com/no-colours-fabric/ncf-image-upscaler/issues/5).
See [platform boundaries](docs/architecture/platforms.md) and
[Windows model provenance](docs/windows-models.md).

## Documentation

| Guide | What it covers |
| --- | --- |
| [Installation and storage](docs/installation.md) | Verify a download, install or update, find local files, troubleshoot, and uninstall |
| [macOS user guide](docs/usage.md) | First launch, models, image comparison, saving, keyboard shortcuts, and CLI options |
| [Windows user guide](apps/windows/README.md) | Installation, processing, GPU/CPU settings, appearance, and diagnostics |
| [Contributing](CONTRIBUTING.md) | Architecture, development setup, and checks |
| [Binary release guide](docs/binary-release.md) | Build and verify a standalone macOS DMG |
| [Verification notes](docs/verification.md) | Recorded checks and their limits |
| [Changelog](CHANGELOG.md) | Changes by version |

For a reproducible problem, [open a bug report](https://github.com/no-colours-fabric/ncf-image-upscaler/issues/new?template=bug_report.yml).
Include the app version, operating system and version, hardware, installation method, and steps to reproduce.
Share images only if they are safe to make public. For security vulnerabilities,
follow [SECURITY.md](SECURITY.md).

## macOS: install from source

Source installation requires **Python 3.12–3.14** and **Xcode Command Line Tools**
(for the native app). Install the latter with `xcode-select --install`.

```sh
git clone https://github.com/no-colours-fabric/ncf-image-upscaler.git
cd ncf-image-upscaler
./scripts/install.sh
```

Alternatively, use **Code → Download ZIP**, extract the archive, and run the installer
from its folder. The installer creates `~/Applications/NCF Image Upscaler.app` and the
`ncf-upscale` command. It does not download Python or model weights. If it adds
`~/.local/bin` to your shell profile, open a new terminal before using the command.

Download models from the app's **Models…** window or explicitly from the CLI:

```sh
ncf-upscale models download all
ncf-upscale doctor
```

Use `./scripts/install.sh --cli-only` for the command-line tool alone. The DMG does
not modify your shell profile or install a command into `PATH`.
Select a source-build interpreter with
`NCF_IMAGE_UPSCALER_PYTHON=/path/to/python3.12 ./scripts/install.sh`.

Normal source installation copies the package into Application Support; the source
folder can then be moved or deleted. Keep the selected Python installation available.
The DMG contains a separate standalone engine and does not depend on a source installation.

## macOS: command-line usage

```sh
ncf-upscale photo.jpg
ncf-upscale photo.jpg --scale 1
ncf-upscale photo.jpg --scale 2
ncf-upscale transparent.png --model anime
ncf-upscale photo.jpg --model fast --output result.png
```

The default is the photo preset at ×4. `photo.jpg` becomes `photo_4x.png` beside the
original. Existing CLI outputs require `--overwrite`; even that flag cannot replace
the original. Use `--quiet` to print only the output path to stdout.

```sh
ncf-upscale --help
ncf-upscale models list
ncf-upscale models verify
```

See the [user guide](docs/usage.md) for models, keyboard shortcuts, file operations,
transparency handling, and troubleshooting.

## Privacy and storage

Inference runs locally: on the Apple GPU on macOS, and on GPU or CPU on Windows.
The applications use local workers. The macOS worker/CLI never download missing models.
Windows may prepare missing models automatically in a separate visible,
cancellable setup before inference; its image worker never downloads files.
Downloads use public model URLs without tokens, pinned to revisions and verified by SHA-256.

On macOS, the first-launch engine installation uses only the bundled payload, with integrity checks
and no network access. Model downloads use a bundled CA certificate store for HTTPS.

On macOS, models, dependencies, runtime environments, and installation caches live
under `~/Library/Application Support/ncf-image-upscaler/`, outside the repository.
On Windows, application data is stored under `%LOCALAPPDATA%\NCF Image Upscaler`.
Private temporary sessions hold unsaved enhancements and thumbnail caches.
See [storage and installation](docs/installation.md) for details and removal instructions.

## Limitations

- The processing pipeline uses **8-bit RGB/RGBA**. HDR, high-bit-depth workflows,
  animations, and multipage images are not supported.
- Alpha is resized with Lanczos, independently of the model. At ×1 it is copied
  unchanged. The model enhances color; it does not reconstruct the alpha mask.
- EXIF orientation is applied and the embedded ICC profile is retained. Other EXIF
  metadata is not copied. Outputs are PNG.
- Tiling limits GPU memory per pass; large output images still require RAM.
- AI enhancement can change textures, lettering, and fine details. Inspect the result
  before using it where fidelity matters.

## Development

For Windows development and verification, see the [Windows build guide](docs/windows-build.md).
The commands below apply to macOS.

```sh
./scripts/install.sh --dev
"$HOME/Library/Application Support/ncf-image-upscaler/runtime/env/bin/python" -m pytest -m 'not integration'
"$HOME/Library/Application Support/ncf-image-upscaler/runtime/env/bin/ruff" check .
"$HOME/Library/Application Support/ncf-image-upscaler/runtime/env/bin/ruff" format --check .
./scripts/test-native.sh
```

Development mode is editable and requires the source folder to stay in place.
GPU integration tests use locally installed models and never download weights.
See [CONTRIBUTING.md](CONTRIBUTING.md) for architecture and testing,
[verification notes](docs/verification.md) for local results, and
[CHANGELOG.md](CHANGELOG.md) for release notes.

## License and acknowledgments

NCF Image Upscaler is licensed under [BSD-3-Clause](LICENSE). It uses existing
Real-ESRGAN models and an MLX port; it does not claim to train a new model.
Third-party components retain their own licenses, including Apache-2.0 for
BasicSR-derived code. See [THIRD_PARTY.md](THIRD_PARTY.md) and [licenses/](licenses/).

Bug reports and focused contributions are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md)
and use [SECURITY.md](SECURITY.md) for vulnerability reports.
