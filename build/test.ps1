# Runs Peachpie.Runtime.Tests, Peachpie.DiagnosticTests and Peachpie.ScriptTests and compares
# the ScriptTests failures with tests/known-failures.txt. Same as build/test.sh.
#
# Exit code 0 only when Runtime.Tests and DiagnosticTests pass and the set of failing ScriptTests
# equals the list. New failures (failing, not listed) and now passing tests (listed, passing) are
# printed and fail the run, so the list can only shrink. Results are read from .trx files.
#
# Usage: build/test.ps1 [-ScriptsOnly] [-Filter <dotnet test filter for ScriptTests>]
#   -ScriptsOnly  run Peachpie.ScriptTests only
#   -Filter       e.g. -Filter 'DisplayName~operators'; only the cases that ran are compared
# Note: tests/known-failures.txt is made on Linux; Windows may fail a different set.
param(
    [switch]$ScriptsOnly,
    [string]$Filter = ""
)

$ErrorActionPreference = "Stop"
$root = Resolve-Path (Join-Path $PSScriptRoot "..")
$out = Join-Path $root "artifacts/test-results"
New-Item -ItemType Directory -Force -Path $out | Out-Null

$projects = @("Peachpie.Runtime.Tests", "Peachpie.DiagnosticTests", "Peachpie.ScriptTests")
if ($ScriptsOnly) { $projects = @("Peachpie.ScriptTests") }

# ScriptTests run once per language level (PEACHPIE_TEST_LEVEL, see ScriptsListDataAttribute.cs), since the functions
# and classes of a process are those imported by the modules loaded so far: "default" (name.expect) and each X.Y of name.lang-X.Y.expect
$levels = @("default") + @(Get-ChildItem -Recurse -File (Join-Path $root "tests") -Filter "*.lang-*.expect" |
    ForEach-Object { [regex]::Match($_.Name, '\.lang-(.*)\.expect$').Groups[1].Value } | Sort-Object -Unique)

# <name of .trx and .log> <dotnet test arguments>
function Invoke-Test([string]$name, [string[]]$testArgs) {
    $trx = Join-Path $out "$name.trx"
    Remove-Item -Force -ErrorAction SilentlyContinue $trx
    Write-Host "=== $name (log: artifacts/test-results/$name.log)"
    & dotnet test @testArgs "-m:1" "-nodeReuse:false" "-p:UseSharedCompilation=false" "--logger" "trx;LogFileName=$trx" *> (Join-Path $out "$name.log")
    Write-Host "dotnet test exit code $LASTEXITCODE"
}

foreach ($p in $projects) {
    $testArgs = @((Join-Path $root "src/Tests/$p"))
    if ($p -ne "Peachpie.ScriptTests") { Invoke-Test $p $testArgs; continue }

    if ($Filter -ne "") { $testArgs += @("--filter", $Filter) }
    foreach ($level in $levels) {
        $env:PEACHPIE_TEST_LEVEL = $level
        Invoke-Test "$p.$level" $testArgs
        if ($level -eq "default") { $testArgs += "--no-build" } # built by the first run
    }
    Remove-Item Env:PEACHPIE_TEST_LEVEL
}
& dotnet build-server shutdown *> $null

$ok = $true
$nameRe = '^ScriptsTest\.ScriptsTest\.ScriptRunTest\(fname: "([^"]*)", subdir: "([^"]*)", expect: (?:"([^"]*)"|null)\)$'

foreach ($p in $projects) {
    # ScriptTests: one .trx per language level, summed
    $names = if ($p -eq "Peachpie.ScriptTests") { @($levels | ForEach-Object { "$p.$_" }) } else { @($p) }
    $res = @()
    $missing = $false
    foreach ($name in $names) {
        $trx = Join-Path $out "$name.trx"
        if (-not (Test-Path $trx)) {
            Write-Host "${name}: no results ($trx missing; build failed?), see $name.log"
            $missing = $true
            continue
        }
        [xml]$doc = Get-Content -Raw $trx
        # data-driven (MSTest) tests have a parent result and one inner result per data row; count the rows
        $res += @($doc.GetElementsByTagName("UnitTestResult") | Where-Object { $_.resultType -ne "DataDrivenTest" })
    }
    if ($missing) { $ok = $false; continue }
    $failed = @($res | Where-Object { $_.outcome -eq "Failed" })
    $passed = @($res | Where-Object { $_.outcome -eq "Passed" })
    $skipped = @($res | Where-Object { $_.outcome -eq "NotExecuted" })
    Write-Host "${p}: $($failed.Count) failed, $($passed.Count) passed, $($skipped.Count) skipped, $($res.Count) total"

    if ($p -ne "Peachpie.ScriptTests") {
        if ($failed.Count -gt 0 -or $res.Count -eq 0) {
            $ok = $false
            foreach ($r in $failed) { Write-Host "  FAILED $($r.testName)" }
        }
        continue
    }

    if ($res.Count -eq 0) { Write-Host "no ScriptTests ran (filter matched nothing?)"; $ok = $false; continue }

    # ScriptTests against the list
    $listed = @{}
    foreach ($line in Get-Content (Join-Path $root "tests/known-failures.txt")) {
        $line = $line.Trim()
        if ($line -eq "" -or $line.StartsWith("#")) { continue }
        $parts = $line -split '\s+'
        if ($parts.Count -lt 2) { Write-Host "bad line in known-failures.txt: $line"; $ok = $false; continue }
        $listed["$($parts[0]) $($parts[1])"] = $(if ($parts.Count -gt 2) { $parts[2] } else { "" })
    }

    $failing = @{}
    $passing = @{}
    foreach ($r in $res) {
        $m = [regex]::Match([string]$r.testName, $nameRe)
        if (-not $m.Success) { Write-Host "cannot read the test case from the name: $($r.testName)"; $ok = $false; continue }
        $expect = if ($m.Groups[3].Success) { $m.Groups[3].Value } else { "-" }
        $case = "$($m.Groups[2].Value)/$($m.Groups[1].Value) $expect"
        if ($r.outcome -eq "Failed") { $failing[$case] = $true }
        elseif ($r.outcome -eq "Passed") { $passing[$case] = $true }
    }

    $new = @($failing.Keys | Where-Object { -not $listed.ContainsKey($_) } | Sort-Object)
    $fixed = @($passing.Keys | Where-Object { $listed.ContainsKey($_) } | Sort-Object)
    Write-Host "known failures listed: $($listed.Count)"
    Write-Host "new failures (failing, not in tests/known-failures.txt): $($new.Count)"
    foreach ($f in $new) { Write-Host "  $f" }
    Write-Host "now passing (in tests/known-failures.txt, passed; remove them from the list): $($fixed.Count)"
    foreach ($f in $fixed) { Write-Host "  $f $($listed[$f])" }
    if ($new.Count -gt 0 -or $fixed.Count -gt 0) { $ok = $false }

    if ($Filter -eq "") {
        # without a filter every listed case must have run
        $stale = @($listed.Keys | Where-Object { -not $failing.ContainsKey($_) -and -not $passing.ContainsKey($_) } | Sort-Object)
        if ($stale.Count -gt 0) {
            Write-Host "listed but not run (renamed, removed or skipped?): $($stale.Count)"
            foreach ($f in $stale) { Write-Host "  $f $($listed[$f])" }
            $ok = $false
        }
    }
}

if ($ok) { Write-Host "RESULT: OK"; exit 0 } else { Write-Host "RESULT: FAILED"; exit 1 }
