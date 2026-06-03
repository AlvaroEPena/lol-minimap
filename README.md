# LoL Minimap Mirror (native Windows)

Mirror your League of Legends minimap onto a second monitor, scaled up and crisp.
Native Windows app (C# / .NET WinForms). No browser, no Node, no runtime install
for end users once published.

## Why it's safe (Vanguard / Riot ToS)

This is **read-only screen capture** - the same mechanism screenshot and
streaming tools (OBS, etc.) use. It:

- Only **captures and re-displays screen pixels**.
- **Never reads or writes League's memory.**
- **Never injects code, hooks, or attaches** to the game process.
- **Never sends input** to the game.

Because it never touches the game process, it does not trip Vanguard. It just
makes the minimap bigger on another screen - information already on your display.

> Not legal advice and not affiliated with Riot Games. Use at your own
> discretion. The design intentionally stays within the "external screen
> capture" boundary Riot has tolerated for streaming software.

## Features

- **Saved settings** - everything persists to
  `%APPDATA%\LolMinimapMirror\settings.json` and reloads next launch.
- **Visual crop tool** - click "Crop visually", drag a box over your minimap on
  a live screenshot of your League monitor, confirm. Coordinates are saved.
- **Flush window** - applying a crop resizes the mirror so the map fills it
  edge-to-edge.
- **Aspect-ratio lock** - dragging the mirror's edges resizes evenly (no
  distortion); fullscreen keeps the map a centered square (letterboxed).
- **Numeric control** - set monitor, resolution, and exact region pixels by hand.
- **Performance** - frame-rate cap, optional smoothing, always-on-top.

## Build / run (you, the developer)

Requires the .NET SDK (you have it installed).

```powershell
# from the project folder
dotnet run
```

## Produce a portable single .exe (for sharing)

```powershell
dotnet publish -c Release
```

The self-contained, single-file exe lands in:

```
bin\Release\net8.0-windows\win-x64\publish\LolMinimapMirror.exe
```

Copy that one file anywhere - it includes the .NET runtime, so it runs on any
Windows 10/11 x64 machine with nothing else installed.

> If your installed SDK is a different major version (e.g. .NET 9), change
> `<TargetFramework>net8.0-windows</TargetFramework>` in `LolMinimapMirror.csproj`
> to match (e.g. `net9.0-windows`).

## How to use

1. **Monitors** - pick the monitor League runs on (capture) and the monitor for
   the mirror (display).
2. **In-game resolution** - set it to match League.
3. **Crop visually** - drag a box over the minimap, press Enter.
4. **Open Mirror**, drag it to your second monitor.
5. Resize by dragging an edge (stays square/locked). **Double-click** or **F11**
   toggles fullscreen on the mirror monitor; **Esc** exits fullscreen.

## Notes / troubleshooting

- For best accuracy, set Windows display scaling to **100%** on the League
  monitor. The crop tool is DPI-tolerant, but 100% avoids edge cases.
- If capture is black, set League to **Borderless** (fullscreen-exclusive can
  block GDI capture on some GPUs).
- Keep the frame-rate cap modest (30 fps is plenty for a minimap) to keep CPU/GPU
  use low.

## Project layout

```
LolMinimapMirror.csproj   project + single-file publish settings
app.manifest              Per-Monitor-V2 DPI awareness
src/
  Program.cs              entry point
  AppSettings.cs          settings model + JSON load/save
  ScreenCapturer.cs       GDI screen capture helpers
  SettingsForm.cs         settings window (values + crop launcher)
  MirrorForm.cs           mirror window (aspect lock, fullscreen)
  CropForm.cs             visual crop overlay
```

## License

MIT
