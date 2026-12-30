# Eine TRKS-Mod übersetzen

[English](TRANSLATING.md) | **Deutsch**

Unsere Mods gibt es auf Deutsch und Englisch. Jede andere Sprache von Vintage Story kann dazukommen, und du musst dafür nicht programmieren können.

## Eine Sprache anfragen

Öffne das Repository der Mod auf [GitHub](https://github.com/TRKS-Collective), klick auf **Issues**, **New issue** und wähle **Translation**. Ohne GitHub-Konto frag auf unserem [Discord](https://discord.gg/jAdVBVCfq).

## Selbst übersetzen

1. Sag uns vorher Bescheid, mit dem Formular oder auf Discord. So macht niemand dieselbe Arbeit doppelt.
2. Öffne im Repository der Mod `assets`, dann den Ordner mit dem Namen der Mod, zum Beispiel `trksguilds`, dann `lang`. Kopiere `en.json`.
3. Benenne deine Kopie nach der Sprache, siehe [Tabelle](#dateinamen) unten. Für Russisch ist das `ru.json`.
4. Übersetze in jeder Zeile den Text auf der rechten Seite. Der Name links bleibt, wie er ist:

   ```json
   "home-go": "Welcome to \"{0}\".",
   ```

5. Schick uns die Datei. Auf GitHub öffnest du den Ordner `lang`, klickst auf **Add file** und **Create new file** und schlägst die Änderung als Pull Request vor. GitHub legt dafür eine eigene Kopie des Repositorys für dich an. Du kannst uns die Datei auch einfach auf Discord schicken.

Du musst nicht alles schaffen. Lass Zeilen weg, die du nicht übersetzt hast, das Spiel zeigt sie dann auf Englisch.

## Worauf du achten musst

- **Platzhalter** wie `{0}` füllt das Spiel aus, zum Beispiel mit einem Namen. Jeder davon muss auch in deinem Text stehen, aber du darfst ihn dorthin setzen, wo er in deiner Sprache passt.
- **Befehle** wie `/guild home` bleiben englisch. In Zeilen, die mit `syntax-` anfangen, gehören Wörter mit `|` dazwischen, wie `on|off|test`, zum Befehl und bleiben auch.
- **Links und Teile in spitzen Klammern** wie `<a href="...">` bleiben, wie sie sind. Übersetze nur den Text dazwischen.
- **Anführungszeichen** im Text brauchen einen Backslash davor: `\"`. Jede Zeile außer der letzten endet mit einem Komma.
- Speichere die Datei als UTF-8.
- Hast du maschinell übersetzt, sag uns das bitte. Dann suchen wir jemanden, der drüberschaut.

GitHub prüft in deinem Pull Request den Dateinamen, die Platzhalter und die Links.

## Im Spiel ausprobieren

1. Öffne die Zip der Mod und leg deine Datei in denselben Ordner `lang` neben `en.json`.
2. Starte das Spiel neu, oder den Server, wenn die Mod dort läuft. Viele Texte kommen vom Server, deshalb braucht auch er die geänderte Zip.
3. Wähle deine Sprache in den Einstellungen des Spiels.

## Dateinamen

Vintage Story lädt nur Dateien mit genau diesen Namen. `russian.json` oder `ru-RU.json` funktionieren nicht.

| Sprache | Datei |
|---|---|
| Arabisch | `ar.json` |
| Belarussisch | `be.json` |
| Chinesisch (traditionell) | `zh-tw.json` |
| Chinesisch (vereinfacht) | `zh-cn.json` |
| Dänisch | `da.json` |
| Esperanto | `eo.json` |
| Finnisch | `fi.json` |
| Französisch | `fr.json` |
| Isländisch | `is.json` |
| Italienisch | `it.json` |
| Japanisch | `ja.json` |
| Koreanisch | `ko.json` |
| Litauisch | `lt.json` |
| Niederländisch | `nl.json` |
| Norwegisch | `no.json` |
| Polnisch | `pl.json` |
| Portugiesisch | `pt-pt.json` |
| Portugiesisch (Brasilien) | `pt-br.json` |
| Russisch | `ru.json` |
| Schwedisch | `sv-se.json` |
| Serbisch | `sr.json` |
| Slowakisch | `sk.json` |
| Spanisch | `es-es.json` |
| Spanisch (Lateinamerika) | `es-419.json` |
| Thailändisch | `th.json` |
| Tschechisch | `cs.json` |
| Türkisch | `tr.json` |
| Ukrainisch | `uk.json` |
| Ungarisch | `hu.json` |
| Vietnamesisch | `vi.json` |

Das ist die Liste von Vintage Story 1.23.0-pre.5.

## Rechte

Unsere Mods haben keine offene Lizenz, aber die Sprachdateien darfst du zum Übersetzen kopieren. Schickst du uns eine Übersetzung, bist du einverstanden, dass wir sie mit den TRKS-Mods veröffentlichen und später ändern dürfen.
