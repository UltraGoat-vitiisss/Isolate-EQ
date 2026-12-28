# Isolate EQ

### Hear what matters.

A free and open-source per-application audio equalizer for Windows 11.

Customize the sound of your games and applications without affecting the rest of your system.

![Version](https://img.shields.io/badge/version-0.4.0--beta.4-67dac5)
![License](https://img.shields.io/badge/license-MIT-blue)
![Platform](https://img.shields.io/badge/platform-Windows%2011-0078D4)

**[Download Isolate EQ](https://github.com/UltraGoat-vitiisss/Isolate-EQ/releases) | [French documentation](README.fr.md) | [Report a bug](https://github.com/UltraGoat-vitiisss/Isolate-EQ/issues)**

![Isolate EQ interface](docs/images/isolate-eq.png)

## Features

- 13-band real-time audio equalizer
- Per-application audio routing
- Automatic application-based profiles
- Equalizer APO and JSON profile import
- Interactive frequency response graph
- Low-latency WASAPI audio processing
- Instant English and French language switching
- System tray integration
- No game injection or network telemetry
- Optional VB-CABLE installation

## Install and try
1. Download/extract the beta setup ZIP. Run its setup executable (unsigned beta; source is available to inspect/build). .NET 10 Desktop Runtime is included.
2. If VB-CABLE is missing, select the optional **VB-CABLE** component in Setup. It includes the untouched official Pack 46 ZIP, verifies its hash and the Windows signature of the installer, then opens VB-Audio’s own administrator installation dialog. Select Install Driver and restart Windows afterwards. The driver is third-party donationware; all contributions are welcome at [www.vb-cable.com](https://www.vb-cable.com). Already-detected installations are left unchanged.
3. Keep your headphones/DAC as Windows' default output. Play audio in the target application and set **only its** output to **CABLE Input** (not CABLE In 16 Ch) in Settings > System > Sound > Volume mixer.
4. In Isolate EQ choose **CABLE Output** as virtual input and your real headphones/DAC as physical output. Start with low volume, 20 ms requested buffer, and conservative EQ/preamp.
5. To stop using Isolate EQ, change the target application's output back to Default in Windows first; then stop the engine. The Restore direct sound button opens the mixer with instructions, not automatic routing.

Test with a browser before a game. No claim of universal anti-cheat compatibility or measured end-to-end latency. The beta is unsigned; verify the SHA-256 from the release and use the source if in doubt.

## System tray
Clicking X hides the window in the Windows notification area, leaving audio and auto profiles running. Double-click the icon to reopen. Right-click → Exit to fully quit, including before installing a newer beta. The minimize-to-tray option controls the minimize button separately.

## Profiles
The detected-app dropdown scans running apps, Windows registered executables and Start menu shortcuts, as well as known local game installations (Apex, League of Legends, VALORANT, Counter-Strike 2). Select the game to fill its executable automatically; refresh or launch it if missing. The list is not exhaustive and manual executable selection remains available. Detection is local and does not change Windows routing.
Create named profiles, optionally associate an executable name, and save/edit/export/import from the EQ panel. Native JSON, Equalizer APO PK filters and GraphicEQ text supported; conversion to fixed bands may be approximate and asks for confirmation. Unsupported directives are rejected. Only one app at a time should be routed to the cable; automatic profile switching is not independent simultaneous EQ. Automatic mode requires a single recognized cable pair and an unambiguous active session. It may bypass EQ when no association matches; bypass removes preamp, so keep volume low.

## Architecture / limitations
Target app → CABLE Input → VB-CABLE → CABLE Output → WASAPI capture → bounded stereo buffer → 13 biquad filters + preamp → optional resampler → WASAPI playback → DAC. Other apps use the DAC directly. All audio arriving at the cable is processed, not PID-isolated. Manual Windows routing is required. 20/40/60 ms buffers are requested durations, not measured total latency; prolonged clock drift may cause dropouts. No automatic updates or recording.

## Build
Install .NET 10 SDK x64. From repository root:
```powershell
dotnet build IsolateEQ.sln -c Release
dotnet run --project tests/DspChecks -c Release --no-build
dotnet run --project src/IsolateEQ -c Release
dotnet publish src/IsolateEQ -c Release -r win-x64 --self-contained true -o dist/windows-x64
```
For packaging, see [installer](installer/) and [GitHub Actions workflow](.github/workflows/build.yml). The workflow publishes a self-contained installer artifact with dependency notices. On Windows, run NSIS from the installer directory.

## Beta reporting
[Testing checklist](docs/TESTING.md) · [Privacy](docs/PRIVACY.md) · [Security](SECURITY.md) · [Changelog](CHANGELOG.md) · [MIT license](LICENSE) · [Third-party notices](THIRD-PARTY-NOTICES.md)

Profiles/preferences and last error stay in `%LOCALAPPDATA%\IsolateEQ`. Uninstall does not remove these files or VB-CABLE. Review diagnostics for personal information before sharing. Open a GitHub issue when the repository is published.

[Interface user guide](docs/USER-GUIDE.en.md)

