"""Posts the changelog of a TRKS mod to Discord. Called by .github/workflows/discord-changelog.yml.

    python3 discord_changelog.py <folder of the mod>             posts to DISCORD_CHANGELOG_WEBHOOK_URL
    python3 discord_changelog.py <folder of the mod> --dry-run   only prints the messages

Only text from CHANGELOG.md is posted, never commit titles or the text of a GitHub release.
- Release published: the whole section of that version.
- Push to main: only lines that are new in the newest section, if it has no release yet. Nothing new, no message.
- Started by hand: the whole newest section, if it has no release yet.
"""
import difflib
import json
import os
import re
import subprocess
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

MODDB = "https://mods.vintagestory.at"
ORANGE, VIOLET = 0xF59E0B, 0x8B3FF0
MAX_TEXT = 3900  # Discord allows 4096 characters in the text of an embed.
SAME_LINE = 0.85  # A line this similar to an old one was only reworded and is not news.
GROUPS = {"New": "✨ New", "Changed": "🔧 Changed", "Fixed": "🐛 Fixed"}
AGENT = "TRKS-Changelog (https://github.com/TRKS-Collective, 1.0)"


def git(folder, *args):
    result = subprocess.run(["git", "-C", str(folder), *args], capture_output=True, text=True, encoding="utf-8")
    return result.stdout if result.returncode == 0 else None


def parse(text):
    """The sections as (version, blocks), newest first. A block is a paragraph or a bullet with its nested lines."""
    sections = []
    for part in re.split(r"^## +", text.replace("\r\n", "\n"), flags=re.M)[1:]:
        title, _, body = part.partition("\n")
        version = re.match(r"\[?v?(\d+\.\d+\.\d+[\w.+-]*)", title.strip())
        if not version:
            continue
        blocks, after_gap = [], True
        for line in body.split("\n"):
            if not line.strip():
                after_gap = True
                continue
            if re.match(r"[-*] ", line):
                blocks.append("- " + line[2:].strip())
            elif blocks and (line[0].isspace() or not after_gap):
                blocks[-1] += "\n" + line.rstrip()
            else:
                blocks.append(line.strip())
            after_gap = False
        sections.append((version.group(1), blocks))
    return sections


def only_new(blocks, old_blocks):
    def is_known(block):
        return any(block == old or difflib.SequenceMatcher(None, block, old, autojunk=False).ratio() >= SAME_LINE for old in old_blocks)
    return [block for block in blocks if not is_known(block)]


def layout(blocks):
    """Paragraphs first, then the bullets by kind. "- New: a popup" moves to "New" as "- A popup"."""
    intro = [block for block in blocks if not block.startswith("- ")]
    groups = {name: [] for name in GROUPS}
    other = []
    for block in blocks:
        if not block.startswith("- "):
            continue
        kind = re.match(r"- (New|Changed|Fixed): (.)", block)
        if kind:
            groups[kind.group(1)].append("- " + kind.group(2).upper() + block[kind.end():])
        else:
            other.append(block)

    lines = list(intro)
    has_groups = any(groups.values())
    for name, bullets in groups.items():
        if bullets:
            lines += [f"### {GROUPS[name]}", *bullets]
    if other:
        lines += (["### 📌 Also"] if has_groups else []) + other
    return lines


def split(lines):
    """Texts that fit into one message each. A heading never stands alone at the end."""
    texts, current = [], []
    for line in lines:
        line = line if len(line) <= MAX_TEXT else line[:MAX_TEXT - 1] + "…"
        if current and len("\n".join([*current, line])) > MAX_TEXT:
            moved = [current.pop()] if current[-1].startswith("### ") else []
            texts.append("\n".join(current))
            current = moved
        current.append(line)
    if current:
        texts.append("\n".join(current))
    return [text for text in texts if text]


def moddb_page(mod_id):
    """The link to the page in the ModDB, or None if there is none or it does not answer."""
    try:
        request = urllib.request.Request(f"{MODDB}/api/mod/{mod_id}", headers={"User-Agent": AGENT})
        with urllib.request.urlopen(request, timeout=15) as answer:
            mod = json.load(answer)["mod"]
        alias = mod.get("urlalias") or ""
        return f"{MODDB}/{alias}" if re.fullmatch(r"[A-Za-z0-9_-]+", alias) else f"{MODDB}/show/mod/{int(mod['assetid'])}"
    except Exception as e:
        print(f"No link to the ModDB: {e}")
        return None


