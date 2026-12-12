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

## Dokumentation

- [Konzept](docs/Konzept.md)
- [Meilensteine](docs/Meilensteine.md)

## Lizenz

[GPL-3.0](LICENSE)
