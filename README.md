# Known Host Manager

Known Host Manager ist eine Windows-App zur Verwaltung gespeicherter SSH-Hosteinträge. Sie liest eine OpenSSH-`known_hosts`-Datei, gruppiert die Ziele und zeigt deren Erreichbarkeit an. Einträge können gruppenweise entfernt werden.

## Installation

1. Lade `KnownHostManager-Setup-1.0.0-win-x64.exe` aus dem Bereich **Releases** dieses Repositorys herunter.
2. Starte das Setup und folge den angezeigten Schritten.
3. Optional kannst du im Setup eine Desktopverknüpfung aktivieren.
4. Starte **Known Host Manager** über das Startmenü oder die Desktopverknüpfung.

Das Setup enthält die benötigte .NET-Laufzeit. Eine separate .NET-Installation ist nicht erforderlich. Das Installationspaket ist für Windows x64 erstellt.

## Erste Schritte

Beim ersten Start verwendet die App standardmäßig die Datei `known_hosts` im `.ssh`-Unterordner des angemeldeten Windows-Nutzers:

```text
%USERPROFILE%\.ssh\known_hosts
```

Über **Durchsuchen …** kannst du eine andere `known_hosts`-Datei auswählen. Die Auswahl wird für den angemeldeten Nutzer gespeichert und bei späteren Starts wiederverwendet. Gespeichert wird der Pfad hier:

```text
%LOCALAPPDATA%\KnownHostManager\settings.json
```

Mit **Aktualisieren** liest die App die aktuell ausgewählte Datei erneut ein und prüft die Ziele neu.

## Ziele und Status

Wiederholte Einträge desselben Ziels werden in einer aufklappbaren Gruppe zusammengefasst. Klappe eine Gruppe auf, um die darin gespeicherten Fingerprint-Einträge und Schlüsseltypen anzusehen.

- **Grün – Erreichbar:** Der SSH-TCP-Port antwortet.
- **Rot – Nicht erreichbar:** DNS-Auflösung oder TCP-Verbindung ist fehlgeschlagen oder das Zeitlimit wurde überschritten.
- **Grau – Nicht prüfbar:** Gehashte Ziele und Hostmuster lassen sich nicht eindeutig als Netzwerkziel prüfen.

Die Statusanzeige prüft nur die Erreichbarkeit des TCP-Ports. Sie meldet nicht, ob eine SSH-Anmeldung erfolgreich wäre. Standardmäßig wird Port 22 geprüft; Einträge im Format `[hostname]:port` verwenden den angegebenen Port.

## Ziele löschen

Der Button **Löschen** entfernt nach einer Bestätigung alle Einträge für das Ziel aus der ausgewählten Datei. Weitere Ziele in derselben kommagetrennten Hostliste bleiben erhalten. Beim nächsten SSH-Aufruf kann OpenSSH den Host-Fingerprint erneut abfragen.

Wenn sich die Datei seit dem letzten Laden geändert hat, lädt die App den aktuellen Inhalt neu und bricht den Löschvorgang ab, damit keine externen Änderungen überschrieben werden. Zum Löschen sind Schreibrechte für die ausgewählte Datei erforderlich.

## Grenzen

- Gehashte Hostnamen können nicht in den ursprünglichen Hostnamen zurückverwandelt werden. Sie werden angezeigt, sind aber nicht auf Erreichbarkeit prüfbar.
- Die App führt keine SSH-Verbindung aus und speichert oder verwaltet keine Zugangsdaten.
- Unterstützt werden übliche einzeilige OpenSSH-`known_hosts`-Einträge.

## Autor

- **OpenAI Codex** — Hauptentwickler

## Zusammengefasster Projektprompt

```text
Entwickle eine schlichte Windows-App in VB.NET mit WPF zur Verwaltung einer OpenSSH-known_hosts-Datei. Verwende standardmäßig die Datei im .ssh-Unterordner des angemeldeten Windows-Nutzers und ermögliche die Auswahl einer anderen Datei. Speichere den gewählten Pfad nutzerbezogen und verwende ihn beim nächsten Start wieder.

Lies die gespeicherten Hosteinträge ein und gruppiere wiederholte Einträge desselben Ziels in aufklappbaren Gruppen. Zeige pro Ziel mit einem farbigen Statuspunkt an, ob der zugehörige SSH-TCP-Port erreichbar ist: Grün für erreichbar, Rot für nicht erreichbar und Grau für nicht prüfbare gehashte Hosts oder Hostmuster. Die Prüfung soll keine Anmeldung durchführen.

Ermögliche das Löschen eines Ziels mit Bestätigung. Dabei sollen sämtliche Einträge dieses Ziels aus der Datei entfernt werden, auch wenn sie in mehreren Zeilen stehen. Andere Ziele aus gemeinsam genutzten, kommagetrennten Hostlisten müssen erhalten bleiben. Erkenne zwischenzeitliche Änderungen der Datei und überschreibe sie nicht stillschweigend.

Die aktuelle Version enthält keine Funktion zum Verbinden per SSH. Gestalte die Oberfläche schlicht und deutschsprachig. Erstelle ein einfaches, mehrauflösendes App-Icon und liefere die Anwendung als Windows-x64-Setup aus, das ohne separat installierte .NET-Runtime gestartet werden kann.
```