def build(folder, event_name, event, repository, sha, logo):
    """The messages for Discord, and why there are none if the list is empty."""
    info = json.loads((folder / "modinfo.json").read_text(encoding="utf-8-sig"))
    sections = parse((folder / "CHANGELOG.md").read_text(encoding="utf-8-sig"))
    tags = {tag.removeprefix("v") for tag in (git(folder, "tag") or "").split()}
    home = f"https://github.com/{repository}"

    if event_name == "release":
        version = event["release"]["tag_name"].removeprefix("v")
        blocks = dict(sections).get(version)
        if not blocks:
            return [], f"CHANGELOG.md has no text for {version}."
        title, color, link = f"🎉 {info['name']} {version} is out!", ORANGE, event["release"]["html_url"]
        footer = "TRKS Collective • New version"
    else:
        version, blocks = sections[0] if sections else ("", [])
        if version in tags:
            return [], f"{version} is already released."
        if event_name == "push":
            old = git(folder, "show", f"{event['before']}:CHANGELOG.md")
            if old is None:
                return [], "There is no older CHANGELOG.md to compare with."
            blocks = only_new(blocks, [block for _, old_blocks in parse(old) for block in old_blocks])
        if not blocks:
            return [], "The changelog has nothing new."
        title, color, link = f"🛠️ {info['name']}: coming in the next version", VIOLET, f"{home}/blob/main/CHANGELOG.md"
        footer = "TRKS Collective • Not released yet"

    texts = split(layout(blocks))
    if event_name == "release":
        links = [f"[Download on GitHub]({link})"]
        if page := moddb_page(info["modid"]):
            links.append(f"[ModDB]({page})")
        links.append(f"[Full changelog]({home}/blob/main/CHANGELOG.md)")
        if len(texts[-1]) + len(" • ".join(links)) + 2 <= 4096:
            texts[-1] += "\n\n" + " • ".join(links)
        else:
            texts.append(" • ".join(links))

    messages = []
    for number, text in enumerate(texts):
        embed = {"description": text, "color": color}
        if number == 0:
            embed |= {"title": title[:256], "url": link}
            # Discord cannot load pictures from a private repository.
            if not event.get("repository", {}).get("private", True) and (folder / "modicon.png").exists():
                embed["thumbnail"] = {"url": f"https://raw.githubusercontent.com/{repository}/{sha}/modicon.png"}
        if number == len(texts) - 1:
            embed["footer"] = {"text": footer} | ({"icon_url": logo} if logo else {})
        messages.append({"username": "TRKS Changelog", "embeds": [embed], "allowed_mentions": {"parse": []}} | ({"avatar_url": logo} if logo else {}))
    return messages, ""


def send(url, message):
    request = urllib.request.Request(url, json.dumps(message).encode(), {"Content-Type": "application/json", "User-Agent": AGENT})
    for attempt in range(4):
        try:
            with urllib.request.urlopen(request, timeout=30):
                return
        except urllib.error.HTTPError as e:
            if e.code != 429 or attempt == 3:
                sys.exit(f"::error::Discord answered {e.code}: {e.read().decode(errors='replace')[:500]}")
            time.sleep(min(float(e.headers.get("Retry-After") or 2), 60))


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    folder, is_dry_run = Path(sys.argv[1]), "--dry-run" in sys.argv
    url = os.environ.get("DISCORD_CHANGELOG_WEBHOOK_URL", "").strip()
    if not url and not is_dry_run:
        print("::notice::No changelog on Discord, because DISCORD_CHANGELOG_WEBHOOK_URL_2 is not set for this repository.")
        return

    event = json.loads(Path(os.environ["GITHUB_EVENT_PATH"]).read_text(encoding="utf-8"))
    name = os.environ["GITHUB_EVENT_NAME"]
    messages, reason = build(folder, name, event, os.environ["GITHUB_REPOSITORY"], os.environ["GITHUB_SHA"], os.environ.get("TRKS_LOGO_URL", "").strip())
    if not messages:
        print(f"::{'warning' if name == 'release' else 'notice'}::No changelog on Discord: {reason}")
    for message in messages:
        if is_dry_run:
            print(json.dumps(message, ensure_ascii=False, indent=2))
        else:
            send(url, message)


if __name__ == "__main__":
    main()
