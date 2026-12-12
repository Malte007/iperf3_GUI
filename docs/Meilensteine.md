# Meilensteine

Jeder Meilenstein endet mit einem prüfbaren Ergebnis (Abnahmekriterium), bevor der nächste beginnt. Die Meilensteine sind im Repository als [GitHub-Meilensteine](https://github.com/Malte007/iperf3_GUI/milestones) angelegt; zu jedem gibt es ein Issue mit der Aufgabenliste.

| # | Meilenstein | Inhalt | Abnahmekriterium |
| --- | --- | --- | --- |
| M1 | Grundgerüst | Solution mit `Iperf3Gui.Core`, `Iperf3Gui` und `Iperf3Gui.Core.Tests`; DI, Fluent-Theme, leeres Hauptfenster; Testdiagramm mit LiveCharts2 | App startet unter Linux, Windows und macOS und zeigt ein Testdiagramm; `dotnet test` läuft grün |
| M2 | iperf3-Erkennung | `IperfLocator` mit Suchreihenfolge (Einstellungen, PATH, bekannte Ordner), `IperfVersion`, `SettingsService`, Start-Overlay | Alle vier Zustände (passt, zu alt, fehlt, Pfad ungültig) werden erkannt und angezeigt; Locator-Tests grün |
| M3 | Live-Parsing | `IperfRunner` (Prozess starten, zeilenweise lesen, sauber beenden), `IperfParser` für `--json-stream` und Text-Fallback, Fehlerfälle | Ein Lauf gegen einen echten Server liefert jede Sekunde einen `Messpunkt`; Parser-Tests mit echten Beispielausgaben grün |
| M4 | Hauptansicht | Options-Panel (TCP/UDP, Dauer, Streams, Reverse, Bidirektional, Erweitert), Live-Diagramm, Kennzahlen, Start/Stop | Kompletter Test über die Oberfläche: Start, Live-Kurve, Abbruch ohne verwaisten Prozess |
| M5 | Fehlerbehandlung | Lesbare Meldungen für «nicht erreichbar», «Server belegt» (mit erneutem Versuch), Zeitüberschreitung, Abbruch; Prozess-Aufräumen beim Beenden | Jeder Fehlerfall ist reproduzierbar und zeigt die richtige Meldung |
| M6 | Verlauf und Export | `HistoryStore`, Verlauf-Panel, Überlagerung im Diagramm (begrenzte Anzahl), Export als CSV, JSON und PNG | Läufe überstehen einen Neustart; drei Läufe lassen sich überlagern; alle drei Exportformate öffnen sich korrekt |
| M7 | Theme und Sprache | `ThemeService` (System, Hell, Dunkel), `LocalizationService` mit `de.json`/`en.json`, Markup-Extension, Diagrammfarben je Theme | Wechsel von Sprache und Theme zur Laufzeit ohne Neustart; keine festen Texte in XAML |
| M8 | Feinschliff und Release | Dezente Animationen, README mit Installationshinweisen je Betriebssystem, Release-Builds für Linux, Windows und macOS | Release-Builds für alle drei Plattformen starten auf einem frischen System mit installiertem iperf3 |

M6 und M7 können bei Bedarf getauscht werden.

**Geprüfte Versionsschwellen** (laut [iperf3 RELNOTES](https://github.com/esnet/iperf/blob/master/RELNOTES.md), Stand Dezember 2026, aktuell 3.22.1): `--json-stream` gibt es ab iperf3 3.17, `--bidir` ab 3.7.
