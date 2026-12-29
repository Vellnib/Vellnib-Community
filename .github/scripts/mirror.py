"""Mirror only Vellnib's public main branch, release tags and Community Windows installers."""
import hashlib
import json
import os
from pathlib import Path
import re
import secrets
import subprocess
import sys
import tempfile
import time
from urllib.error import HTTPError, URLError
from urllib.request import HTTPRedirectHandler, Request, build_opener

SOURCE = "Vellnib/Vellnib-Community"
GH = "https://api.github.com/repos/" + SOURCE
VERSION = re.compile(r"v[0-9]+\.[0-9]+\.[0-9]+")
MAX_FILE = 100 * 1024 * 1024
OWNER = os.environ.get("GITEE_OWNER", "")
DEST = f"https://gitee.com/{OWNER}/Vellnib-Community"
API = f"https://gitee.com/api/v5/repos/{OWNER}/Vellnib-Community/releases"
TOKEN = os.environ.pop("GITEE_TOKEN", "")
GH_TOKEN = os.environ.pop("GH_TOKEN", "")
CHECK = os.environ.get("VERIFY_ONLY") == "true" or not TOKEN


class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, *args):
        return None


class PublicHTTPS(HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        if not newurl.startswith("https://"):
            raise RuntimeError("Unexpected non-HTTPS download redirect")
        return super().redirect_request(req, fp, code, msg, headers, newurl)


def read(url, *, data=None, mime=None, download=False, missing=False):
    # Never redirect an API request carrying a credential. Binary downloads are anonymous.
    headers = {"User-Agent": "Vellnib-Community-Mirror"}
    if url.startswith(GH + "/") and GH_TOKEN and not download:
        headers["Authorization"] = "Bearer " + GH_TOKEN
    if data is not None:
        if CHECK or not url.startswith(API):
            raise RuntimeError("Unexpected write destination")
        headers["Content-Type"] = mime
    op = build_opener(PublicHTTPS() if download else NoRedirect())
    for delay in (0, 3, 10):
        if delay:
            time.sleep(delay)
        try:
            with op.open(Request(url, data=data, headers=headers), timeout=60) as response:
                limit = MAX_FILE if download else 8 * 1024 * 1024
                buf = response.read(limit + 1)
                if len(buf) > limit:
                    raise RuntimeError("Response exceeded size limit")
                return buf if download else json.loads(buf or b"{}")
        except HTTPError as exc:
            if missing and exc.code == 404:
                return None
            problem = f"HTTP {exc.code}"
            if exc.code < 500 and exc.code != 429:
                break
        except (OSError, URLError) as exc:
            problem = type(exc).__name__
        if data is not None:  # a timed-out write may already have succeeded
            break
    raise RuntimeError(f"{problem} contacting {url.split('/')[2]}. Re-run after checking connectivity and permissions.")


def git(*args, extra=None):
    proc = subprocess.run(
        ["git", "-c", "credential.helper=", "-c", "http.followRedirects=false", *args],
        env={**os.environ, "GIT_TERMINAL_PROMPT": "0", **(extra or {})},
        stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True, timeout=120,
    )
    if proc.returncode:
        # The remote's diagnostic may contain a URL, user name, or credentials.
        raise RuntimeError(f"git {args[0]} failed. Check network, push permissions and divergent refs.")
    return proc.stdout.strip()


def selected_refs(refs):
    return {
        ref: sha for ref, sha in refs.items()
        if ref == "refs/heads/main" or (ref.startswith("refs/tags/") and VERSION.fullmatch(ref[10:]))
    }


def changed_refs(source, target):
    changed = []
    for ref, sha in source.items():
        if target.get(ref) == sha:
            continue
        if ref.startswith("refs/tags/") and ref in target:
            raise RuntimeError(f"Existing tag differs: {ref}. Refusing to move it.")
        changed.append(ref)
    return changed


def gitee_refs():
    lines = git("ls-remote", "--refs", DEST + ".git", "refs/heads/main", "refs/tags/v*")
    return {name: sha for sha, name in (row.split() for row in lines.splitlines())}


def sync_refs():
    lines = git("for-each-ref", "--format=%(refname) %(objectname)", "refs/heads/main", "refs/tags/v*")
    source = selected_refs(dict(row.split() for row in lines.splitlines()))
    if not source.get("refs/heads/main"):
        raise RuntimeError("No local public main branch")
    diff = changed_refs(source, gitee_refs())
    print(f"Comparing {len(source)} refs. Pending: {', '.join(diff) or 'none'}")
    if diff and not CHECK:
        with tempfile.TemporaryDirectory() as directory:
            helper = Path(directory) / "askpass"
            helper.write_text(
                '#!/bin/sh\ncase "$1" in\n*Username*) echo "$GITEE_OWNER";;\n'
                '*Password*) echo "$GITEE_TOKEN";;\n*) exit 1;;\nesac\n', encoding="ascii"
            )
            helper.chmod(0o700)
            git("push", DEST + ".git", *(f"{ref}:{ref}" for ref in diff),
                extra={"GIT_ASKPASS": str(helper), "GITEE_TOKEN": TOKEN, "LC_ALL": "C"})
        if changed_refs(source, gitee_refs()):
            raise RuntimeError("Gitee refs have not caught up")
    return source, bool(diff)


def asset_for(release):
    tag = release["tag_name"]
    if release.get("draft") or release.get("prerelease") or not VERSION.fullmatch(tag):
        return None
    expected = f"Vellnib-Community-{tag[1:]}-Setup-x64.exe"
    assets = [a for a in release["assets"] if a["name"] == expected and a["state"] == "uploaded"]
    if not assets:
        print(f"::notice::{tag} has no matching Windows installer yet. Will check again.")
        return None
    if len(assets) != 1 or not 0 < assets[0]["size"] <= MAX_FILE:
        raise RuntimeError(f"Invalid asset count or file size for {tag}")
    return assets[0]


def verify(data, asset):
    digest = "sha256:" + hashlib.sha256(data).hexdigest()
    if len(data) != asset["size"] or not data.startswith(b"MZ") or digest != asset.get("digest"):
        raise RuntimeError(f"Size or SHA-256 mismatch for {asset['name']}. No files will be overwritten.")
    return digest[7:]


def attach(release_id, name, data):
    boundary = "Vellnib" + secrets.token_hex(16)
    body = (f'--{boundary}\r\nContent-Disposition: form-data; name="access_token"\r\n\r\n{TOKEN}\r\n'
            f'--{boundary}\r\nContent-Disposition: form-data; name="file"; filename="{name}"\r\n'
            'Content-Type: application/octet-stream\r\n\r\n').encode() + data + f"\r\n--{boundary}--\r\n".encode()
    read(f"{API}/{int(release_id)}/attach_files", data=body, mime="multipart/form-data; boundary=" + boundary)


def sync_release(tag, asset, refs):
    ref = f"refs/tags/{tag}"
    if not refs.get(ref):
        raise RuntimeError(f"Release {tag} is missing its source tag")
    name = asset["name"]
    source = f"https://github.com/{SOURCE}/releases/download/{tag}/{name}"
    dest = f"{DEST}/releases/download/{tag}/{name}"
    if asset["browser_download_url"] != source:
        raise RuntimeError(f"Unexpected download URL for {tag}")
    rel = read(f"{API}/tags/{tag}", missing=True)
    if rel and (rel.get("tag_name") != tag or rel.get("prerelease")):
        raise RuntimeError(f"Review the existing release for {tag}")
    found = rel and any(a["name"] == name for a in rel["assets"])
    if not found:
        data = read(source, download=True)
        sha = verify(data, asset)
        if CHECK:
            print(f"Pending installer: {name} ({sha})")
            return True
        if not rel:
            notes = (f"Windows x64 正式版。请下载附件中的 \x60{name}\x60。\n\n"
                     f"SHA-256\n\n\x60{sha}\x60\n\n[GitHub 发行说明](https://github.com/{SOURCE}/releases/tag/{tag})")
            payload = {"access_token": TOKEN, "tag_name": tag, "name": f"Vellnib Community {tag[1:]} · Windows x64",
                       "body": notes, "target_commitish": git("rev-parse", ref + "^{commit}"), "prerelease": False}
            rel = read(API, data=json.dumps(payload).encode(), mime="application/json")
        attach(rel["id"], name, data)
        print(f"Uploaded {name}")
        time.sleep(3)
    # Verify existing files, too. Never delete or replace an existing Gitee asset.
    sha = verify(read(dest, download=True), asset)
    print(f"Verified Gitee download: {name} ({sha})")
    return False


def main():
    if not re.fullmatch(r"[A-Za-z0-9_-]{1,80}", OWNER):
        raise RuntimeError("Set the GITEE_OWNER repository variable")
    if git("remote", "get-url", "origin") != f"https://github.com/{SOURCE}.git":
        raise RuntimeError("Source must be the public Community repository")
    if not TOKEN:
        print("::warning::GITEE_TOKEN is missing. This run only checks the public mirror.")
    refs, pending = sync_refs()
    page = 1
    while True:
        releases = read(f"{GH}/releases?per_page=100&page={page}")
        for release in releases:
            asset = asset_for(release)
            if asset:
                pending |= sync_release(release["tag_name"], asset, refs)
        if len(releases) < 100:
            break
        page += 1
    summary = ("Read-only check: changes pending" if pending else "Read-only check: up to date") if CHECK else "Gitee mirror verified"
    print(summary)
    if os.getenv("GITHUB_STEP_SUMMARY"):
        with open(os.environ["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as output:
            output.write("### " + summary + "\n")
            if not TOKEN:
                output.write("Add the GITEE_TOKEN Actions secret before enabling writes.\n")
    if CHECK and pending:
        print("::warning::Differences found. No writes were made in check-only mode.")


if __name__ == "__main__":
    try:
        main()
    except (RuntimeError, subprocess.TimeoutExpired) as exc:
        print(f"::error::{exc}")
        sys.exit(1)
