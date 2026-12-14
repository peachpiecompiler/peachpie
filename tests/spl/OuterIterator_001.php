<?php
namespace spl\OuterIterator_001;

class NoDotFilterIterator extends \FilterIterator
{
  public function accept() {
    // isDot is called on the underlying \DirectoryIterator
    return !$this->isDot();
  }
}

// directory listing order is not deterministic, print each listing sorted
function sorted_echo(array $lines) {
  sort($lines);
  echo implode("", $lines);
}

function test() {
  $dirIt = new \DirectoryIterator("subdir");
  $filtIt = new NoDotFilterIterator($dirIt);

  $lines = [];
  foreach ($filtIt as $file) {
    $lines[] = $file ."\n";
  }
  sorted_echo($lines);
  echo "-----\n";

  $lines = [];
  foreach ($dirIt as $file) {
    if (!$dirIt->isDot()) {
      $lines[] = $file ."\n";
    }
  }
  sorted_echo($lines);
  echo "-----\n";

  $recDirIt = new \RecursiveDirectoryIterator("subdir");
  $recDirItIt = new \RecursiveIteratorIterator($recDirIt);

  $lines = [];
  foreach ($recDirItIt as $file) {
    if (!$recDirItIt->isDot()) {
      $lines[] = $recDirItIt->getFilename() ."\n";
    }
  }
  sorted_echo($lines);
}

test();
