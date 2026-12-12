# iperf3-GUI mit Avalonia: Konzept und Plan

Dec 12, 2026 · @Malte Hirte

## Ziel und Rahmen

Die Anwendung ist ein grafischer iperf3-Client für Linux, Windows und macOS, der ein bereits installiertes `iperf3` als Prozess startet und dessen Messwerte live als Diagramm zeigt. Der Server läuft extern und wird separat mit `iperf3 -s` betrieben.

| Bereich | Festlegung |
| --- | --- |
| Modus | Nur Client (`iperf3 -c`) |
| Plattformen | Linux, Windows, macOS |
| iperf3 | Wird nicht mitgeliefert; beim Start Prüfung auf Installation und Version, sonst Hinweis |
| Technik | C#, aktuelle .NET-Version, Avalonia, MVVM |
| Diagramme | LiveCharts2 |
| Theme | Hell und Dunkel, folgt standardmäßig dem System |
| Sprache | Deutsch, Umschalter auf Englisch, Wechsel zur Laufzeit ohne Neustart |
| Testoptionen | TCP/UDP, Dauer, Streams, Reverse, Bidirektional; erweitert: UDP-Bandbreite, Paketgröße, Port |
| Ergebnisse | Verlauf mit Überlagerung im Diagramm; Export als CSV, JSON und PNG |
| Bedienung | Ein Hauptbildschirm, keine verschachtelten Dialoge, Animationen dezent und funktional |

Nicht Teil des Projekts: ein lokaler Server-Modus, das Steuern des Servers per SSH und das Bündeln von iperf3.

**Lizenz:** Das Repository ist öffentlich. Private Nutzung soll erlaubt sein, der Quellcode muss offengelegt werden. Das passt zur GPL-3.0: Jeder darf die Anwendung nutzen und ändern, Weitergaben (auch geänderte) müssen den Quellcode unter derselben Lizenz enthalten. Die GPL-3.0 erlaubt auch kommerzielle Nutzung; wer privat nutzen, aber kommerziell ausschließen will, braucht eine Nicht-kommerziell-Lizenz, die dann nicht mehr als Open Source gilt. Die verwendeten Pakete (Avalonia, LiveCharts2, CommunityToolkit.Mvvm) stehen unter MIT-Lizenzen und sind mit der GPL-3.0 vereinbar; iperf3 wird nur als eigenes Programm aufgerufen. Das ist keine Rechtsberatung.

## Architektur und Technologie-Stack

Die Anwendung folgt MVVM mit klar getrennten Services; die UI kennt weder Prozesse noch Dateien, die Services kennen keine UI.

| Schicht | Bausteine | Aufgabe |
| --- | --- | --- |
| Views | `MainView`, `StartupOverlay`, `HistoryPanel`, `OptionsPanel` | Darstellung, Animationen, Bindings |
| ViewModels | `MainViewModel`, `TestConfigViewModel`, `LiveViewModel`, `HistoryViewModel` | Zustand und Befehle, keine Logik zu iperf3 |
| Services | `IperfLocator`, `IperfRunner`, `IperfParser`, `HistoryStore`, `ExportService`, `LocalizationService`, `ThemeService`, `SettingsService` | Alle Zugriffe auf Prozess, Dateien und Einstellungen |
| Modelle | `TestConfig`, `Messpunkt`, `TestErgebnis`, `IperfVersion` | Reine Daten, keine Abhängigkeiten |

| Paket | Zweck |
| --- | --- |
| Avalonia (mit Fluent-Theme) | UI, Theme-Variants Hell/Dunkel/System |
| CommunityToolkit.Mvvm | Observable-Properties, Commands, Messenger |
| LiveCharts2 (Avalonia/SkiaSharp) | Live-Liniendiagramm, Verlaufsvergleich |
| Microsoft.Extensions.DependencyInjection | Services und ViewModels verdrahten |
| `System.Text.Json` | Parser, Verlauf, Einstellungen |

Beim Start prüft `IperfLocator` das Programm. Danach läuft ein Test immer gleich ab: `LiveViewModel` startet den `IperfRunner`, dieser liest die Ausgabe zeilenweise, der `IperfParser` macht daraus `Messpunkt`-Objekte, und das ViewModel schreibt sie in die Diagramm-Serie und die Kennzahlen. Das Ergebnis geht am Ende in den `HistoryStore`.

## iperf3-Integration

Die Anwendung startet `iperf3` als Kindprozess, liest stdout zeilenweise und beendet den Prozess beim Abbruch. Live-Daten kommen über `--json-stream`; ältere Versionen fallen auf Text-Parsing zurück.

**Start-Check (`IperfLocator`)**

