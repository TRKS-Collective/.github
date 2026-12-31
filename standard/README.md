# TRKS-Standard

Hier liegt das Original von allem, was in jeder TRKS-Mod gleich ist. Der Ordner ist öffentlich, damit die Prüfung aus jeder Mod darauf zugreifen kann.

Der gemeinsame Code und seine Texte liegen in [trks-core](https://github.com/TRKS-Collective/trks-core). Die Prüfung verlangt von jeder Mod die Abhängigkeit `trkscore` und die Anmeldung bei Core.

| Datei oder Ordner | Inhalt |
|---|---|
| `files/` | Die gemeinsamen Dateien: `AGENTS.md`, `CLAUDE.md` und die Workflows. |
| `history.json` | Prüfsummen aller Versionen des Standards. So erkennt die Prüfung, ob eine Datei nur veraltet ist oder von Hand geändert wurde. |
| `TrksStandard.cs` | Das Werkzeug zum Prüfen und Aktualisieren. |

Alle Befehle laufen in diesem Ordner und brauchen das .NET 10 SDK.

## Eine Mod prüfen

```
dotnet run --file TrksStandard.cs -- check ../../trks-stacks
```

Sprachen außer Deutsch und Englisch sind Übersetzungen. Fehlende Texte sind dort nur ein Hinweis. Ein Fehler sind ein Dateiname, den das Spiel nicht kennt, kaputte Platzhalter wie `{0}` und Links, die im Englischen nicht stehen.

GitHub macht dasselbe bei jedem Pull Request. Fehlt etwas oder wurde eine gemeinsame Datei nur in dieser Mod geändert, schlägt die Prüfung fehl. Ist eine Datei nur veraltet, gibt es einen Hinweis, damit eine Änderung am Standard keine laufende Arbeit blockiert.

Passt eine Mod schon zu einem neuen Standard, der hier noch in einem offenen Pull Request wartet, gibt es ebenfalls nur einen Hinweis mit dem Link dorthin. Öffne deshalb zuerst den Pull Request für den Standard, dann die für die Mods, und führe sie in derselben Reihenfolge zusammen.

Die Prüfung liest nur Dateien. Sie baut die Mod nicht und ersetzt keinen Test im Spiel.

## Eine Mod auf den aktuellen Stand bringen

```
dotnet run --file TrksStandard.cs -- update ../../trks-stacks
```

Das ersetzt nur die gemeinsamen Dateien. Änderungen vorher sichern, danach in der Mod auf einem Branch committen.

## Den Standard ändern

1. Auf einem Branch die Dateien in `files/` ändern.
2. `dotnet run --file TrksStandard.cs -- release` ausführen. Der Standard bekommt eine neue Nummer.
3. Pull Request öffnen und zusammenführen.
4. Danach `update` für jede Mod und für `trks-mod-template` ausführen.

Braucht eine Mod einen neuen Aufruf, zum Beispiel für ein neues Pflichtteil, kommt er zusätzlich in die Liste `Calls` in `TrksStandard.cs`. `update` ändert den eigenen Code einer Mod nicht.

## Eine Übersetzung aufnehmen

Übersetzer arbeiten nur in ihrer Mod, siehe [TRANSLATING.md](../TRANSLATING.md). Pull Request prüfen und zusammenführen, mehr ist nicht nötig. Die gemeinsamen Texte stehen nur in TRKS Core und werden dort einmal übersetzt.
