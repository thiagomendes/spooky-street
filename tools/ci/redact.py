#!/usr/bin/env python3
"""Replace a secret's value with *** in every file under the given paths.

The value comes from the environment variable named as the first argument, never from the command line, so it
appears in no process list or log. Used by android-apk.yml after the Unity build, before logs are uploaded and the
Library cache is saved (Unity writes the keystore password into its Gradle project).

Usage: redact.py <ENV_VAR_NAME> <path> [<path> ...]
"""
import os
import sys

MAX_BYTES = 64 * 1024 * 1024


def redact_file(path, secret, mask):
    try:
        if os.path.getsize(path) > MAX_BYTES or os.path.islink(path):
            return False
        with open(path, "rb") as f:
            data = f.read()
    except OSError:
        return False
    if secret not in data:
        return False
    with open(path, "wb") as f:
        f.write(data.replace(secret, mask))
    return True


def main(argv):
    if len(argv) < 3:
        print(__doc__.strip().splitlines()[-1], file=sys.stderr)
        return 64
    value = os.environ.get(argv[1], "")
    if len(value) < 6:
        print(f"redact: {argv[1]} is empty or too short to redact safely; nothing done")
        return 0
    secret = value.encode("utf-8")
    redacted = 0
    for root in argv[2:]:
        if os.path.isfile(root):
            redacted += redact_file(root, secret, b"***")
            continue
        for dirpath, _, filenames in os.walk(root):
            for name in filenames:
                redacted += redact_file(os.path.join(dirpath, name), secret, b"***")
    print(f"redact: {redacted} file(s) held the value and were redacted")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
