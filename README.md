# Iperf3Gui

Grafischer [iperf3](https://github.com/esnet/iperf)-Client für Linux, Windows und macOS, gebaut mit C#, .NET und Avalonia. Die Anwendung startet ein bereits installiertes `iperf3` im Client-Modus und zeigt die Messwerte live als Diagramm. Der Server läuft extern (`iperf3 -s`).

> **Status:** In Planung. Der Code entsteht schrittweise entlang der [Meilensteine](docs/Meilensteine.md).

## Funktionen (geplant)

- TCP- und UDP-Tests mit Dauer, parallelen Streams, Reverse und Bidirektional
- Live-Diagramm mit Durchsatz, bei UDP zusätzlich Jitter und Paketverlust
- Verlauf mit Überlagerung früherer Läufe, Export als CSV, JSON und PNG
- Hell/Dunkel (folgt dem System), Deutsch/Englisch, beides zur Laufzeit umschaltbar

## Voraussetzungen

- iperf3 ist installiert; empfohlen ab Version 3.17 (Live-Ausgabe über `--json-stream`)
- Ein erreichbarer iperf3-Server

## Bauen und Starten

Benötigt das [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
dotnet build
dotnet run --project src/Iperf3Gui
dotnet test
```

## Release erstellen

Builds laufen nur bei einem Tag-Push, nicht bei Pull Requests:

```bash
git tag v0.1.0-beta.1
git push origin v0.1.0-beta.1
```

Ein Tag mit Bindestrich (z. B. `-beta.1`) wird als Pre-Release veröffentlicht, sonst als normales Release. Der Workflow testet auf Linux, Windows und macOS, hängt die Pakete für `linux-x64`, `win-x64`, `osx-x64` und `osx-arm64` an das GitHub-Release und löscht danach alle Workflow-Artefakte.

## Projektstruktur

| Ordner | Inhalt |
| --- | --- |
| `src/Iperf3Gui.Core` | Modelle, Services und Parser ohne UI-Bezug |
| `src/Iperf3Gui` | Avalonia-App: Views, ViewModels, Styles |
| `tests/Iperf3Gui.Core.Tests` | Unit-Tests für Core |
| `tests/Iperf3Gui.Tests` | UI-Tests im Avalonia-Headless-Modus |

## Dokumentation

- [Konzept](docs/Konzept.md)
- [Meilensteine](docs/Meilensteine.md)

## Lizenz

[GPL-3.0](LICENSE)
