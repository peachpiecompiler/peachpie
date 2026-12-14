<?php
namespace ftp\ftp_test;

// Runs only against a test FTP server given by these environment variables; otherwise skipped.
// Prints one fixed line per check ("name: ok" or "FAIL: name") and nothing that depends on
// the server, the clock or the directory contents, so one expected file holds for every server.
// Where a server may legitimately not support a command, both outcomes print the same line.

$server = getenv('PEACHPIE_FTP_TEST_SERVER');
$user_name = getenv('PEACHPIE_FTP_TEST_USER');
$user_pass = getenv('PEACHPIE_FTP_TEST_PASSWORD');

if (!$server || !$user_name || !$user_pass) {
    exit("***SKIP***");
}

function check(string $name, bool $ok): bool {
    echo $ok ? "$name: ok\n" : "FAIL: $name\n";
    return $ok;
}

function files_are_equal(string $a, string $b): bool {
    return is_file($a) && is_file($b) && file_get_contents($a) === file_get_contents($b);
}

function login($server, $user_name, $user_pass) {
    $conn = ftp_connect($server);
    if (!$conn || !@ftp_login($conn, $user_name, $user_pass)) {
        return false;
    }
    ftp_pasv($conn, true);
    return $conn;
}

// unique names, so runs sharing the server do not collide
$tag = 'peachpie_ftp_test_' . bin2hex(random_bytes(6));
$dir = $tag;
$innerDir = 'InnerDirectory';
$newDir = 'NewDirectory';
$source = 'TestingFileServer.txt';      // checked-in data files, only read
$source2 = 'TestingFileClient.txt';
$remote = 'uploaded.txt';
$remote2 = 'uploaded_fput.txt';
$remote3 = 'uploaded_nb.txt';
$tmp = sys_get_temp_dir() . DIRECTORY_SEPARATOR . $tag;
$local = $tmp . '_get.txt';
$localNb = $tmp . '_nb_source.txt';
$localNbGet = $tmp . '_nb_get.txt';

// connection and login

check('ftp_connect to an invalid host fails', @ftp_connect('\t0.0.0.0') === false);

$conn = ftp_connect($server);
if (!check('ftp_connect', $conn !== false)) {
    exit(0);
}
check('ftp_login with wrong credentials fails',
    @ftp_login($conn, 'someNamewhichprobablydoesntexistonserverforthistest', 'somesillypasswordwhichisverycomplicatedandwierdforuser') === false);
ftp_close($conn);

$conn = ftp_connect($server);
if (!check('ftp_login', $conn !== false && @ftp_login($conn, $user_name, $user_pass))) {
    exit(0);
}
check('ftp_pasv on', ftp_pasv($conn, true));
check('ftp_get_option FTP_TIMEOUT_SEC', ftp_get_option($conn, FTP_TIMEOUT_SEC) === 90);
check('ftp_get_option FTP_AUTOSEEK', ftp_get_option($conn, FTP_AUTOSEEK) === true);
$s = ftp_systype($conn);
check('ftp_systype', $s === false || is_string($s));
$home = ftp_pwd($conn);
check('ftp_pwd', is_string($home) && $home !== '');
$raw = ftp_raw($conn, 'PWD');
check('ftp_raw', is_array($raw) && isset($raw[0]) && strncmp($raw[0], '257', 3) === 0);

// directories

check('ftp_mkdir', is_string(ftp_mkdir($conn, $dir)));
check('ftp_chdir', ftp_chdir($conn, $dir));
$pwd = ftp_pwd($conn);
check('ftp_pwd after ftp_chdir', is_string($pwd) && substr(rtrim($pwd, '/'), -strlen($dir)) === $dir);
check('ftp_mkdir inner directory', is_string(ftp_mkdir($conn, $innerDir)));
$r = @ftp_chmod($conn, 0777, $innerDir);
check('ftp_chmod', $r === false || $r === 0777);
check('ftp_rename', ftp_rename($conn, $innerDir, $newDir));
check('ftp_chdir into a missing directory fails', @ftp_chdir($conn, $innerDir) === false);
check('ftp_rmdir', ftp_rmdir($conn, $newDir));

// files

check('ftp_put', ftp_put($conn, $remote, $source, FTP_BINARY));
check('ftp_size', ftp_size($conn, $remote) === filesize($source));
check('ftp_size of a missing file', ftp_size($conn, 'missing.txt') === -1);
$r = @ftp_site($conn, "CHMOD 0600 $remote");
check('ftp_site', is_bool($r));

check('ftp_pasv off', ftp_pasv($conn, false));
check('ftp_pasv on again', ftp_pasv($conn, true));

$h = fopen($local, 'w');
check('ftp_fget', ftp_fget($conn, $h, $remote, FTP_BINARY));
fclose($h);
check('ftp_fget content', files_are_equal($local, $source));
@unlink($local);

$h = fopen($source2, 'r');
check('ftp_fput', ftp_fput($conn, $remote2, $h, FTP_BINARY));
fclose($h);
check('ftp_get', ftp_get($conn, $local, $remote2, FTP_BINARY));
check('ftp_get content', files_are_equal($local, $source2));
@unlink($local);

// listings: only whether the uploaded file is listed

$list = ftp_nlist($conn, '.');
check('ftp_nlist', is_array($list) && in_array($remote, array_map('basename', $list), true));
$list = ftp_rawlist($conn, '.');
$found = false;
if (is_array($list)) {
    foreach ($list as $line) {
        if (substr(rtrim($line), -strlen($remote)) === $remote) $found = true;
    }
}
check('ftp_rawlist', $found);
$list = @ftp_mlsd($conn, '.');  // MLSD is optional (RFC 3659)
$found = false;
if (is_array($list)) {
    foreach ($list as $entry) {
        if (isset($entry['name']) && $entry['name'] === $remote) $found = true;
    }
}
check('ftp_mlsd', $list === false || $found);
$r = @ftp_alloc($conn, 1, $answer);  // ALLO is optional
check('ftp_alloc', is_bool($r));

// non-blocking transfers

$data = '';
for ($i = 0; $i < 3000; $i++) {
    $data .= $i;
}
file_put_contents($localNb, $data);

$ret = ftp_nb_put($conn, $remote3, $localNb, FTP_BINARY);
while ($ret == FTP_MOREDATA) {
    $ret = ftp_nb_continue($conn);
}
check('ftp_nb_put', $ret == FTP_FINISHED);

$ret = ftp_nb_get($conn, $localNbGet, $remote3, FTP_BINARY);
while ($ret == FTP_MOREDATA) {
    $ret = ftp_nb_continue($conn);
}
check('ftp_nb_get', $ret == FTP_FINISHED);
check('ftp_nb_get content', files_are_equal($localNbGet, $localNb));
@unlink($localNb);
@unlink($localNbGet);

// clean up

check('ftp_delete', ftp_delete($conn, $remote) && ftp_delete($conn, $remote2) && ftp_delete($conn, $remote3));
check('ftp_delete of a missing file fails', @ftp_delete($conn, $remote) === false);
check('ftp_cdup', ftp_cdup($conn));
check('ftp_rmdir test directory', ftp_rmdir($conn, $dir));
check('ftp_close', ftp_close($conn));

// FTP over TLS is optional for the server

$ok = true;
$conn = @ftp_ssl_connect($server);
if ($conn !== false) {
    if (@ftp_login($conn, $user_name, $user_pass)) {
        $ok = is_string(ftp_pwd($conn));
    }
    @ftp_close($conn);
}
check('ftp_ssl_connect', $ok);

echo "done\n";
