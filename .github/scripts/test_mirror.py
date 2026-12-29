"""Offline tests. No publishing credentials, Git remotes or external services required."""
import hashlib
import importlib.util
from pathlib import Path
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location("mirror", Path(__file__).with_name("mirror.py"))
mirror = importlib.util.module_from_spec(spec)
spec.loader.exec_module(mirror)

TAG = "v1.2.0"
REF = "refs/tags/" + TAG
NAME = "Vellnib-Community-1.2.0-Setup-x64.exe"
DATA = b"MZ-test-only"
ASSET = {"name": NAME, "size": len(DATA), "state": "uploaded",
         "browser_download_url": f"https://github.com/{mirror.SOURCE}/releases/download/{TAG}/{NAME}",
         "digest": "sha256:" + hashlib.sha256(DATA).hexdigest()}


class MirrorTest(unittest.TestCase):
    def setUp(self):
        quiet = patch("builtins.print")
        quiet.start()
        self.addCleanup(quiet.stop)

    def test_refs(self):
        source = {REF: "tag", "refs/heads/main": "main"}
        self.assertEqual(mirror.selected_refs({**source, "refs/heads/private": "dev",
                                               "refs/tags/v2.0.0-rc1": "preview"}), source)
        self.assertEqual(mirror.changed_refs(source, source), [])
        self.assertEqual(mirror.changed_refs(source, {REF: "tag"}), ["refs/heads/main"])
        with self.assertRaises(RuntimeError):
            mirror.changed_refs(source, {REF: "other"})

    def test_rejects_incorrect_source_and_bad_download(self):
        bad = {**ASSET, "browser_download_url": "https://example.org/untrusted"}
        with patch.object(mirror, "read") as api:
            with self.assertRaises(RuntimeError):
                mirror.sync_release(TAG, bad, {REF: "tag"})
            api.assert_not_called()
        with patch.object(mirror, "CHECK", False), patch.object(mirror, "read", side_effect=[None, b"MZ-bad"]) as api:
            with self.assertRaises(RuntimeError):
                mirror.sync_release(TAG, ASSET, {REF: "tag"})
            self.assertTrue(all("data" not in c.kwargs for c in api.call_args_list))

    def test_allowlist(self):
        rel = {"tag_name": TAG, "assets": [ASSET]}
        self.assertEqual(mirror.asset_for(rel), ASSET)
        for fields in ({"draft": True}, {"prerelease": True}, {"tag_name": "v1.0.0-beta"},
                       {"assets": [{**ASSET, "name": "private.exe"}]}, {"assets": []}):
            self.assertIsNone(mirror.asset_for({**rel, **fields}))

    def test_dry_run(self):
        with patch.object(mirror, "CHECK", True), patch.object(mirror, "read", side_effect=[None, DATA]) as api:
            self.assertTrue(mirror.sync_release(TAG, ASSET, {REF: "tag"}))
            self.assertEqual(api.call_count, 2)
            self.assertTrue(all("data" not in c.kwargs for c in api.call_args_list))

    def test_create_and_repair(self):
        for rel in (None, {"tag_name": TAG, "id": 23, "assets": []}):
            replies = [rel, DATA] + ([] if rel else [{"id": 23}]) + [{}, DATA]
            with patch.object(mirror, "CHECK", False), patch.object(mirror, "git", return_value="a"*40), \
                    patch.object(mirror.time, "sleep"), patch.object(mirror, "read", side_effect=replies) as api:
                self.assertFalse(mirror.sync_release(TAG, ASSET, {REF: "tag"}))
                posts = [c for c in api.call_args_list if "data" in c.kwargs]
                self.assertEqual(len(posts), 1 if rel else 2)
                self.assertTrue(posts[-1].args[0].endswith("/23/attach_files"))
                self.assertIn(DATA, posts[-1].kwargs["data"])
                self.assertIn(NAME.encode(), posts[-1].kwargs["data"])

    def test_idempotent_and_conflict(self):
        existing = {"tag_name": TAG, "assets": [{"name": NAME}]}
        for image in (DATA, DATA[:-1]+b"!"):
            with patch.object(mirror, "CHECK", False), patch.object(mirror, "read", side_effect=[existing, image]) as api:
                if image == DATA:
                    self.assertFalse(mirror.sync_release(TAG, ASSET, {REF: "tag"}))
                else:
                    with self.assertRaises(RuntimeError):
                        mirror.sync_release(TAG, ASSET, {REF: "tag"})
                self.assertEqual(api.call_count, 2)
                self.assertTrue(all("data" not in c.kwargs for c in api.call_args_list))


if __name__ == "__main__":
    unittest.main()
