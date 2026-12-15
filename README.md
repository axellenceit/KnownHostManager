# Known Host Manager

VB.NET-WPF-Anwendung für Windows, um gespeicherte SSH-Ziele aus einer OpenSSH-`known_hosts`-Datei anzuzeigen, ihre TCP-Erreichbarkeit zu prüfen und gespeicherte Hostschlüssel zu entfernen.

## Funktionen

- Liest standardmäßig `%USERPROFILE%\.ssh\known_hosts` des angemeldeten Windows-Nutzers.
- Ermöglicht über **Durchsuchen …** die Auswahl einer anderen `known_hosts`-Datei.
- Speichert den gewählten Pfad pro Windows-Nutzer und verwendet ihn bei späteren Starts wieder.
- Gruppiert wiederholte Einträge desselben Ziels in aufklappbaren Gruppen.
- Prüft pro Ziel asynchron, ob der passende TCP-Port erreichbar ist.
- Löscht auf Wunsch alle Einträge für ein Ziel. Weitere Ziele in einer kommagetrennten Hostliste bleiben erhalten.
- Verwendet ein mehrauflösendes Icon mit ICO-Bildern von 16 bis 256 Pixeln.

## Technische Architektur

Die App ist eine native WPF-Desktopanwendung. Die Oberfläche wird in XAML beschrieben; Ereignisse, Dateizugriff und Statusprüfungen sind in VB.NET implementiert.

| Datei | Zweck |
| --- | --- |
| `Application.xaml` | WPF-Anwendungsdefinition, globale Farben und Button-Stil |
| `Application.xaml.vb` | VB.NET-Teilklasse der WPF-Anwendung |
| `MainWindow.xaml` | Fensterlayout, Gruppendarstellung und Steuerelemente |
| `MainWindow.xaml.vb` | Laden, Parsen, Gruppieren, Statusprüfung, Pfadauswahl und Löschen |
| `KnownHostManager.vbproj` | .NET-Ziel, WPF-, Laufzeit- und Icon-Konfiguration |
| `Assets/KnownHostManager.svg` | Skalierbare Quelldatei des App-Icons |
| `Assets/KnownHostManager.ico` | Mehrgrößen-Icon für Fenster, EXE und Setup |
| `Assets/GenerateIcon.ps1` | Erzeugt das ICO und eine PNG-Vorschau aus Vektorformen |
| `installer/KnownHostManager.iss` | Inno-Setup-Skript für den Windows-Installer |

### Laden und Parsen von `known_hosts`

Beim Start und bei **Aktualisieren** wird die ausgewählte Datei asynchron mit `File.ReadAllLinesAsync` gelesen. Leerzeilen und Kommentarzeilen werden übersprungen. Der Parser unterstützt den üblichen Aufbau aus optionalem Marker, Hostfeld, Schlüsseltyp und Schlüsseldaten. Das Hostfeld darf mehrere, durch Kommas getrennte Ziele enthalten.

Jedes erkannte Host-Token wird zunächst als `HostEntry` mit Zeilenindex, Originalzeile und Schlüsseltyp gespeichert. Die Einträge werden danach in `HostGroup`-Objekte zusammengefasst. Schreibweisen normaler Hostnamen werden beim Gruppieren ohne Beachtung der Groß-/Kleinschreibung verglichen. Gehashte Hostnamen werden exakt verglichen, da ihr Text selbst der gespeicherte Identifikator ist.

Die XAML-`ItemsControl` zeigt eine Gruppe pro Ziel. Ein WPF-`Expander` blendet die zugehörigen Schlüsseltypen und Fingerprint-Metadaten ein oder aus. Die Liste zeigt keine privaten Schlüssel; `known_hosts` enthält die öffentlichen Hostschlüssel, denen SSH zuvor begegnet ist.

### Pfadauswahl und Speicherung

Der Standardpfad wird zur Laufzeit aus `Environment.SpecialFolder.UserProfile` ermittelt und um `.ssh\known_hosts` ergänzt. Dadurch hängt er vom tatsächlich angemeldeten Nutzer ab und ist nicht fest an einen Benutzernamen gebunden.

Die Dateiauswahl verwendet `Microsoft.Win32.OpenFileDialog`. Nach einer Auswahl aktualisiert die App den aktiven Pfad und schreibt ihn als JSON-String nach:

```text
%LOCALAPPDATA%\KnownHostManager\settings.json
```

Beim nächsten Start wird dieser Pfad zuerst geladen. Falls die Einstellungsdatei fehlt oder nicht gelesen werden kann, verwendet die App den Standardpfad aus dem Nutzerprofil. Kann der Pfad wegen fehlender Berechtigungen nicht gespeichert werden, wird die gewählte Datei für die aktuelle Sitzung weiterhin verwendet und die App zeigt einen Hinweis.

