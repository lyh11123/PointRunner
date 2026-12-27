"""Run the real packager in disposable checkouts with synthetic private files."""

import hashlib
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tarfile
import tempfile
import unittest


NAME = "PointRunner-linux-v0.1.0-preview.1"
SOURCES = ("linux/pointrunner.py", "linux/sequence.py", "linux/x11.py",
           "linux/README.md", "LICENSE", "THIRD_PARTY_NOTICES.md")


class PackageTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        (self.root / "linux").mkdir()
        for src in SOURCES:
            (self.root / src).write_bytes(("test " + src + "\n").encode())
        for private in ("linux/plans.json", "linux/config.toml", ".env", "personal.key"):
            (self.root / private).write_bytes(b"private fixture")
        self.output = self.root / "bin"
        self.output.mkdir()
        (self.output / "SHA256SUMS.txt").write_bytes(b"windows checksums")
        self.archive = self.output / (NAME + ".tar.gz")
        self.checksum = self.output / (self.archive.name + ".sha256")

    def package(self, *args):
        script = Path(__file__).with_name("package.py")
        self.assertTrue(script.is_file(), "Missing Linux release command")
        shutil.copyfile(script, self.root / "linux/package.py")
        return subprocess.run([sys.executable, "-B", "linux/package.py", *args], cwd=self.root,
                              capture_output=True, text=True)

    def test_only_public_sources_and_independent_checksum(self):
        result = self.package()
        self.assertEqual(result.returncode, 0, result.stderr)
        with tarfile.open(self.archive, "r:gz") as bundle:
            self.assertCountEqual(bundle.getnames(), [NAME + "/" + Path(s).name for s in SOURCES])
            for src in SOURCES:
                member = bundle.getmember(NAME + "/" + Path(src).name)
                self.assertTrue(member.isfile())
                self.assertEqual(bundle.extractfile(member).read(), (self.root / src).read_bytes())
        digest = hashlib.sha256(self.archive.read_bytes()).hexdigest()
        self.assertEqual(self.checksum.read_text(), f"{digest}  {self.archive.name}\n")
        self.assertEqual((self.output / "SHA256SUMS.txt").read_bytes(), b"windows checksums")

    def test_reproducible_despite_touch_and_permissions(self):
        self.assertEqual(self.package().returncode, 0)
        first = self.archive.read_bytes()
        for src in SOURCES:
            os.utime(self.root / src, (1234567890, 1234567890))
            (self.root / src).chmod(0o755)
        self.assertEqual(self.package().returncode, 0)
        self.assertEqual(first, self.archive.read_bytes())

    def test_refuse_links_to_private_input_or_output(self):
        private = self.root / ".env"
        for path in (self.root / "linux/sequence.py", self.archive, self.checksum):
            with self.subTest(path=path.name):
                path.unlink(missing_ok=True)
                path.symlink_to(private)
                self.assertNotEqual(self.package().returncode, 0)
                self.assertEqual(private.read_bytes(), b"private fixture")
                path.unlink()
                self.assertFalse(self.archive.exists())
                if path.name == "sequence.py":
                    path.write_bytes(b"test sequence\n")

    def test_refuse_empty_required_file(self):
        (self.root / "LICENSE").write_bytes(b"")
        self.assertNotEqual(self.package().returncode, 0)
        self.assertFalse(self.archive.exists())

    def test_reject_unlisted_duplicate_or_link_even_with_matching_checksum(self):
        self.assertEqual(self.package().returncode, 0)
        self.assertEqual(self.package("--verify").returncode, 0)
        for extra in ("plans.json", "sequence.py", "symlink"):
            with self.subTest(extra=extra):
                with tarfile.open(self.archive, "w:gz") as bundle:
                    for src in SOURCES:
                        bundle.add(self.root / src, arcname=NAME + "/" + Path(src).name)
                    if extra == "symlink":
                        link = tarfile.TarInfo(NAME + "/link")
                        link.type = tarfile.SYMTYPE
                        link.linkname = "LICENSE"
                        bundle.addfile(link)
                    else:
                        bundle.add(self.root / "linux" / extra, arcname=NAME + "/" + extra)
                digest = hashlib.sha256(self.archive.read_bytes()).hexdigest()
                self.checksum.write_text(f"{digest}  {self.archive.name}\n")
                self.assertNotEqual(self.package("--verify").returncode, 0)
                self.assertEqual(hashlib.sha256(self.archive.read_bytes()).hexdigest(), digest)
