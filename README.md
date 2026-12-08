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

### Built for your computer

- **macOS:** enhance images on Apple Silicon and automate workflows with the
  included command-line tool.
- **Windows:** choose GPU or CPU processing and make the interface your own with
  Soft, Fluent, and Studio appearances.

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

Open an image or folder, choose Photo, Illustration, or Fast and a scale, then
compare the enhanced image with the original before saving. Choose a graphics
card or CPU in Settings and select the appearance you prefer.

The installer includes Python. Missing models are downloaded during a visible,
cancellable setup; once ready, image processing works offline. Windows 10 x64
build 19045 has been tested, including DirectML on Intel UHD Graphics. Windows 11
and other GPU vendors have not been broadly validated. The installer is unsigned
and requires .NET Framework 4.8 and the Microsoft Visual C++ x64 Runtime.

Known NVIDIA MX110 issues can produce black or partially black results. If affected,
select CPU in Settings and repeat the entire image. See [issue #4](https://github.com/no-colours-fabric/ncf-image-upscaler/issues/4)
and [issue #5](https://github.com/no-colours-fabric/ncf-image-upscaler/issues/5).

See the [Windows guide](apps/windows/README.md) for installation, settings, and
troubleshooting, and the [Windows build guide](docs/windows-build.md) for development.

## Documentation

| Guide | What it covers |
| --- | --- |
| [Installation and storage](docs/installation.md) | Verify a download, install or update, find local files, troubleshoot, and uninstall |
| [macOS user guide](docs/usage.md) | First launch, models, image comparison, saving, keyboard shortcuts, and CLI options |
| [Windows user guide](apps/windows/README.md) | Installation, processing, GPU/CPU settings, and troubleshooting |
| [Contributing](CONTRIBUTING.md) | Architecture, development setup, and checks |
| [Binary release guide](docs/binary-release.md) | Build and verify a standalone macOS DMG |
| [Verification notes](docs/verification.md) | Recorded checks and their limits |
| [Changelog](CHANGELOG.md) | Changes by version |

For a reproducible problem, [open a bug report](https://github.com/no-colours-fabric/ncf-image-upscaler/issues/new?template=bug_report.yml).
Include the app version, operating system and version, hardware, installation method, and steps to reproduce.
Share images only if they are safe to make public. For security vulnerabilities,
follow [SECURITY.md](SECURITY.md).

## Privacy

Image processing runs locally on your computer. Model setup requires an internet
connection; after the models are ready, processing works offline. There are no
accounts, subscriptions, activation, telemetry, or hosted inference.

See [macOS installation and storage](docs/installation.md) and the
[Windows guide](apps/windows/README.md) for platform-specific setup and storage.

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

See [Contributing](CONTRIBUTING.md) for macOS development, the
[Windows build guide](docs/windows-build.md) for Windows development, and
[verification notes](docs/verification.md) for recorded checks.

## License and acknowledgments

NCF Image Upscaler is licensed under [BSD-3-Clause](LICENSE). It uses existing
Real-ESRGAN models and an MLX port; it does not claim to train a new model.
Third-party components retain their own licenses, including Apache-2.0 for
BasicSR-derived code. See [THIRD_PARTY.md](THIRD_PARTY.md) and [licenses/](licenses/).

Bug reports and focused contributions are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md)
and use [SECURITY.md](SECURITY.md) for vulnerability reports.
