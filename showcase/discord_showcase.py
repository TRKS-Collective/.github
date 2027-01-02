"""Posts new showcase posts of a TRKS mod to Discord. Called by .github/workflows/discord-showcase.yml.

    python3 discord_showcase.py <folder of the mod> --since <commit>             posts to DISCORD_SHOWCASE_WEBHOOK_URL
    python3 discord_showcase.py <folder of the mod> --since <commit> --dry-run   only prints the messages

A post is a Markdown file in the folder "showcase" of the mod, see showcase/README.md. Only files that are new since
the given commit are posted. Changing, renaming or deleting an old post sends nothing.
"""
import argparse
import json
import os
import re
import subprocess
import sys
import time
import urllib.error
import urllib.request
import uuid
from pathlib import Path

ORANGE = 0xF59E0B
MAX_TEXT = 3500  # Discord allows 4000 characters in one message that is built from components.
MAX_PICTURES = 10
MAX_BYTES = 9_000_000  # Discord takes 10 MB from a server without boosts.
COMPONENTS_V2 = 1 << 15
NEEDS_TITLE = 220001  # Answer of Discord if the webhook belongs to a forum or media channel.
TYPES = {".png": "image/png", ".jpg": "image/jpeg", ".jpeg": "image/jpeg", ".webp": "image/webp", ".gif": "image/gif"}
PICTURE = re.compile(r"^!\[([^\]]*)\]\(([^)\s]+)\)[ \t]*$", re.M)
AGENT = "TRKS-Showcase (https://github.com/TRKS-Collective, 1.0)"


def new_posts(folder, since):
    """The posts that were added after the commit, in the order of their names."""
    result = subprocess.run(
        ["git", "-C", str(folder), "diff", "--name-only", "--no-renames", "--diff-filter=A", "-z", since, "HEAD", "--", "showcase/*.md"],
        capture_output=True, text=True, encoding="utf-8")
    if result.returncode != 0:
        sys.exit(f"::error::Cannot compare with {since}: {result.stderr.strip()}")
    return sorted(folder / name for name in result.stdout.split("\0") if name and Path(name).name.lower() != "readme.md")


def layout(source, pictures):
    """Texts and pictures in the order of the post. Pictures without text between them share one gallery."""
    blocks, left = [], iter(pictures)
    for number, part in enumerate(PICTURE.split(source)):
        # split returns text, description and file name in turns.
        if number % 3 == 1:
            if not blocks or blocks[-1]["type"] != 12:
                blocks.append({"type": 12, "items": []})
            blocks[-1]["items"].append(next(left))
        elif number % 3 == 0 and (text := re.sub(r"\n{3,}", "\n\n", part).strip()):
            blocks.append({"type": 10, "content": text})
    return blocks


def build(post, logo):
    """The message, its pictures and its title. Stops if Discord would refuse the post."""
    def stop(reason):
        sys.exit(f"::error file=showcase/{post.name}::{reason}")

    source = post.read_text(encoding="utf-8-sig").replace("\r\n", "\n")
    pictures = [(alt, (post.parent / name).resolve()) for alt, name in PICTURE.findall(source)]
    text = re.sub(r"\n{3,}", "\n\n", PICTURE.sub("", source)).strip()
    title = re.match(r"# +(.+)", text)
    if not title:
        stop("The post has to start with a title, like \"# A walk with the wolf\".")
    if len(text) > MAX_TEXT:
        stop(f"The text has {len(text)} characters, {MAX_TEXT} are allowed.")
    if not 1 <= len(pictures) <= MAX_PICTURES:
        stop(f"A post needs 1 to {MAX_PICTURES} pictures, this one has {len(pictures)}.")
    for alt, path in pictures:
        if path.parent != post.parent.resolve() or path.suffix.lower() not in TYPES or not path.is_file():
            stop(f"There is no picture {path.name} next to the post.")
        if not alt or len(alt) > 1024:
            stop(f"The picture {path.name} needs a description between the square brackets.")
    if sum(path.stat().st_size for _, path in pictures) > MAX_BYTES:
        stop(f"The pictures are larger than {MAX_BYTES // 1_000_000} MB together.")

    # Own names, because Discord changes special characters in file names and the links would break.
    files = [(f"picture{number}{path.suffix.lower()}", path) for number, (_, path) in enumerate(pictures, 1)]
    blocks = layout(source, [{"media": {"url": f"attachment://{name}"}, "description": alt} for (name, _), (alt, _) in zip(files, pictures)])
    message = {
        "username": "TRKS Showcase",
        "flags": COMPONENTS_V2,
        "allowed_mentions": {"parse": []},
        "attachments": [{"id": number, "filename": name} for number, (name, _) in enumerate(files)],
        "components": [{"type": 17, "accent_color": ORANGE, "components": [
            *blocks,
            {"type": 10, "content": "-# TRKS Collective"},
        ]}],
    } | ({"avatar_url": logo} if logo else {})
    return message, files, re.sub(r"[*_`]", "", title.group(1)).strip()[:100]


def form(message, files):
    """The message and the pictures as one multipart form."""
    border = uuid.uuid4().hex
    parts = [('name="payload_json"', "application/json", json.dumps(message).encode())]
    parts += [(f'name="files[{number}]"; filename="{name}"', TYPES[path.suffix.lower()], path.read_bytes()) for number, (name, path) in enumerate(files)]
    body = b"".join(
        f"--{border}\r\nContent-Disposition: form-data; {head}\r\nContent-Type: {kind}\r\n\r\n".encode() + data + b"\r\n"
        for head, kind, data in parts)
    return body + f"--{border}--\r\n".encode(), f"multipart/form-data; boundary={border}"


def send(url, message, files, title):
    for attempt in range(4):
        body, kind = form(message, files)
        request = urllib.request.Request(f"{url}?wait=true&with_components=true", body, {"Content-Type": kind, "User-Agent": AGENT})
        try:
            with urllib.request.urlopen(request, timeout=60) as answer:
                answer.read()
                return
        except urllib.error.HTTPError as e:
            reply = e.read().decode(errors="replace")
            if f'"code": {NEEDS_TITLE}' in reply and "thread_name" not in message:
                message = message | {"thread_name": title}
            elif e.code == 429 and attempt < 3:
                time.sleep(min(float(e.headers.get("Retry-After") or 2), 60))
            else:
                sys.exit(f"::error::Discord answered {e.code}: {reply[:500]}")
    sys.exit("::error::Discord did not take the post.")


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser()
    parser.add_argument("folder", type=Path)
    parser.add_argument("--since", required=True)
    parser.add_argument("--dry-run", action="store_true")
    arguments = parser.parse_args()

    url, logo = (os.environ.get(name, "").strip() for name in ("DISCORD_SHOWCASE_WEBHOOK_URL", "TRKS_LOGO_URL"))
    # All posts are built first, so that a mistake in the second one does not stop after the first was sent.
    posts = [(path, *build(path, logo)) for path in new_posts(arguments.folder, arguments.since)]
    if not posts:
        print("::notice::Nothing for the showcase channel, there is no new post.")
    elif arguments.dry_run:
        for path, message, files, _ in posts:
            print(path.name, [path.name for _, path in files], json.dumps(message, ensure_ascii=False, indent=2), sep="\n")
    elif not url:
        sys.exit("::error::DISCORD_SHOWCASE_WEBHOOK_URL_4 is not set for this repository.")
    else:
        for path, message, files, title in posts:
            send(url, message, files, title)
            print(f"Posted {path.name}.")


if __name__ == "__main__":
    main()