### Erreichbarkeitsprüfung

Pro Zielgruppe wird genau eine asynchrone TCP-Verbindung aufgebaut. Standardmäßig wird Port 22 geprüft. Ein Eintrag im OpenSSH-Format `[hostname]:port` verwendet den angegebenen Port. Die Verbindung hat ein Zeitlimit von zwei Sekunden.

- Grün (**Erreichbar**): Der TCP-Verbindungsaufbau war erfolgreich.
- Rot (**Nicht erreichbar**): DNS-Auflösung, Verbindungsaufbau oder Zeitlimit ist fehlgeschlagen.
- Grau (**Nicht prüfbar**): Gehashte Hosts und Hostmuster lassen sich aus dem gespeicherten Token nicht in ein eindeutiges Netzwerkziel umwandeln.

Die Prüfung testet nur die Erreichbarkeit des TCP-Ports. Sie führt keine SSH-Anmeldung aus und validiert keine Zugangsdaten.

### Löschen und Schutz vor Änderungen

Der Löschbutton befindet sich auf Gruppenebene. Nach der Bestätigung entfernt die App alle Host-Tokens, die zum ausgewählten Ziel passen, über sämtliche Zeilen der aktuell geladenen Datei hinweg. Enthält eine Zeile weitere Ziele, wird nur das ausgewählte Token aus der kommagetrennten Hostliste entfernt; die übrigen Ziele und deren Schlüssel bleiben erhalten. Zeilen ohne verbleibende Ziele werden gelöscht.

Vor dem Schreiben vergleicht die App den aktuellen Dateiinhalt mit dem beim Laden gespeicherten Snapshot. Hat sich die Datei inzwischen extern geändert, bricht sie ab, lädt den neuen Stand und überschreibt die Änderung nicht. Die aktualisierte Datei wird zunächst in eine temporäre Datei geschrieben und anschließend an die Stelle der Originaldatei verschoben.

## Build und Veröffentlichung

### Voraussetzungen zum Entwickeln

- Windows 10 oder Windows 11
- .NET 11 SDK mit Visual-Basic-Unterstützung
- Für den Installer: Inno Setup 6

### App starten

```powershell
dotnet run --project .\KnownHostManager.vbproj
```

### Selbstenthaltende App veröffentlichen

```powershell
dotnet publish .\KnownHostManager.vbproj -c Release
```

Die Konfiguration veröffentlicht für `win-x64` mit `SelfContained=true`. Der vollständige Inhalt von `artifacts\publish` wird benötigt; die EXE allein ist keine portable Einzeldatei. Die Laufzeit und WPF-Abhängigkeiten sind im Veröffentlichungsordner enthalten, sodass auf dem Ziel-PC keine .NET-Runtime installiert werden muss.

Die App wird absichtlich nicht als WPF-Einzeldatei gebündelt. Mit dem verwendeten .NET-11-SDK führte diese Veröffentlichung beim WPF-Start zu einer `BadImageFormatException` für `DirectWriteForwarder.dll`. Die separaten Laufzeitdateien vermeiden diesen Fehler.

### Setup erstellen

Nach erfolgreichem `dotnet publish`:

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" .\installer\KnownHostManager.iss
```

Der Installer wird nach `artifacts\installer` geschrieben. Er installiert die Dateien aus dem gesamten Veröffentlichungsordner nach `{autopf}\Known Host Manager` und erstellt eine Programmverknüpfung. Eine Desktop-Verknüpfung kann im Setup optional ausgewählt werden.

### Icon neu erzeugen

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Assets\GenerateIcon.ps1
```

Das Skript rendert die Vektorformen in mehreren Auflösungen und speichert sie gemeinsam in `Assets\KnownHostManager.ico`. Die SVG-Datei bleibt die bearbeitbare Designvorlage.

## Bekannte Grenzen

- Unterstützt werden die üblichen einzeiligen `known_hosts`-Einträge. Zeilen, die nicht mindestens Hostfeld und Schlüsseltyp enthalten, werden übersprungen.
- Der TCP-Status ist eine Netzwerkerreichbarkeit, keine Aussage über erfolgreiche Authentifizierung.
- Für gehashte Ziele ist der echte Hostname aus `known_hosts` nicht rekonstruierbar; die App zeigt den Hash und markiert den Status als nicht prüfbar.
- Schreibrechte für die ausgewählte Datei sind erforderlich, wenn Einträge gelöscht werden sollen.
