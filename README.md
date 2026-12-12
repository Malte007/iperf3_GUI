# Iperf3Gui – iperf3 GUI for Windows, macOS and Linux

Measure network throughput without the command line. Iperf3Gui is a free, open-source graphical client for [iperf3](https://github.com/esnet/iperf). Enter a server, click **Start** and watch live bandwidth charts for TCP and UDP tests.

![Iperf3Gui main window with live throughput chart](docs/images/screenshot-light.png)

## Features

- **TCP and UDP tests** with duration, parallel streams, reverse mode (server sends) and bidirectional mode
- **Live throughput chart** for send and receive, plus TCP retransmits or UDP jitter and packet loss
- **History**: every run is saved, and you can overlay up to three earlier runs to compare them
- **Export** to CSV (Excel/LibreOffice), JSON or PNG
- **Clear error messages**, e.g. “server busy” with automatic retry
- **Light/dark theme** and **English/German**, switchable at any time

<details>
<summary>Dark theme</summary>

![Iperf3Gui in dark theme](docs/images/screenshot-dark.png)
</details>

## Requirements

1. **iperf3** on your computer (3.17 or later recommended; older versions work with limited features)
2. A reachable **iperf3 server**, e.g. a second machine on your network running `iperf3 -s`

| System | Install iperf3 |
|---|---|
| Windows | `choco install iperf3` or `scoop install iperf3` |
| macOS | `brew install iperf3` |
| Debian/Ubuntu | `sudo apt install iperf3` |
| Fedora | `sudo dnf install iperf3` |
| Arch | `sudo pacman -S iperf3` |

The app finds iperf3 automatically. If it lives somewhere else, you can select it on first start.

## Installation

Download the latest version from [Releases](../../releases/latest).

| System | File | How to |
|---|---|---|
| Windows | `…-win-x64-Setup.exe` | Run the installer. For a version without installation, unzip `…-portable.zip`. |
| macOS (Apple Silicon) | `…-osx-arm64.zip` | Unzip and move `Iperf3Gui.app` to Applications. |
| macOS (Intel) | `…-osx-x64.zip` | same as above |
| Linux | `…-linux-x64.zip` | Unzip and run `Iperf3Gui` in the folder. |

The builds include .NET, so nothing else needs to be installed.

**About security warnings:** the builds are not (always) code-signed.
- *Windows:* SmartScreen warns on first start. Click “More info”, then “Run anyway”.
- *macOS:* if the app does not open, right-click it and choose “Open”. Or run: `xattr -dr com.apple.quarantine /Applications/Iperf3Gui.app`
- *Linux:* if the file does not start: `chmod +x Iperf3Gui`

## Usage

1. Start `iperf3 -s` on the server.
2. Enter the server address in the app, e.g. `192.168.1.10`.
3. Choose TCP or UDP and the duration on the left, then click **Start**.
4. Use **History** to view older runs or tick them to compare. **Export ▾** saves the run currently shown.

## Stored data

Settings (`einstellungen.json`) and history (`verlauf.json`) are stored here:

| System | Folder |
|---|---|
| Windows | `%APPDATA%\Iperf3Gui` |
| macOS | `~/Library/Application Support/Iperf3Gui` |
| Linux | `~/.config/Iperf3Gui` |

No data is sent anywhere. The app only talks to the iperf3 server you enter.

## Build from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
dotnet run --project src/Iperf3Gui
dotnet test
```

Developer docs (German): [concept](docs/Konzept.md), [milestones](docs/Meilensteine.md), [builds and releases](packaging/README.md).

## License

[GPL-3.0](LICENSE)
