# Windows processing settings

Open **Settings**. Choose Automatic (default display GPU), CPU, or a named GPU;
choose whether a reported GPU error may retry on CPU, then **Save settings**.
Cancel leaves choices unchanged. Settings work without a GPU and show the currently used device.

`processing.preferences` stores defaults atomically under normal Windows app data.
New windows/restarts read the latest defaults; other open windows keep their choices.
Saved GPU descriptors (vendor/device/name) are resolved on restart; DXGI indexes
are transient. Missing or identical ambiguous matches use CPU with an explanation.
CPU retains the last selected GPU descriptor for the toolbar On shortcut; this
restores the same device after reopening, even if its transient index changes.
The toolbar GPU On/Off shortcut is retained; a local weight-free check may find
an available GPU even when enhancement is explicitly set to CPU. This probe does
not validate image correctness on a full model. No model downloads occur in it.

The dialog shows a device choice/current device, the CPU retry checkbox and
optional report collection. Export and Open report folder share one row, with
Manage models below. Hardware/memory/backend detail text and the More options
expander are absent.
The window is capped to the owner's monitor work area. The body scrolls when
needed on a small screen; Save and Cancel remain outside the scroll area.

## Optional diagnostics

**Record diagnostic reports** is unchecked by default. Save settings to enable/
disable. OFF means no detailed worker `--diagnostics`, attempt journals, diagnostic
tile/memory sampling or retained capability reports. Normal progress/error status,
bounded private temporary worker logs and minimal first-forward provider checks
remain operational. Raw runtime logs are never included in an exported report.

ON records future attempts, including errors and cancellation, with sanitized
build/model/hardware details, dimensions, timings, sampled numerical pixel
aggregates, exact Windows/psutil/Job/DXGI memory counters and provider evidence.
No image is captured. Reports live under the normal app data `diagnostics` folder.
GPU counters are process budget/usage samples, not total free VRAM or a peak.
Provider node events describe first successful forwards per session, not every
tile's utilization. Dark-output warnings are not a universal correctness test.

**Export report** writes a new local ZIP from at most30 recent schema-checked
reports and also reads older reports from the separate Diagnostics app. OFF and
export do not move/delete existing reports. Nothing is uploaded automatically.
Source filenames/paths, image hashes, usernames/hostnames, raw logs, pixels and
screenshots are omitted. Export is available while collection is OFF.

## Models and known issues

**Manage models** retains visible preparation/repair. Models stay outside the
installer and inference never downloads. Current defects remain open:

- [#4 NVIDIA MX110 silent zero Photo output](https://github.com/no-colours-fabric/ncf-image-upscaler/issues/4).
- [#5 Corrupt earlier GPU tiles retained after CPU retry](https://github.com/no-colours-fabric/ncf-image-upscaler/issues/5).

Settings changes do not fix these defects. Use CPU as a reference if results look
wrong. Other GPU/driver compatibility is not guaranteed by an availability probe.

## Local review checks

`apps/windows/scripts/build.ps1 -BundleOnly` stages, compiles and audits a local
bundle without producing or replacing an installer; the usual cache/build-root/
ISCC arguments remain required. Source identity is in `resources/build.json`.
`check-settings.ps1 -TestRoot <new-test-root> -Bundle <bundle> -ModelRoot <verified-cache>`
runs controlled selection/settings checks plus three small real CPU enhancements
and weight-free capability processes. It never downloads models. `check-ui.ps1`,
`check-components.ps1` and `check-diagnostics.ps1` cover related geometry/lifecycle/
privacy cases. Component renders are not native desktop screenshots.

`check-settings.ps1 -PolicyOnly -TestRoot <new-test-root> -Bundle <bundle>`
uses controlled inventory and skips model inference/capability processes. CI
runs this mode plus the report allowlist/export checks without downloading models.
