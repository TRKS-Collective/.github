# Showcase

Kleine Einblicke aus der Entwicklung für den Kanal #showcase auf unserem Discord. Ein Beitrag ist eine Datei im Ordner `showcase` der Mod, um die es geht. Sobald sie auf `main` liegt, erscheint sie von selbst auf Discord. Der Ordner zeigt damit auch, was wir schon gezeigt haben.

## Ein neuer Beitrag

1. In der Mod einen Branch anlegen und nachsehen, was im Ordner `showcase` schon gezeigt wurde.
2. Den Text als `showcase/JJJJ-MM-TT-thema.md` schreiben, die Bilder daneben legen:

   ```
   # 🐺 From the devlog: The title

   A few short paragraphs in English.

   -# 🧪 Still in testing, you cannot download it yet.

   ![What the picture shows](2027-01-02-thema.webp)
   ```

   Die Bilder erscheinen dort, wo sie im Text stehen. Mehrere direkt hintereinander zeigt Discord als Galerie. Erlaubt sind eins bis zehn, zusammen höchstens 9 MB. Nur echte Aufnahmen aus dem Spiel, oder Entwürfe, wenn der Text sie so nennt. Der Text sagt ehrlich, ob man die Funktion schon herunterladen kann.
3. Fehlt in der Mod noch `.github/workflows/showcase.yml`, die Datei [`showcase.yml`](showcase.yml) aus diesem Ordner dorthin kopieren.
4. Nach dem Commit prüfen, ohne etwas zu senden:

   ```
   python3 showcase/discord_showcase.py ../trks-companions --since origin/main --dry-run
   ```

5. Pull Request öffnen und Alex die Vorschau zeigen. **Mit dem Zusammenführen wird der Beitrag gepostet.**

Nur neue Dateien werden gepostet. Wer einen alten Beitrag ändert, muss ihn auf Discord von Hand ändern. Hat Discord einen Beitrag nicht angenommen, kann man den Lauf unter „Actions“ noch einmal starten. War er schon angekommen, steht er danach doppelt da.

Der Webhook liegt als `DISCORD_SHOWCASE_WEBHOOK_URL_4` in den Einstellungen der Organisation. Eine neue Mod muss dort freigegeben werden.