| Zustand | Erkennung | Verhalten |
| --- | --- | --- |
| Gefunden, Version passt | `iperf3 --version` liefert Version | Anwendung startet normal |
| Gefunden, Version älter | Version unter Schwelle | Warnhinweis; Funktionen ohne Support sind deaktiviert (z. B. Bidirektional) |
| Nicht gefunden | Weder im PATH noch im gespeicherten Pfad | Overlay mit Hinweis, Pfadauswahl und Installationshinweis je Betriebssystem |
| Pfad ungültig | Gespeicherter Pfad existiert nicht mehr | Wie «Nicht gefunden» |

Suchreihenfolge: gespeicherter Pfad aus den Einstellungen, dann PATH, dann bekannte Ordner (Windows: Programme und Scoop/Chocolatey; macOS: Homebrew unter `/opt/homebrew/bin`; Linux: `/usr/bin`, `/usr/local/bin`).

**Zuordnung der Optionen**

| Oberfläche | iperf3-Parameter | Hinweis |
| --- | --- | --- |
| Host, Port | `-c <host> -p <port>` | Port standardmäßig 5201 |
| Dauer | `-t <sek>` |  |
| Parallele Streams | `-P <n>` |  |
| UDP | `-u` | Aktiviert die UDP-Felder |
| Reverse | `-R` | Server sendet, Client empfängt |
| Bidirektional | `--bidir` | Braucht eine neuere iperf3-Version |
| UDP-Bandbreite | `-b <rate>` | Ohne Angabe begrenzt iperf3 UDP auf 1 Mbit/s, daher vorbelegt |
| Paketgröße | `-l <bytes>` | Unter «Erweitert» |
| Messintervall | `-i 1` | Fest 1 s, bestimmt die Diagramm-Auflösung |
| Live-Ausgabe | `--json-stream` | Fallback: `--forceflush` und Text-Parsing |

**Fehlerfälle:** Server nicht erreichbar, Server belegt (ein iperf3-Server bedient nur einen Test gleichzeitig), Zeitüberschreitung und Prozessabbruch werden als lesbare Meldung angezeigt. Bei «Server belegt» bietet die Oberfläche einen erneuten Versuch an.

**Annahme, vor Phase 3 prüfen:** `--json-stream` gibt es vermutlich erst ab iperf3 3.17, `--bidir` ab 3.7. Die tatsächliche Schwelle und das Ausgabeformat prüfe ich mit einem echten Lauf, bevor der Parser festgeschrieben wird.

## Oberfläche und Animationen

Die Oberfläche besteht aus einem Hauptbildschirm: oben das Ziel und der Startknopf, links die Testoptionen, in der Mitte das Live-Diagramm mit Kennzahlen, rechts der Verlauf mit Export.

```text
+--------------------------------------------------------------+
| Host [__________] Port [5201]   [ Start ]        DE|EN  Theme |
+----------------+------------------------------+--------------+
| Testoptionen   | Live-Diagramm                | Verlauf      |
| TCP/UDP, Dauer |                              | Läufe, Export|
| Streams, ...   | Kennzahlen                   |              |
| > Erweitert    |                              |              |
+----------------+------------------------------+--------------+
```

Bei UDP kommen Jitter und Paketverlust als weitere Kennzahlen hinzu, bei TCP die Retransmits. Der Bereich «Erweitert» klappt bei Bedarf auf; Dialoge außer dem Start-Hinweis gibt es nicht. Fehlt iperf3 oder ist die Version zu alt, legt sich beim Start ein Hinweis über den Bildschirm.

| Element | Animation |
| --- | --- |
| Start-Knopf | Farbe und Beschriftung wechseln weich zwischen Start und Stop; ein Fortschrittsring zeigt die Restdauer |
| Kennzahlen | Zahlen laufen zum neuen Wert, statt zu springen |
| Diagramm | Die Linie wächst mit; überlagerte Läufe blenden ein |
| Erweitert, Verlauf | Klappen mit kurzer Höhen- und Einblend-Animation auf |
| Sprach- und Themenwechsel | Kurze Überblendung statt hartem Umschalten |

## Theming und Sprache zur Laufzeit

Theme und Sprache lassen sich im laufenden Betrieb wechseln, ohne Neustart und ohne Neuaufbau der Fenster. Beide Einstellungen werden gespeichert.

**Theme**

| Auswahl | Verhalten |
| --- | --- |
| System (Standard) | Folgt dem Betriebssystem, auch bei Wechsel während der Laufzeit |
| Hell / Dunkel | Setzt `RequestedThemeVariant` fest |

Farben der Oberfläche kommen aus Theme-Ressourcen (Akzentfarbe, Flächen, Text). Die Diagrammfarben werden daraus abgeleitet und beim Themenwechsel neu gesetzt, damit Linien und Raster in beiden Varianten lesbar bleiben.

**Sprache**

Alle sichtbaren Texte stehen in Sprachdateien (`de.json`, `en.json`) und werden nie fest in XAML geschrieben. Der `LocalizationService` hält die aktive Sprache und löst bei einem Wechsel eine `PropertyChanged`-Meldung für den Indexer aus. Alle Bindings der Form `{Binding [Schlüssel]}` aktualisieren sich dadurch sofort. Für kurze XAML-Schreibweise kommt eine Markup-Extension hinzu.

