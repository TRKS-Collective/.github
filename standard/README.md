# TRKS-Standard

Hier liegt das Original von allem, was in jeder TRKS-Mod gleich ist. Der Ordner ist öffentlich, damit die Prüfung aus jeder Mod darauf zugreifen kann.

> **Umstieg auf TRKS Core:** Der gemeinsame Code liegt jetzt in [trks-core](https://github.com/TRKS-Collective/trks-core). Nennt eine Mod `trkscore` als Abhängigkeit, verlangt die Prüfung keine Kopien mehr, sondern die Anmeldung bei Core. `files/Shared`, `files/assets` und `files/lang` bleiben nur, bis alle Mods umgestellt sind. Änderungen am gemeinsamen Code gehören schon jetzt nach trks-core.

| Datei oder Ordner | Inhalt |
|---|---|
| `files/` | Die gemeinsamen Dateien. Die Mod heißt darin `TrksNewMod`, beim Übernehmen wird daraus der echte Name. |
| `files/lang/` | Gemeinsame Texte, die in den Sprachdateien jeder Mod stehen. |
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

Das ersetzt nur die gemeinsamen Dateien und Texte. Änderungen vorher sichern, danach in der Mod auf einem Branch committen.

## Den Standard ändern

1. Auf einem Branch die Dateien in `files/` ändern. Ändert sich die Ausgabe der Startmeldung, in `ConsoleReport.cs` auch `Revision` erhöhen.
2. `dotnet run --file TrksStandard.cs -- release` ausführen. Der Standard bekommt eine neue Nummer.
3. Pull Request öffnen und zusammenführen.
4. Danach `update` für jede Mod und für `trks-mod-template` ausführen.

Braucht eine Mod einen neuen Aufruf, zum Beispiel für ein neues Pflichtteil, kommt er zusätzlich in die Liste `Calls` in `TrksStandard.cs`. `update` ändert den eigenen Code einer Mod nicht.

## Eine Übersetzung aufnehmen

Übersetzer arbeiten nur in ihrer Mod, siehe [TRANSLATING.md](../TRANSLATING.md). Kommt eine Sprache zum ersten Mal dazu, zum Beispiel Russisch:

1. Pull Request der Mod prüfen und zusammenführen.
2. Aus der neuen `ru.json` die Texte, deren Schlüssel auch in `files/lang/en.json` stehen, nach `files/lang/ru.json` kopieren. Gibt es `assets/trks/lang/ru.json`, kommt sie nach `files/assets/trks/lang/`.
3. Wie oben: `release`, Pull Request, danach `update` für jede Mod. `update` ergänzt die Texte nur in Mods, die diese Sprache schon haben.

Bei der nächsten Mod sind die gemeinsamen Texte dann schon übersetzt.
