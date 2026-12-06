# Architecture

```text
Vitral.exe (standard user privileges, in %LOCALAPPDATA%\Vitral or custom folder)
├─ Tray / Nucleo   System tray menu, Windows startup, Carousel rotation timer, Velopack auto-updates
├─ Motor           Renders active theme with SkiaSharp (media, live clockfaces, Screen Mirror, layers) → JPEG
├─ Pantalla        Direct WinUSB driver: handshake, 16 KiB bulk frame push, auto-reconnect
├─ Temas           %APPDATA%\Vitral\Temas, validated and normalized on load
├─ Sensores        Non-blocking background pipe client (cached reads in <1 ms; never stalls animations)
└─ Editor          WebView2 hosting React/Vite UI; exists only while the editor window is open

VitralSensores.exe (Windows Service, in C:\Program Files\Vitral\Sensores)
└─ LibreHardwareMonitor → local read-only named pipe "Vitral.Sensores" (network access explicitly denied)
```

## Why It's Built This Way

- **Only CPU temperature requires administrator rights** on Windows. Isolating LibreHardwareMonitor inside a tiny, read-only Windows service under `Program Files` (where only administrators can write) means the tray app, WebView2 editor, and user theme files **never run elevated**.
- **.NET 10** runs LibreHardwareMonitor natively inside the service and powers the lightweight WinForms tray host + WebView2 editor.
- **Non-blocking sensor polling:** `SensoresServicio` queries `VitralSensores` over the local named pipe on its own background thread so hardware polling latency (typically 150–400 ms on multi-device systems) never stalls the frame/animation loop.
- **Velopack + custom-location scripts:** `Vitral-win-Setup.exe` handles one-click per-user installation, automatic Windows startup, and background GitHub Release updates without UAC; `Vitral-win-Portable.zip` adds `Install-Vitral.bat` for custom install directories.
- **SkiaSharp** handles all compositing (media backgrounds, live 25 fps procedural clockfaces, native Win32 `BitBlt` Screen Mirror capture, and text/gauge overlays) and JPEG encoding. The editor preview is the exact JPEG sent to the USB panel.

## Resource Usage

- On a static theme without live clockfaces or Screen Mirror, the engine only redraws when a sensor value or clock digit changes, and re-sends the last JPEG once per second to satisfy the screen's 2–3 s firmware watchdog.
- When no screen is connected and the editor is closed, nothing is drawn and no sensors are polled.
- With the editor closed, `VitralSensores` only updates the hardware devices referenced by the active theme's visible layers.
- When the editor window closes, Windows Efficiency Mode (`EcoQoS`) is enabled and unused working set memory is trimmed.
- Fullscreen games automatically throttle animations, clockfaces, and Screen Mirror layers to `1 fps` when Game Mode is enabled.
- Videos and GIFs are decoded once to JPEG frames (`fondo.cuadros`) on import for minimal playback overhead.
