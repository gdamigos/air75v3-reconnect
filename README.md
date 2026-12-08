# Air75Reconnect

Unpairs and re-pairs a Bluetooth keyboard (built for the NuPhy Air75 V3) on Windows with one command, for when the keyboard stops connecting and Windows won't re-pair it from Settings.

It removes every paired device with the configured name, scans for the keyboard in pairing mode, and pairs it again.

## Requirements

- Windows 10 2004 or later / Windows 11, with Bluetooth LE
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) to build
- [.NET 8 Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/8.0) to run, unless you build with `-SelfContained`

## Build

```powershell
.\build.ps1 # -> dist\Air75Reconnect.exe
.\build.ps1 -SelfContained # bundles the .NET runtime
```

## Configure

Settings are read in this order (first one set wins):

1. Command-line flags: `--name "Air75 V3-2"`, `--timeout 90`
2. Environment variables: `AIR75_DEVICE_NAME`, `AIR75_TIMEOUT_SECONDS`
3. A `.env` file next to the exe (see [.env.example](.env.example))
4. Defaults: `Air75 V3-1`, 60 seconds

The device name must match exactly what Windows shows in **Settings > Bluetooth & devices**. On the Air75 V3 the suffix is usually the Bluetooth slot (Fn+1/2/3).

## Use

1. Put the keyboard in pairing mode (for the Air75 V3: hold Fn+1, Fn+2 or Fn+3 for about 3 seconds).
2. Run `Air75Reconnect.exe` (double-click, or from a terminal for options):

```powershell
.\dist\Air75Reconnect.exe --name "Air75 V3-1" --timeout 60
```

Exit codes: `0` paired, `1` error, `2` keyboard not found, `3` pairing failed.

## Install

No installer needed. Copy `dist\Air75Reconnect.exe` anywhere, and optionally put a `.env` next to it:

```powershell
Copy-Item .env.example dist\.env # then edit the name/timeout
```

## License

[MIT](LICENSE)
