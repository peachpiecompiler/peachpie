#!/usr/bin/env python3
"""
Generates the expected output of PHP test scripts with a real PHP.

The test runner (src/Tests/Peachpie.ScriptTests) never runs PHP; it compares
PeachPie's output byte by byte with the checked-in file next to the script:

    name.php               the test
    name.expect            expected output, default language version (8.4)
    name.lang-X.Y.expect   expected output when compiled for language version X.Y

This tool is not run by the tests. Use it when adding or changing a test:

    python3 tests/make-expect.py tests/strings/foo.php
    python3 tests/make-expect.py --php ~/php74/php --lang 7.4 tests/arrays/each.php
    python3 tests/make-expect.py --check tests/          # report differences, write nothing

The PHP binary must match the language version (major.minor) of the file it writes,
so a `.expect` file comes from PHP 8.4 and a `.lang-7.4.expect` file from PHP 7.4.
PHP runs in the script's directory with errors hidden, as the old runner did:
    php -d display_errors=Off -d log_errors=Off name.php
"""

import argparse
import os
import subprocess
import sys

# PhpSyntaxTree.DefaultLanguageVersion
DEFAULT_LANG = "8.4"


def php_version(php):
    out = subprocess.run([php, "-r", "echo PHP_MAJOR_VERSION, '.', PHP_MINOR_VERSION, ' ', PHP_VERSION;"],
                         capture_output=True, check=True).stdout.decode()
    short, full = out.split(" ", 1)
    return short, full


def scripts(paths):
    for p in paths:
        if os.path.isdir(p):
            for root, dirs, files in os.walk(p):
                dirs.sort()
                for f in sorted(files):
                    if f.endswith(".php"):
                        yield os.path.join(root, f)
        else:
            yield p


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("paths", nargs="+", help="test scripts or directories")
    ap.add_argument("--php", default="php", help="PHP CLI binary (default: php)")
    ap.add_argument("--lang", help="write name.lang-X.Y.expect instead of name.expect")
    ap.add_argument("--check", action="store_true", help="only report scripts whose expected file is missing or differs")
    ap.add_argument("--force", action="store_true", help="allow a PHP version that does not match the language version")
    args = ap.parse_args()

    short, full = php_version(args.php)
    lang = args.lang or DEFAULT_LANG
    if short != lang and not args.force:
        sys.exit(f"PHP {full} does not match language version {lang}; use a PHP {lang}.x binary (--php) or --force")

    suffix = f".lang-{args.lang}.expect" if args.lang else ".expect"
    changed = 0

    for script in scripts(args.paths):
        d, f = os.path.split(os.path.abspath(script))
        target = os.path.join(d, f[:-len(".php")] + suffix)

        p = subprocess.run([args.php, "-d", "display_errors=Off", "-d", "log_errors=Off", f],
                           cwd=d, capture_output=True)
        if p.stderr:
            print(f"warning: {script}: PHP wrote to stderr (not part of the expected output):\n{p.stderr.decode(errors='replace')}",
                  file=sys.stderr)

        old = open(target, "rb").read() if os.path.exists(target) else None
        if old == p.stdout:
            continue

        changed += 1
        print(("differs: " if old is not None else "missing: ") + os.path.relpath(target))
        if not args.check:
            with open(target, "wb") as out:
                out.write(p.stdout)

    print(f"PHP {full}: {changed} expected file(s) {'differ' if args.check else 'written'}", file=sys.stderr)
    return 1 if args.check and changed else 0


if __name__ == "__main__":
    sys.exit(main())
