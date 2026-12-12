# Iperf3Gui

Netzwerk-Durchsatz messen, ohne Kommandozeile. Iperf3Gui ist eine grafische Oberfläche für [iperf3](https://github.com/esnet/iperf) unter Windows, macOS und Linux. Du gibst den Server ein, klickst auf **Start** und siehst die Messwerte live im Diagramm.

![Hauptansicht hell](docs/bilder/hauptansicht-hell.png)

## Was die App kann

- **TCP und UDP** testen, mit Dauer, parallelen Streams, Reverse (Server sendet) und Bidirektional
- **Live-Diagramm** mit Senden und Empfangen, dazu Retransmits bzw. Jitter und Paketverlust
- **Verlauf**: Jeder Lauf wird gespeichert, bis zu drei frühere Läufe lassen sich zum Vergleich einblenden
- **Export** als CSV (für Excel/LibreOffice), JSON oder PNG
- **Klare Fehlermeldungen**, z. B. „Server belegt“ mit automatischem neuem Versuch
- **Hell/Dunkel** und **Deutsch/Englisch**, jederzeit umschaltbar

<details>
<summary>Dunkles Design</summary>

![Hauptansicht dunkel](docs/bilder/hauptansicht-dunkel.png)
</details>

## Voraussetzungen

1. **iperf3** auf deinem Rechner (empfohlen ab Version 3.17, ältere Versionen laufen mit Einschränkungen)
2. Ein erreichbarer **iperf3-Server**, z. B. ein zweiter Rechner im Netz, auf dem `iperf3 -s` läuft

| System | iperf3 installieren |
|---|---|
| Windows | `choco install iperf3` oder `scoop install iperf3` |
| macOS | `brew install iperf3` |
| Debian/Ubuntu | `sudo apt install iperf3` |
| Fedora | `sudo dnf install iperf3` |
| Arch | `sudo pacman -S iperf3` |

Die App findet iperf3 automatisch. Liegt es an einem anderen Ort, kannst du es beim ersten Start auswählen.

## Installation

Die Dateien gibt es unter [Releases](../../releases/latest).

| System | Datei | So geht's |
|---|---|---|
| Windows | `…-win-x64-Setup.exe` | Setup starten. Für eine Version ohne Installation das `…-portable.zip` entpacken. |
| macOS (Apple Silicon) | `…-osx-arm64.zip` | Entpacken und `Iperf3Gui.app` in den Programme-Ordner ziehen. |
| macOS (Intel) | `…-osx-x64.zip` | wie oben |
| Linux | `…-linux-x64.zip` | Entpacken und `Iperf3Gui` im Ordner starten. |

Die Builds bringen .NET bereits mit, du musst nichts weiter installieren.

**Hinweis zu Warnungen:** Die Builds sind nicht (oder nicht immer) signiert.
- *Windows:* SmartScreen warnt beim ersten Start. Klicke auf „Weitere Informationen“ und dann auf „Trotzdem ausführen“.
- *macOS:* Wenn die App nicht startet, klicke sie mit Rechtsklick an und wähle „Öffnen“. Alternativ im Terminal: `xattr -dr com.apple.quarantine /Applications/Iperf3Gui.app`
- *Linux:* Wenn sich die Datei nicht starten lässt: `chmod +x Iperf3Gui`

## So geht's

1. Auf dem Server `iperf3 -s` starten.
2. In der App die Adresse des Servers eintragen, z. B. `192.168.1.10`.
3. Links TCP oder UDP und die Dauer wählen und auf **Start** klicken.
4. Unter **Verlauf** ältere Läufe ansehen oder per Häkchen vergleichen. Mit **Export ▾** speicherst du den angezeigten Lauf.

## Gespeicherte Daten

Einstellungen (`einstellungen.json`) und Verlauf (`verlauf.json`) liegen hier:

| System | Ordner |
|---|---|
| Windows | `%APPDATA%\Iperf3Gui` |
| macOS | `~/Library/Application Support/Iperf3Gui` |
| Linux | `~/.config/Iperf3Gui` |

Daten werden nirgendwohin gesendet. Die App spricht nur mit dem iperf3-Server, den du einträgst.

## Selbst bauen

Dafür brauchst du das [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
dotnet run --project src/Iperf3Gui
dotnet test
```

Weitere Infos für Entwickler: [Konzept](docs/Konzept.md), [Meilensteine](docs/Meilensteine.md), [Builds und Releases](packaging/README.md).

## Lizenz

[GPL-3.0](LICENSE)
