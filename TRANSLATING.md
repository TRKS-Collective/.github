# Translate a TRKS mod

**English** | [Deutsch](TRANSLATING.de.md)

Our mods come in English and German. Any other language of Vintage Story can be added, and you do not need to know how to code.

## Ask for a language

Open the repository of the mod on [GitHub](https://github.com/TRKS-Collective), click **Issues**, **New issue** and choose **Translation**. Without a GitHub account, ask on our [Discord](https://discord.gg/jAdVBVCfq).

## Translate it yourself

1. Tell us first, with the form above or on Discord. Then nobody does the same work twice.
2. In the repository of the mod, open `assets`, then the folder with the name of the mod, for example `trksguilds`, then `lang`. Copy `en.json`.
3. Name your copy after the language, see the [table](#file-names) below. For Russian it is `ru.json`.
4. Translate the text on the right side of each line. The name on the left stays as it is:

   ```json
   "home-go": "Welcome to \"{0}\".",
   ```

5. Send us the file. On GitHub, open the `lang` folder, click **Add file** and **Create new file**, and propose the change as a pull request. GitHub makes your own copy of the repository for that. You can also just send us the file on Discord.

You do not have to finish everything. Please leave out lines that you have not translated, the game shows those in English.

## What to look out for

- **Placeholders** like `{0}` are filled in by the game, for example with a name. Every one of them has to be in your text too, but you can move it to where it fits your language.
- **Commands** like `/guild home` stay in English. In lines that start with `syntax-`, words with `|` between them, like `on|off|test`, are part of the command and stay too.
- **Links and parts in angle brackets** like `<a href="...">` stay as they are. Only translate the text between them.
- **Quotes** inside a text need a backslash: `\"`. Every line except the last one ends with a comma.
- Save the file as UTF-8.
- If you used a machine translator, please tell us. Then we look for somebody who can check it.

GitHub checks the file name, the placeholders and the links in your pull request. Its messages are in German, just ask us if one is unclear.

## Try it in the game

1. Open the zip of the mod and put your file into the same `lang` folder next to `en.json`.
2. Restart the game, or the server if the mod runs there. Many texts come from the server, so it needs the changed zip too.
3. Choose your language in the settings of the game.

## File names

Vintage Story only loads files with exactly these names. `russian.json` or `ru-RU.json` would not work.

| Language | File |
|---|---|
| Arabic | `ar.json` |
| Belarusian | `be.json` |
| Chinese Simplified | `zh-cn.json` |
| Chinese Traditional | `zh-tw.json` |
| Czech | `cs.json` |
| Danish | `da.json` |
| Dutch | `nl.json` |
| Esperanto | `eo.json` |
| Finnish | `fi.json` |
| French | `fr.json` |
| Hungarian | `hu.json` |
| Icelandic | `is.json` |
| Italian | `it.json` |
| Japanese | `ja.json` |
| Korean | `ko.json` |
| Lithuanian | `lt.json` |
| Norwegian | `no.json` |
| Polish | `pl.json` |
| Portuguese | `pt-pt.json` |
| Portuguese (Brazil) | `pt-br.json` |
| Russian | `ru.json` |
| Serbian | `sr.json` |
| Slovak | `sk.json` |
| Spanish | `es-es.json` |
| Spanish, Latin America | `es-419.json` |
| Swedish | `sv-se.json` |
| Thai | `th.json` |
| Turkish | `tr.json` |
| Ukrainian | `uk.json` |
| Vietnamese | `vi.json` |

This is the list of Vintage Story 1.23.0-pre.5.

## Rights

Our mods have no open license, but you may copy the language files to translate them. When you send us a translation, you agree that we publish it with the TRKS mods and may change it later.
