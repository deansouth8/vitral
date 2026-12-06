# Contributing to Vitral

Thanks for wanting to help! Issues and pull requests are welcome.

## Ways to Help

- **Report your screen.** Even a quick "it works on my Peerless Vision 360" is super useful—use the [screen report](https://github.com/deansouth8/vitral/issues/new?template=pantalla.yml) template.
- **Report a bug** with the [bug report](https://github.com/deansouth8/vitral/issues/new?template=error.yml) template. The log at `%LOCALAPPDATA%\VitralDatos\vitral.log` (and `C:\Program Files\Vitral\Sensores\sensores.log` for sensor issues) usually pinpoints what went wrong.
- **Contribute features or fixes** here or upstream to the original project ([Ntropicsam/vitral](https://github.com/Ntropicsam/vitral)).

## Getting Set Up

You need Windows 10 or 11 (64-bit), the **.NET 10 SDK**, and **Node 24+**.

```bash
npm --prefix editor ci
npm --prefix editor run build
dotnet run --project src/Vitral.App
```

Close TRCC first—only one program can hold the WinUSB handle at a time. No screen attached? Run the editor standalone in a browser against a simulated device with `npm --prefix editor run dev`.

## Project Layout

| Folder | What lives there |
|---|---|
| `src/Vitral.Core` | USB protocol, model catalog, WinUSB, themes, backgrounds, live clockfaces, Screen Mirror capture, compositing, frame engine |
| `src/Vitral.Sensores` | LibreHardwareMonitor wrapper and non-blocking named-pipe sensor client |
| `src/Vitral.Servicio` | Read-only Windows sensor service (`VitralSensores.exe`) |
| `src/Vitral.App` | Tray app, Carousel timer, Velopack auto-updater, WebView2 editor host |
| `editor/` | Theme editor UI (React, Vite, Tailwind, Radix UI) with English & Spanish localization |
| `tests/Vitral.Core.Tests` | Core unit tests |
| `scripts/` | Build/release (`publicar.ps1`), custom-location setup (`install.ps1`), and on-demand stock theme downloader (`download-stock-themes.ps1`) |
| `docs/` | USB screen protocol and architecture notes |

## Before Opening a Pull Request

```bash
dotnet test tests/Vitral.Core.Tests
npm --prefix editor run typecheck
npm --prefix editor test
```

- Keep pull requests focused on one change.
- Add tests for new logic in `Vitral.Core` or `editor/`.
- Internal C# and TypeScript identifiers follow the original codebase's Spanish naming conventions from [Ntropicsam/vitral](https://github.com/Ntropicsam/vitral); user-facing UI strings go through `editor/src/i18n.ts` and `src/Vitral.App/Textos.cs` (please keep both English and Spanish translations in sync).
- Treat all imported theme files as untrusted and validate them in `ValidadorTemas` and `Medidas`.
- Keep the main app running without administrator rights—any privileged hardware reads belong strictly inside the read-only `VitralSensores` service.

## Adding Support for a New Screen

Most screen additions live in `src/Vitral.Core/Dispositivo/Catalogo.cs` and `docs/protocolo.md`. If your screen uses a different USB VID/PID or protocol, sharing a USB capture (USBPcap + Wireshark) of TRCC talking to it is the fastest way to add support.

By contributing, you agree that your work is licensed under [GPL-3.0](LICENSE).
