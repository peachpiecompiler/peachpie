<?php
namespace web\value_error_parse_url;
// An invalid component: PHP 8 throws ValueError, PHP 7 raises E_WARNING and parse_url() returns false.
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

t("direct component 99", function () { return parse_url("http://a/", 99); });
t("dynamic component 99", function () { $f = d('parse_url'); return $f("http://a/", 99); });
t("direct host", function () { return parse_url("http://a/", PHP_URL_HOST); });
t("dynamic host", function () { $f = d('parse_url'); return $f("http://a/", PHP_URL_HOST); });
t("direct port missing", function () { return parse_url("http://a/", PHP_URL_PORT); });
t("dynamic port missing", function () { $f = d('parse_url'); return $f("http://a/", PHP_URL_PORT); });
t("direct component -1", function () { return parse_url("http://a/", -1); });
t("dynamic component -1", function () { $f = d('parse_url'); return $f("http://a/", -1); });

echo "Done.\n";
