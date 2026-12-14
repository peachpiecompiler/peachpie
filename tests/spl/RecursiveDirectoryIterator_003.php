<?php
namespace spl\RecursiveDirectoryIterator_003;

class MySplFileInfo extends \SplFileInfo
{
    public function __construct($file_name) {
        parent::__construct($file_name);
    }

    public function foo() {
        // same directory separator on Windows
        echo str_replace(DIRECTORY_SEPARATOR, "/", $this->getPathname()) ." foo!\n";
    }
}

class MyRecursiveDirectoryIterator extends \RecursiveDirectoryIterator
{
    public function __construct($dir) {
        parent::__construct($dir);
    }

    public function current() {
        return new MySplFileInfo($this->getPathname());
    }
}

function test() {
    $it = new MyRecursiveDirectoryIterator('subdir');
    $it = new \RecursiveIteratorIterator($it);
    $lines = [];
    foreach ($it as $file) {
        if ($file->getFilename() == '.' || $file->getFilename() == '..') {
          continue;
        }

        ob_start();
        $file->foo();
        $lines[] = ob_get_clean();
    }
    sort($lines); // directory listing order is not deterministic
    echo implode("", $lines);
}

test();
