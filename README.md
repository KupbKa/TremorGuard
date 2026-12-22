# TremorGuard

A lightweight Windows accessibility utility that stabilizes mouse movement, prevents accidental clicks and keystrokes, and adapts to hand tremor without external dependencies.

Built with WPF on `.NET Framework 4.7.2` (`net472`) using low-level Windows input hooks (`WH_MOUSE_LL` and `WH_KEYBOARD_LL`).

## Features

- **Mouse Stabilization (One Euro Filter + Deadzone):** Smooths cursor jitter while preserving responsiveness for intentional fast movements.
- **Jerk / Spike Limiter:** Caps sudden high-velocity cursor jumps (`MaxSpeedPxPerSec`).
- **UI Target Assist:** Gently slows the cursor when hovering over interactive UI controls using Windows UI Automation.
- **Click Protection:**
  - **Click Freeze:** Briefly freezes cursor movement right after a mouse button press.
  - **Click Debounce & Spike Guard:** Filters unintended double-clicks and blocks clicks triggered during sudden cursor spikes.
  - **Scroll Wheel Filter:** Suppresses accidental micro-scrolls.
  - **Extra Mouse Button Blocking:** Optional blocking of middle and side (`X1`/`X2`) mouse buttons.
  - **Click Lock & Dwell Click:** Hold-to-drag Click Lock and hands-free Dwell Click with a visual progress ring.
- **Keyboard Protection:**
  - **Key Debounce:** Filters accidental repeated keystrokes while preserving proper `KeyDown`/`KeyUp` pairing.
  - **Slow Keys:** Requires holding a key briefly before registering the press to filter accidental touches.
- **8-Second Hand Calibration:** Guided calibration wizard that measures tremor amplitude and adjusts smoothing, deadzone, and click parameters automatically.
- **Quick Profiles:** Built-in presets (`Mild`, `Balanced`, `Strong`, `Low Latency`) accessible from both the main window and the system tray menu.
- **Global Pause Hotkey:** Press `Ctrl+Alt+P` anywhere to toggle filtering on/off with an on-screen status toast and audio cue.
- **Multilingual UI & Themes:** Supports 8 languages (`en`, `ru`, `es`, `de`, `fr`, `pt-BR`, `zh-CN`, `ja`), Dark/Light themes, UI scaling, and optional Windows startup (`--minimized`).

## Requirements

- Windows 10 or Windows 11
- `.NET Framework 4.7.2` (pre-installed on Windows 10/11)
- To build from source: .NET SDK (supporting `net472` targeting pack) or Visual Studio / MSBuild

## Building from Source

```powershell
dotnet build src/TremorGuard/TremorGuard.csproj -c Release
```

The compiled executable will be at:
`src/TremorGuard/bin/Release/net472/TremorGuard.exe`

## Usage

1. Run `TremorGuard.exe` (or download it from [Releases](https://github.com/KupbKa/TremorGuard/releases)).
2. Choose a quick profile or run **8-Second Calibration** to tune settings to your hand.
3. Use `Ctrl+Alt+P` at any time to pause or resume input filtering, or control it from the system tray icon.

## Security & Privacy

- **100% Offline & Zero Telemetry:** TremorGuard makes no network requests, includes no analytics/telemetry, and stores settings only locally on your machine.
- **Zero Third-Party Dependencies:** Built purely on the built-in Windows `.NET Framework 4.7.2` (`net472`) with no external NuGet packages.
- **Why Low-Level Hooks Are Used:** TremorGuard uses Windows `WH_MOUSE_LL` and `WH_KEYBOARD_LL` hooks solely to smooth cursor movement and filter accidental clicks/keystrokes in real time. No keystrokes or mouse activity are logged, saved, or transmitted. Because global input hooks can occasionally trigger heuristic false positives in antivirus scanners or Windows SmartScreen, every release is built transparently via [GitHub Actions](.github/workflows/release.yml).
- **Verifying Releases:**
  - Compare the downloaded executable against the `.sha256` file attached to each release (`Get-FileHash TremorGuard.exe -Algorithm SHA256`).
  - Verify GitHub's cryptographic build provenance attestation to confirm the binary was built directly from this repository's source code:
    ```powershell
    gh attestation verify TremorGuard.exe --owner KupbKa
    ```

## License

This project is licensed under the [MIT License](LICENSE) — anyone is free to use, copy, modify, and distribute it.
