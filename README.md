# .github
Central organization configuration and reusable GitHub Actions for TRKS Collective.

- `.github/workflows/discord-notifications.yml` posts pushes to our Discord.
- `.github/workflows/discord-changelog.yml` posts new changelog entries and releases of our mods to the changelog channel. Releases also get their own message in the release channel, with the picture `docs/cover.webp` of the mod. It needs the secrets `DISCORD_CHANGELOG_WEBHOOK_URL_2` and `DISCORD_RELEASE_WEBHOOK_URL_3`, which each new mod has to be given in the settings of the organization. The script is in `changelog/`.
- `.github/workflows/discord-showcase.yml` posts small previews with pictures to the showcase channel. It needs the secret `DISCORD_SHOWCASE_WEBHOOK_URL_4`. How to write one is explained in [`showcase/`](showcase/README.md).
- `.github/workflows/trks-standard-check.yml` checks pull requests of our mods against the [TRKS standard](standard/README.md).
- `standard/` has the shared files of all TRKS mods.
- `.github/ISSUE_TEMPLATE/` has the form to ask for a language. It appears in every repository that has no forms of its own.
- [`TRANSLATING.md`](TRANSLATING.md) shows how to translate our mods, also in [German](TRANSLATING.de.md).
