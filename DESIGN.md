# Vitral Design Notes

Internally, the editor is called the "Light Table": the cooler screen sits front and center like a slide on an illuminated table, and every tool lives cleanly around the edges. It is a utility first, so clarity wins.

## Theme Editor Layout

A three-column window with a single top bar:

- **Top bar:** Theme name and save status; quick **Gallery** button; live screen status (model, resolution, current FPS); one primary accent action (**Show on the screen**); and Settings.
- **Left column — Layers & Themes:** Layers stacked top-to-bottom with live sensor readouts right beside each item, layer add buttons (**Sensor**, **Clock**, **Text**, **Gauge**, **Clockface**, **Screen Mirror**), and a compact **Your themes** quick strip plus **Browse all** button for the full-window **Theme Gallery** modal (category tabs + search + lazy-loaded 4:3 thumbnails).
- **Center column — Live Canvas & Carousel:** The exact JPEG sent to the USB panel, displayed at its native aspect ratio. Click layers in the list or directly on the canvas to select, drag with snap guides, or drag the corner handle to resize. Below the canvas sits the animation timeline (play/pause, frame scrubbing) and the NZXT-style **Carousel** rotation bar (on/off switch, duration selector, horizontal thumbnail slots, reorder/remove controls, and Gallery picker).
- **Right column — Inspector:** Context-sensitive controls for the selected layer or background:
  - **Sensor / Text / Digital Clock:** Sensor picker, short/detailed format or 12h/24h clock options, 8 bundled fonts, size, alignment, color, and **Readability** contrast measurement against the brightest background frame with a one-click dark backdrop when contrast drops below `4.5:1`.
  - **Clockface:** Style picker (*Chronograph, Orbital, Radar, Swiss Minimal, Cyber Ring*), size slider, Center action, rotation (`0°/90°/180°/270°`), independent color pickers (seconds/accent, hour hand/ring, minute hand/ring, ticks & rings), and optional dial backdrop color + opacity (`0%–100%`).
  - **Screen Mirror:** Display selector (auto-detected physical resolutions), Fill screen / PiP presets, Fit mode (`Fill`, `Fit`, `Stretch`), frame rate (`1–30 fps`), corner radius, and `%` display region crop.
  - **Background:** Media upload (image, GIF, video, `Theme.zt`), layout frame presets, fit mode, and background color.
  - **Display footer:** Brightness slider and display rotation.

Readability is a core differentiator from TRCC, where temperatures frequently disappear into bright backgrounds: Vitral measures contrast automatically and warns you whenever text becomes hard to read.

## On-Screen Typography & Palette

- Default numeric font: **Barlow Semi Condensed** 600 with tabular figures (numbers never jitter as digits change). Compact enough to fit large on 640 px screens and readable from across a desk (SIL Open Font License, bundled).
- Suggested foreground swatches: Bone `#f4efe6`, Amber `#ffb020`, Ice `#7ad3ff`, Coral `#ff6b5a`; labels in `#9aa3b5`.

## Editor Window

Dark-only by design—the editor frames a glowing LCD preview, and a bright chrome window would wash it out. Design tokens live in `editor/src/estilos.css` (`@theme`).

- **Fonts:** Windows 11 native `Segoe UI Variable` for UI chrome; `Barlow Semi Condensed` with tabular numerals for live readings, FPS, and contrast ratios.
- **Type scale:** 13 px body text (desktop tool density), 12 px helper text, 14 px section headers and values.
- **Radii:** 6 px controls, 10 px menus/dialogs.
- **Spacing:** 4 px grid; 236 px / flexible / 292 px columns; minimum window size `1040 × 640`.
- **Palette & contrast** (all pairs pass WCAG 2.2 AA):

  | Token | Value | Against | Contrast |
  |---|---|---|---|
  | `texto` | `#ecebe6` | `panel` `#181b21` | 14.5:1 |
  | `texto-2` | `#a3a9b5` | `panel` / `campo` `#252a33` | 7.3:1 / 6.1:1 |
  | `texto-3` (hints) | `#8a919e` | `panel` | 5.4:1 |
  | `acento` (selection & focus) | `#6ea8ff` | `fondo` `#121419` | 7.6:1 |
  | `sobre-acento` (primary button) | `#0d0f14` | `acento` | 8.0:1 |
  | `borde-fuerte` (inputs) | `#737b8b` | `panel` / `campo` | 4.1:1 / 3.4:1 |
  | `exito` / `aviso` / `peligro` | `#5dd39e` / `#ffb020` / `#ff7a6b` | `panel` | 9.3 / 9.4 / 6.1:1 |

- **One primary accent button** per view: **Show on the screen**.
- Accessible primitives via Radix UI (Dialog, Select, Slider, Checkbox, Switch, ContextMenu) with single-stroke Tabler icons; no decorative motion (`prefers-reduced-motion` disables transitions).
