"""Create the Linux preview from an explicit list of public files."""

import argparse
import gzip
import hashlib
import io
from pathlib import Path
import tarfile


NAME = "PointRunner-linux-v0.1.0-preview.1"
SOURCES = ("linux/pointrunner.py", "linux/sequence.py", "linux/x11.py",
           "linux/README.md", "LICENSE", "THIRD_PARTY_NOTICES.md")


def make_archive(files):
    data = io.BytesIO()
    # Set both gzip and tar metadata explicitly, without filesystem names or owners.
    with gzip.GzipFile(filename="", fileobj=data, mode="wb", mtime=0, compresslevel=9) as stream:
        with tarfile.open(fileobj=stream, mode="w", format=tarfile.USTAR_FORMAT) as bundle:
            for name, content in files.items():
                entry = tarfile.TarInfo(name)
                entry.size = len(content)
                entry.mode = 0o644
                entry.mtime = 0
                bundle.addfile(entry, io.BytesIO(content))
    return data.getvalue()


def digest_line(data, filename):
    return f"{hashlib.sha256(data).hexdigest()}  {filename}\n".encode("ascii")


def verify(archive, checksum, files):
    data = archive.read_bytes()
    if checksum.read_bytes() != digest_line(data, archive.name):
        raise ValueError("Checksum mismatch")
    remaining = files.copy()
    with tarfile.open(fileobj=io.BytesIO(data), mode="r:gz") as bundle:
        for entry in bundle:
            expected = remaining.pop(entry.name, None)
            if expected is None or not entry.isfile() or entry.size != len(expected):
                raise ValueError("Unexpected entry, duplicate, link or incorrect size")
            if bundle.extractfile(entry).read() != expected:
                raise ValueError("Archived contents differ from source")
    if remaining:
        raise ValueError("Incomplete Linux preview")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--verify", action="store_true", help="Verify an existing archive without writing")
    args = parser.parse_args()
    root = Path(__file__).absolute().parents[1]
    output = root / "bin"
    archive = output / (NAME + ".tar.gz")
    checksum = output / (archive.name + ".sha256")
    if any(path.is_symlink() for path in (root, root / "linux", output)):
        raise ValueError("Refusing linked directories")
    files = {}
    for src in SOURCES:
        path = root / src
        if path.is_symlink() or not path.is_file() or not path.stat().st_size:
            raise ValueError(f"Expected a non-empty regular file: {src}")
        files[NAME + "/" + path.name] = path.read_bytes()
    for path in (archive, checksum):
        if path.is_symlink() or (path.exists() and (not path.is_file() or path.stat().st_nlink != 1)):
            raise ValueError("Refusing linked or non-file output")
    if not args.verify:
        output.mkdir(exist_ok=True)
        data = make_archive(files)
        archive.write_bytes(data)
        checksum.write_bytes(digest_line(data, archive.name))
    verify(archive, checksum, files)
    print(f"Verified {archive.name} and {checksum.name}")


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, tarfile.TarError, EOFError) as exc:
        raise SystemExit(str(exc))