| Entscheidung | Wahl | Grund |
| --- | --- | --- |
| Format der Sprachdateien | JSON, als Ressource eingebettet | Indexer-Bindings aktualisieren sich ohne Zusatzcode; `.resx` bindet nicht live |
| Platzhalter in Texten | Benannte Platzhalter, z. B. `{Dauer}` | Sprachunabhängige Reihenfolge |
| Zahlenformat | Immer aus der aktiven Sprache | Dezimaltrennzeichen und Einheiten passen zur Sprache |
| Fehlender Schlüssel | Fallback auf Deutsch, sonst der Schlüssel selbst | Fällt beim Testen sofort auf |
| Startsprache | Deutsch (Annahme) | Später optional: Systemsprache |

Der Umschalter DE/EN sitzt dauerhaft sichtbar in der Kopfzeile, das Theme-Menü daneben.

## Projektstruktur im Git-Repository

Die Logik liegt in einer Bibliothek ohne Avalonia-Bezug, damit Parser und Locator ohne Oberfläche testbar sind.

```text
Iperf3Gui/
  Iperf3Gui.sln
  src/
    Iperf3Gui.Core/          Modelle, Services, Parser (ohne UI)
    Iperf3Gui/               Avalonia-App: Views, ViewModels, Styles, Sprachdateien
  tests/
    Iperf3Gui.Core.Tests/    Parser- und Locator-Tests mit Beispielausgaben
  docs/
    Konzept.md               Dieses Konzept als Datei im Repository
  .gitignore
  README.md
  LICENSE
```

| Ordner | Inhalt |
| --- | --- |
| `Core/Models` | `TestConfig`, `Messpunkt`, `TestErgebnis`, `IperfVersion` |
| `Core/Services` | `IperfLocator`, `IperfRunner`, `IperfParser`, `HistoryStore`, `ExportService`, `SettingsService` |
| `App/ViewModels` | Hauptansicht, Konfiguration, Live-Anzeige, Verlauf |
| `App/Views` | Hauptansicht, Start-Overlay, Verlauf-Panel, Optionen-Panel |
| `App/Assets/Lang` | `de.json`, `en.json` |
| `App/Styles` | Farben, Schriften, Animationen, Theme-Ressourcen |

Das Projekt liegt direkt im Hauptverzeichnis des Repositories `Malte007/iperf3_GUI`.

## Umsetzungsplan

Die Umsetzung läuft in acht Phasen; jede endet mit einem prüfbaren Ergebnis, bevor die nächste beginnt.

Die Phasen mit Abnahmekriterium stehen in [Meilensteine.md](Meilensteine.md) und als GitHub-Meilensteine.

Phase 3 steht bewusst vor der Hauptansicht: Läuft das Live-Parsing mit einem echten Server, ist der Rest Oberflächenarbeit. Die Phasen 6 und 7 können bei Bedarf vertauscht werden.

## Annahmen, Risiken und offene Punkte

Das größte technische Risiko ist das Live-Parsing der iperf3-Ausgabe; es wird deshalb in Phase 3 vor der Oberfläche geklärt.

| Risiko oder Annahme | Auswirkung | Gegenmaßnahme |
| --- | --- | --- |
| `--json-stream` fehlt in älteren iperf3-Versionen (Annahme: erst ab 3.17) | Keine Live-Werte aus JSON | Versionscheck, Fallback auf Text-Parsing |
| LiveCharts2 und Avalonia-Version passen nicht zusammen (nicht geprüft) | Diagramme starten nicht | Kompatibilität in Phase 1 mit einem Testdiagramm prüfen |
| iperf3 ist unter Windows selten installiert | Nutzer scheitert am Start | Pfadauswahl im Hinweis, Installationshinweis je Betriebssystem |
| Server ist durch einen anderen Test belegt | Test bricht sofort ab | Eigene Meldung, Button für erneuten Versuch |
| Prozess läuft nach Programmende weiter | Verwaiste iperf3-Prozesse | Prozess beim Abbruch und beim Beenden der Anwendung sicher beenden |
| Unsignierte Builds unter macOS und Windows | Warnmeldungen des Betriebssystems | Im README erklären; Signierung später, falls gewünscht |
| Viele überlagerte Verlaufsläufe | Diagramm wird unübersichtlich | Begrenzung auf wenige gleichzeitig angezeigte Läufe |

**Offene Punkte**

- Name der Anwendung (bis dahin Arbeitstitel `Iperf3Gui`)
- Ob es später eine Option «Systemsprache» statt fester Startsprache Deutsch geben soll
- Bestätigung der Lizenz GPL-3.0 (Vorschlag, siehe Ziel und Rahmen)
