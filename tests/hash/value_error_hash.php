<?php
namespace hash\value_error_hash;
// An invalid algorithm, key or count: PHP 8 throws ValueError, PHP 7 raises E_WARNING and returns false.
set_error_handler(function ($no, $str) { echo "[$no] $str\n"; return true; });

function t(string $label, callable $g) {
    echo $label, ": ";
    try {
        var_dump($g());
    } catch (\Throwable $e) {
        echo get_class($e), ": ", $e->getMessage(), "\n";
    }
}

function d(string $f) { return $f; }

t("direct hash unknown", function () { return hash("nope", "a"); });
t("dynamic hash unknown", function () { $f = d('hash'); return $f("nope", "a"); });
t("direct hash valid", function () { return hash("md5", "a"); });
t("dynamic hash valid", function () { $f = d('hash'); return $f("md5", "a"); });
t("direct hash_file unknown", function () { return hash_file("nope", __FILE__); });
t("dynamic hash_file unknown", function () { $f = d('hash_file'); return $f("nope", __FILE__); });
t("direct hash_hmac unknown", function () { return hash_hmac("nope", "a", "k"); });
t("dynamic hash_hmac unknown", function () { $f = d('hash_hmac'); return $f("nope", "a", "k"); });
t("direct hash_hmac non-cryptographic", function () { return hash_hmac("crc32", "a", "k"); });
t("dynamic hash_hmac non-cryptographic", function () { $f = d('hash_hmac'); return $f("crc32", "a", "k"); });
t("direct hash_hmac valid", function () { return hash_hmac("md5", "a", "k"); });
t("dynamic hash_hmac valid", function () { $f = d('hash_hmac'); return $f("md5", "a", "k"); });
t("direct hash_hmac empty key", function () { return hash_hmac("md5", "a", ""); });
t("dynamic hash_hmac empty key", function () { $f = d('hash_hmac'); return $f("md5", "a", ""); });
t("direct hash_hmac_file unknown", function () { return hash_hmac_file("nope", __FILE__, "k"); });
t("dynamic hash_hmac_file unknown", function () { $f = d('hash_hmac_file'); return $f("nope", __FILE__, "k"); });
t("direct hash_pbkdf2 unknown", function () { return hash_pbkdf2("nope", "p", "s", 1); });
t("dynamic hash_pbkdf2 unknown", function () { $f = d('hash_pbkdf2'); return $f("nope", "p", "s", 1); });
t("direct hash_pbkdf2 non-cryptographic", function () { return hash_pbkdf2("crc32", "p", "s", 1); });
t("dynamic hash_pbkdf2 non-cryptographic", function () { $f = d('hash_pbkdf2'); return $f("crc32", "p", "s", 1); });
t("direct hash_pbkdf2 iterations 0", function () { return hash_pbkdf2("md5", "p", "s", 0); });
t("dynamic hash_pbkdf2 iterations 0", function () { $f = d('hash_pbkdf2'); return $f("md5", "p", "s", 0); });
t("direct hash_pbkdf2 length -1", function () { return hash_pbkdf2("md5", "p", "s", 1, -1); });
t("dynamic hash_pbkdf2 length -1", function () { $f = d('hash_pbkdf2'); return $f("md5", "p", "s", 1, -1); });
t("direct hash_pbkdf2 valid", function () { return strlen(hash_pbkdf2("md5", "p", "s", 1, 8)); });
t("dynamic hash_pbkdf2 valid", function () { $f = d('hash_pbkdf2'); return strlen($f("md5", "p", "s", 1, 8)); });

echo "Done.\n";
