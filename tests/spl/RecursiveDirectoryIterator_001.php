<?php
namespace spl\RecursiveDirectoryIterator_001;

function test() {
  // iterate a fixed folder, not ".", so the output does not change when test files are added
  $it = new \RecursiveDirectoryIterator("subdir", \RecursiveDirectoryIterator::CURRENT_AS_SELF);

  $it = new \RecursiveIteratorIterator($it);

  $lines = [];
  foreach ($it as $file) {
    if ($file->isDot()) {
      continue;
    }

    $line = "";
    for ($i = 0; $i < $it->getDepth(); $i++) {
      $line .= "  ";
    }
    $line .= $file->getFilename() ."\n";

    // directory listing order is not deterministic, sort by the path
    $lines[str_replace(DIRECTORY_SEPARATOR, "/", $file->getSubPathname())] = $line;
  }

  ksort($lines);
  echo implode("", $lines);
}

test();
