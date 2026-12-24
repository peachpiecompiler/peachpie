<?php
namespace ZipArchiveTests;

$path = tempnam(sys_get_temp_dir(), 'zip965');
$xml = '<?xml version="1.0" encoding="UTF-8"?><workbook><sheet name="日本語"/></workbook>';
$binary = str_repeat("zip\0\xff\r\n", 8192);
$archive = new \ZipArchive;

try {
    var_dump($archive->open($path, \ZipArchive::OVERWRITE));
    var_dump($archive->addFromString('xl/workbook.xml', $xml));
    var_dump($archive->addFromString('data.bin', $binary));
    var_dump($archive->addFromString('empty', ''));
    var_dump($archive->close());

    var_dump($archive->open($path));
    var_dump($archive->locateName('xl/workbook.xml') === 0);
    var_dump($archive->getFromName('xl/workbook.xml') === $xml);
    var_dump($archive->getFromIndex(0) === $xml);
    var_dump($archive->getFromName('xl/workbook.xml', 5) === '<?xml');
    var_dump($archive->getFromName('xl/workbook.xml', strlen($xml) + 10) === $xml);
    var_dump($archive->getFromName('XL/WORKBOOK.XML', 0, \ZipArchive::FL_NOCASE) === $xml);
    var_dump($archive->getFromName('missing') === false);
    var_dump($archive->getFromName('empty') === '');
    var_dump($archive->getFromName('data.bin') === $binary);
    var_dump($archive->getFromIndex(1, 17) === substr($binary, 0, 17));

    $stream = $archive->getStream('xl/workbook.xml');
    var_dump(fstat($stream) === false);
    var_dump(stream_get_contents($stream) === $xml);
    fclose($stream);
    var_dump($archive->getFromName('xl/workbook.xml') === $xml);

    var_dump(file_get_contents('zip://' . $path . '#xl/workbook.xml') === $xml);
    var_dump(file_get_contents('zip://' . $path . '#data.bin') === $binary);
    $stream = fopen('zip://' . $path . '#xl/workbook.xml', 'rb');
    $stat = fstat($stream);
    var_dump($stat['size'] === strlen($archive->getFromName('xl/workbook.xml')));
    var_dump(stream_get_contents($stream) === $xml);
    fclose($stream);
    var_dump(@file_get_contents('zip://' . $path . '#missing') === false);

    var_dump($archive->close());
    var_dump(file_get_contents('zip://' . $path . '#empty') === '');
} finally {
    unlink($path);
}

echo "Done\n";
