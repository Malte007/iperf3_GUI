# Builds und Releases über GitHub Actions

`.github/workflows/release.yml` baut die App nur, wenn ein Tag gepusht wird. Pull Requests und normale Pushes lösen keinen Build aus.

| Tag (Beispiel) | Ergebnis | Release-Dateien |
|---|---|---|
| `v0.1.0` | Release | Windows-Setup, Windows-ZIP (portabel), macOS-ZIPs (Intel + Apple Silicon), Linux-ZIP |
| `v0.2.0-beta` | Vorabversion (alles mit Bindestrich) | wie oben |

## Release erstellen

```bash
git tag v0.1.0
git push origin v0.1.0
```

Ablauf: Der Workflow legt zuerst einen Release-Entwurf an, jede Plattform testet, baut und lädt ihre Dateien direkt in den Entwurf hoch, danach wird er veröffentlicht. Auf GitHub entstehen dabei keine Actions-Artefakte. Zum Schluss löscht der Workflow alle Artefakte dieses und älterer Läufe, damit das Speicherkontingent frei bleibt.

Ohne Tag (von Hand unter **Actions → Run workflow**) wird nur gebaut, die Dateien liegen dann 3 Tage als „Artifacts“ am Lauf.

## Gitea

Derselbe Workflow läuft auch auf Gitea (Gitea Actions). Das Release legt er dort über die Gitea-API an statt mit `gh`.
Hat ein Server für eine Plattform keinen Runner, unter **Einstellungen → Actions → Variablen** die Variable `SKIP_TARGETS` setzen, z. B. `win-x64` (mehrere mit Komma: `win-x64,linux-x64`). Mögliche Werte: `win-x64`, `osx-x64`, `osx-arm64`, `linux-x64`. Ohne Variable wird alles gebaut.

Windows-Runner im Host-Modus (act_runner als Dienst):
- Auf Gitea nutzt der Workflow `actions/checkout@v4` statt `@v7`, weil `@v7` dort den Zugangs-Token verliert („could not read Username“). Auf GitHub bleibt `@v7`.
- `C:\Program Files\Git\bin` muss im System-PATH vor `C:\Windows\System32` stehen (sonst findet `shell: bash` die WSL-Bash), danach den Runner-Dienst neu starten.
- Fehlt `7z`, packt der Workflow die Portable-ZIP mit PowerShell (`Compress-Archive`).

## Windows-Setup

`packaging/windows/Iperf3Gui.iss` (Inno Setup). Die feste **AppId** erkennt eine vorhandene Installation: Das neue Setup schlägt denselben Ordner vor, schließt die laufende App und ersetzt die alte Version. Die AppId daher nie ändern. Installation geht ohne Adminrechte (nur für den Benutzer) oder mit Adminrechten für alle Benutzer.

Das Setup ist nicht signiert, Windows SmartScreen warnt deshalb beim ersten Start („Weitere Informationen → Trotzdem ausführen“).

## Secrets (Repository → Settings → Secrets and variables → Actions)

Fehlt ein Secret, läuft der Build trotzdem durch und meldet eine Warnung.

### macOS (Signieren + Notarisieren)

Benötigt ein Zertifikat vom Typ **Developer ID Application** (nicht „Apple Distribution“, das ist nur für den App Store).

| Secret | Inhalt |
|---|---|
| `MACOS_CERTIFICATE_P12` | Zertifikat mit privatem Schlüssel als .p12, Base64-kodiert |
| `MACOS_CERTIFICATE_PASSWORD` | Passwort der .p12-Datei |
| `APPLE_ID` | Apple-ID (E-Mail) des Entwicklerkontos |
| `APPLE_TEAM_ID` | Team-ID (10 Zeichen) |
| `APPLE_APP_PASSWORD` | App-spezifisches Passwort von appleid.apple.com |

Ohne Zertifikat wird ad-hoc signiert: Die App startet dann erst nach Rechtsklick → Öffnen (oder `xattr -cr Iperf3Gui.app`).
