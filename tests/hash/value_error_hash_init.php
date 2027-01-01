<?php
namespace hash\value_error_hash_init;
// hash_init() with an invalid algorithm or HMAC key: PHP 8 throws ValueError, PHP 7 raises E_WARNING and returns false.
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

t("direct valid", function () { return hash_final(hash_init("md5")); });
t("dynamic valid", function () { $f = d('hash_init'); return hash_final($f("md5")); });
t("direct valid HMAC", function () { $h = hash_init("md5", HASH_HMAC, "k"); hash_update($h, "a"); return hash_final($h) === hash_hmac("md5", "a", "k"); });

t("direct unknown", function () { return hash_init("nope"); });
t("dynamic unknown", function () { $f = d('hash_init'); return $f("nope"); });
t("direct HMAC without key", function () { return hash_init("md5", HASH_HMAC, ""); });
t("dynamic HMAC without key", function () { $f = d('hash_init'); return $f("md5", HASH_HMAC, ""); });
t("direct HMAC non-cryptographic", function () { return hash_init("crc32", HASH_HMAC, "k"); });
t("dynamic HMAC non-cryptographic", function () { $f = d('hash_init'); return $f("crc32", HASH_HMAC, "k"); });
t("direct unknown HMAC", function () { return hash_init("nope", HASH_HMAC, ""); });
t("dynamic unknown HMAC", function () { $f = d('hash_init'); return $f("nope", HASH_HMAC, ""); });

echo "Done.\n";
