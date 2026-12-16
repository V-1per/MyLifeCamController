# My LifeCam Controller

**English** · [Português](README.pt.md)

A Windows app that controls every setting of a webcam (focus, exposure, zoom, brightness, white balance…) and the basic settings of a microphone (volume, mute). It was made for the **Microsoft LifeCam Studio** but works with any USB (UVC) webcam.

It came from a real problem: the LifeCam Studio's autofocus keeps "hunting" and the image goes blurry every now and then. With this app you turn off **Auto** for focus, set the value by hand, and it stays saved.

## Download

Get `MyLifeCamController.exe` from the [latest release](https://github.com/V-1per/MyLifeCamController/releases/latest). It's a single file, no installer needed. It requires the [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0).

## Features

- Modern **dark** look, with the preview, the microphone and the camera controls in separate cards.
- Lists the connected cameras and shows **every control the camera supports**, with a slider and an **Auto** switch when an automatic mode exists.
- Live **preview** (if another app is using the camera, the controls still work).
- Shows in real time what the automatic modes are doing (for example, the focus value changing).
- **Saves your changes automatically** per camera and re-applies them when you open the app.
- **Microphone**: pick any microphone (by default the camera's own, if found), set the input volume, mute it, and watch a live level meter. Volume and mute are the same values as Windows Sound settings, and are saved and re-applied like the camera settings.
- **When Windows starts** (bottom right), choose:
  - *Do nothing*;
  - *Apply my settings (no window)*: the LifeCam goes back to autofocus when you restart the PC; this re-applies your settings at every sign-in and exits;
  - *Open this app (minimized)*: the app opens in the taskbar at every sign-in and applies your settings. While it's minimized the preview and the level meter are paused, so the camera and microphone are free for other apps.
- Only one window at a time: opening the app again brings the existing window to the front.
- **Driver settings…** button that opens the driver's own settings window.
- **Reset to defaults** puts everything back to the factory values.
- **English / Português**: pick the language at the top of the window (by default it follows the Windows language).

## Requirements

- Windows 10/11
- [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0) (to run)
- .NET 9 SDK (only to build)

## Build and run

```powershell
dotnet build -c Release
dotnet run --project src/MyLifeCamController -c Release
```

Create a single executable in `publish/`:

```powershell
dotnet publish src/MyLifeCamController -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

> Choose the "When Windows starts" option from the executable in the folder where it will stay: the startup entry stores the executable's path.

## Tests

```powershell
dotnet test                                  # all
dotnet test --filter Category!=Hardware      # only the ones that don't need a camera
```

The hardware tests use the real camera: they read the controls and change the brightness for a moment, restoring the original value at the end. If there is no camera, they pass without doing anything.

## Command line

| Command | What it does |
| --- | --- |
| `MyLifeCamController.exe` | Opens the window. |
| `MyLifeCamController.exe --apply` | Applies the saved settings to every connected camera and microphone, without a window (waits up to 30 s for the camera to appear). Writes a log to `%APPDATA%\MyLifeCamController\apply.log`. |
| `MyLifeCamController.exe --minimized` | Opens the window minimized (used by "Open this app" at sign-in; retries for 30 s if the camera isn't there yet). |

## How it works

The app talks directly to the driver through the DirectShow interfaces `IAMCameraControl` (focus, exposure, zoom, pan, tilt…) and `IAMVideoProcAmp` (brightness, contrast, white balance…). The microphone uses Windows Core Audio: `IAudioEndpointVolume` (volume, mute) and `IAudioMeterInformation` (level; the app opens a capture stream only to make Windows measure it, and the audio is discarded, never stored). The COM interop is hand-written in `src/MyLifeCamController.Core/DirectShow/Interop.cs` and `src/MyLifeCamController.Core/Audio/CoreAudioInterop.cs`, with no external libraries.

```
src/
  MyLifeCamController.Core/   UI-free logic: interop, camera, microphone, preview, settings
  MyLifeCamController/        WinForms app (window, control rows, microphone card, --apply mode, startup)
    Ui/                       dark theme and custom-drawn controls (slider, switch, level meter, cards)
tests/
  MyLifeCamController.Tests/  xUnit tests (pure logic + real camera)
```

Settings are stored in `%APPDATA%\MyLifeCamController\settings.json`. Only the controls you changed are saved.

The level meter needs microphone access for desktop apps (Windows Settings > Privacy > Microphone). Without it, volume and mute still work.

## Known limitations

- Some apps (Discord, browsers) may turn autofocus back on when they start using the camera. If that happens, open the app and your settings are applied again.
- Settings are saved per USB port: if you plug the camera into a different port, Windows sees it as a different device.

## Inspiration

- [WebCam-Settings](https://github.com/Simon311/WebCam-Settings): the driver's native settings window
- [CameraControlLib](https://github.com/marcellarius/CameraControlLib): control via DirectShow
- [cfg-cam](https://github.com/SuslikV/cfg-cam): saving and restoring settings
