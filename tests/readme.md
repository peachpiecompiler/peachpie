
This folder contains test files that we compile and run using Peachpie. The output is compared with the expected output checked in next to each script, produced by regular PHP.

## How to run

To run the tests locally, use `dotnet test` (or Visual Studio). The test project is located in `/src/Tests/Peachpie.ScriptTests`.

Example:
1. `cd ../src/Tests/Peachpie.ScriptTests`
2. `dotnet test`

PHP is not needed to run the tests.

To compile and run a single script the same way and see its output (what ScriptTests compares with the expected file):

```shell
dotnet build src/Tests/Peachpie.Test
dotnet run --no-build --no-launch-profile --project src/Tests/Peachpie.Test -- tests/operators/div_001.php --lang 7.4
```

`--lang X.Y` is optional (default: PHP 8.4). An uncaught .NET exception is printed with its type and message and the exit code is 1.

## Expected output

Each test script has its expected output checked in next to it:

- `name.php` - the test,
- `name.expect` - expected output when the script is compiled for the default language version (PHP 8.4),
- `name.lang-X.Y.expect` - expected output when the script is compiled for language version X.Y (e.g. `name.lang-7.4.expect`).

The runner compiles and runs the script once per expected file, with that language version, and compares PeachPie's output with the file byte by byte.
`build/test.sh` (`build/test.ps1`) runs ScriptTests in one process per language level, since the library functions and classes of a process are those imported by the modules loaded so far, and the compiler imports them by the module's level: the environment variable `PEACHPIE_TEST_LEVEL` selects the `name.lang-X.Y.expect` files (`X.Y`) or the `name.expect` files (`default`). Without it, all cases run in one process, and the cases about functions or classes of one level (e.g. `functions/removed_php8`) depend on which cases ran before them.
A script without any expected file fails. On Windows, when PeachPie's output differs from the expected file, it is compared once more with `\r\n` turned to `\n`, since the expected files are generated with `PHP_EOL` = `\n`; a script that prints `\r\n` itself therefore still matches byte for byte. A test must not depend on the operating system otherwise: sort directory listings, print paths with `/` (`str_replace(DIRECTORY_SEPARATOR, '/', ...)`), and put OS-specific parts in a separate script that prints `***SKIP***` on the other systems.

Expected files are produced by a real PHP of the matching version, never written by hand.
Most `.expect` files come from PHP 8.4.23 (static build from static-php.dev). Exceptions, recorded here so they can be regenerated:

- `xml/xslt_*`, `xml/bug_26384`, `xml/bug_33853`, `gettext/gettext_001`, `openssl/openssl_encrypt_002`, `openssl/openssl_decrypt_002`, `openssl/openssl_digest`:
  PHP 8.4.28 (Debian packages) with the `xsl` and `gettext` extensions, the OpenSSL legacy provider enabled (DES, MD4),
  the locales `cs_CZ`, `sk_SK`, `en_GB` and no `LANGUAGE` environment variable.
- `*.lang-7.4.expect`: PHP 7.4.33 (Debian packages); `*.lang-8.0.expect`: PHP 8.0.30 (static build). These tests are about behaviour of that PHP version.
  They also have a `name.expect` from PHP 8.4.23, so the script is checked at the default level too; where PeachPie still behaves the old way, that file fails.
  Exception: `hash/password_hash_001` has only `password_hash_001.lang-7.4.expect`, because its PHP 8 output is random (PHP 8 ignores the `salt` option).
- `conversions/clr_*`: .NET interop (calls of .NET methods such as `System\IO\Path::Combine`), which real PHP cannot run. Their expected files are written by hand
  from PeachPie's output at the commit named in the script's header comment; they record PeachPie behaviour that must not change, not PHP behaviour.

- `ftp/ftp_test`: PHP 8.4.23 against a local FTP server (pyftpdlib, plain FTP and explicit FTPS) on a port other than 21.
  The script needs `PEACHPIE_FTP_TEST_SERVER`, `PEACHPIE_FTP_TEST_USER`, `PEACHPIE_FTP_TEST_PASSWORD` and optionally `PEACHPIE_FTP_TEST_PORT` (default 21), and prints `***SKIP***` without them.
  `Peachpie.ScriptTests` starts its own in-process FTP server (FubarDev.FtpServer with an in-memory file system, 127.0.0.1, free port, login generated at startup)
  and sets these variables itself, replacing any set outside, so the test always runs and never touches an external server.

## How to add a test

1. Write `tests/<area>/<name>.php` (see the guidelines below).
2. Generate its expected output with real PHP; the tool runs PHP in the script's directory with errors hidden:
   - `python3 tests/make-expect.py --php /path/to/php8.4 tests/<area>/<name>.php` writes `<name>.expect`,
   - `python3 tests/make-expect.py --php /path/to/php7.4 --lang 7.4 tests/<area>/<name>.php` writes `<name>.lang-7.4.expect`.
   The PHP version must match the language version of the file (use `--force` to override).
   `--check` reports missing or different expected files without writing them.
3. Check the expected file is deterministic: no absolute paths, current time or random values in the output.
4. Commit the script together with its expected file(s).

## Guidelines

> Note that there are known and intended differences in comparison to regular PHP. The following recommendations should be observed:

1. avoid UTF-8 BOM in test files
2. use `print_r` instead of `var_dump`
3. avoid displaying warnings and errors; there are known and intended differences in error handling
4. put the code into a unique namespace so it will get compiled nicer

## Skipped tests

Tests whose name starts with either `skip_*` or `skip(*)_*` are skipped. If possible please use the second variant and specify a reason why the test is skipped inside the parentheses.
- E.g.: `skip(late_static_binding_forwarding_not_supported)_static_004.php`
> `*` is a wildcard for arbitrary string.
