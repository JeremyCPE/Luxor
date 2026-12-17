# Luxor

[![CI](https://github.com/JeremyCPE/Luxor/actions/workflows/dotnet-desktop.yml/badge.svg)](https://github.com/JeremyCPE/Luxor/actions/workflows/dotnet-desktop.yml)

Luxor is a small Windows application that makes the screen warmer as the day goes on. You give your wake-up time and your bedtime; Luxor gradually removes blue light between the two and gives the normal colours back the next morning. It also changes the brightness of laptop screens.

Built with C#, .NET 10 and [Avalonia](https://avaloniaui.net/).

## Features

- **Schedule**: the blue reduction goes from 0 % at wake-up to 100 % at bedtime, and stays there until the next wake-up. A bedtime after midnight works too.
- **Manual mode**: disable the schedule to choose the colours yourself.
- **Brightness**: a slider for the screens that let Windows change it, usually the built-in panel of a laptop.
- **Start with Windows**: optional, off by default.
- Settings are kept in `%LocalAppData%\Luxor\config.json`. Normal colours come back when you close Luxor.

## Run it

You need Windows 10 or 11 and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```
git clone https://github.com/JeremyCPE/Luxor.git
cd Luxor
dotnet run --project Luxor.Desktop
```

To get a single `.exe` that does not need .NET:

```
dotnet publish Luxor.Desktop -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## Tests

```
dotnet test
```

The tests replace the screen and the clock with fakes, and open the real views in a headless window. They also run on Linux, where the three tests that call the real Windows APIs are skipped. On each pull request, GitHub Actions runs everything on Windows, then starts the application and closes it.

## Architecture

```mermaid
flowchart LR
    Views["Views (Avalonia)"] --> ViewModels["View models (ReactiveUI)"]
    ViewModels --> Services["LuxorServices"]
    Services --> Logic["DaySchedule + GammaRamp"]
    Services --> Cycle["Cycle (every 5 s)"]
    Services --> Settings["UserSettingsServices (JSON)"]
    Services --> Display["IDisplayController"]
    Display --> Windows["WMI (brightness) + GDI (gamma ramp)"]
```

| Project | Role |
| --- | --- |
| `Luxor` | Views, view models, schedule, settings and access to the screen |
| `Luxor.Desktop` | Windows entry point |
| `Luxor.Test` | Unit and view tests |

`DaySchedule` and `GammaRamp` are pure calculations. Everything that touches the screen is behind `IDisplayController`.

## Known limits

- **Gamma API**: Luxor uses [`SetDeviceGammaRamp`](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/nf-wingdi-setdevicegammaramp), which Microsoft recommends against because its result depends on the hardware and the driver. For daily use, prefer the Night light feature of Windows. Luxor is a learning project.
- **Strong reductions can be refused**: Windows limits how far a gamma ramp can go. Setting the `DWORD` value `GdiIcmGammaRange` to `256` in `HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ICM`, then restarting, removes this limit. This changes the whole computer.
- **Colour profiles**: Luxor replaces the current ramp, including one loaded by a screen calibration tool.
- **External monitors**: their brightness is usually not available. Setups with several screens are not handled separately.
- If Luxor is killed instead of closed, the colours stay as they are until it runs again or Windows resets them.
