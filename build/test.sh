#!/usr/bin/env bash
# Runs Peachpie.Runtime.Tests, Peachpie.DiagnosticTests and Peachpie.ScriptTests and compares
# the ScriptTests failures with tests/known-failures.txt.
#
# Exit code 0 only when Runtime.Tests and DiagnosticTests pass and the set of failing ScriptTests
# equals the list. New failures (failing, not listed) and now passing tests (listed, passing) are
# printed and fail the run, so the list can only shrink. Results are read from .trx files.
#
# Usage: build/test.sh [--scripts-only] [--filter <dotnet test filter for ScriptTests>]
#   --scripts-only  run Peachpie.ScriptTests only
#   --filter        e.g. --filter 'DisplayName~operators'; only the cases that ran are compared
# Needs: dotnet (see AGENTS.md), python3.
set -u

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
OUT="$ROOT/artifacts/test-results"
SCRIPTS_ONLY=0
FILTER=""

while [ $# -gt 0 ]; do
  case "$1" in
    --scripts-only) SCRIPTS_ONLY=1 ;;
    --filter) shift; FILTER="${1:-}" ;;
    -h|--help) sed -n '2,13p' "$0"; exit 0 ;;
    *) echo "unknown option: $1" >&2; exit 2 ;;
  esac
  shift
done

mkdir -p "$OUT"
BUILD_ARGS=(-m:1 -nodeReuse:false -p:UseSharedCompilation=false)

PROJECTS=(Peachpie.Runtime.Tests Peachpie.DiagnosticTests Peachpie.ScriptTests)
[ $SCRIPTS_ONLY -eq 1 ] && PROJECTS=(Peachpie.ScriptTests)

# ScriptTests run once per language level (PEACHPIE_TEST_LEVEL, see ScriptsListDataAttribute.cs), since the functions
# and classes of a process are those imported by the modules loaded so far: "default" (name.expect) and each X.Y of name.lang-X.Y.expect
LEVELS=(default $(find "$ROOT/tests" -name '*.lang-*.expect' | sed -E 's/.*\.lang-(.*)\.expect$/\1/' | LC_ALL=C sort -u))

run() { # <name of .trx and .log> <dotnet test arguments...>
  local name=$1; shift
  rm -f "$OUT/$name.trx"
  echo "=== $name (log: artifacts/test-results/$name.log)"
  dotnet test "$@" "${BUILD_ARGS[@]}" --logger "trx;LogFileName=$OUT/$name.trx" > "$OUT/$name.log" 2>&1
  echo "dotnet test exit code $?"
}

for p in "${PROJECTS[@]}"; do
  if [ "$p" != Peachpie.ScriptTests ]; then
    run "$p" "$ROOT/src/Tests/$p"
    continue
  fi
  rm -f "$OUT/$p".*.trx
  args=("$ROOT/src/Tests/$p")
  [ -n "$FILTER" ] && args+=(--filter "$FILTER")
  for level in "${LEVELS[@]}"; do
    PEACHPIE_TEST_LEVEL=$level run "$p.$level" "${args[@]}"
    [ "$level" = default ] && args+=(--no-build) # built by the first run
  done
done
dotnet build-server shutdown > /dev/null 2>&1

FILTERED=$([ -n "$FILTER" ] && echo 1 || echo 0) LEVELS="${LEVELS[*]}" python3 - "$OUT" "$ROOT/tests/known-failures.txt" "${PROJECTS[@]}" <<'EOF'
import os, re, sys
import xml.etree.ElementTree as ET

out, listfile, projects = sys.argv[1], sys.argv[2], sys.argv[3:]
levels = os.environ['LEVELS'].split()
ns = {'t': 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'}
name_re = re.compile(r'^ScriptsTest\.ScriptsTest\.ScriptRunTest\(fname: "([^"]*)", subdir: "([^"]*)", expect: (?:"([^"]*)"|null)\)$')
ok = True

def results(project):
    # ScriptTests: one .trx per language level, summed
    names = [project + '.' + level for level in levels] if project == 'Peachpie.ScriptTests' else [project]
    res = []
    for name in names:
        path = os.path.join(out, name + '.trx')
        if not os.path.exists(path):
            print(f'{name}: no results ({path} missing; build failed?), see {name}.log')
            return None
        # data-driven (MSTest) tests have a parent result and one inner result per data row; count the rows
        res += [(r.get('testName'), r.get('outcome')) for r in ET.parse(path).getroot().iterfind('.//t:UnitTestResult', ns)
                if r.get('resultType') != 'DataDrivenTest']
    return res

def totals(project, res):
    c = {}
    for _, o in res:
        c[o] = c.get(o, 0) + 1
    print(f"{project}: {c.get('Failed', 0)} failed, {c.get('Passed', 0)} passed, {c.get('NotExecuted', 0)} skipped, {len(res)} total")
    return c

for project in projects:
    res = results(project)
    if res is None:
        ok = False
        continue
    c = totals(project, res)
    if project != 'Peachpie.ScriptTests':
        if c.get('Failed', 0) or not res:
            ok = False
            for n, o in res:
                if o == 'Failed':
                    print(f'  FAILED {n}')
        continue

    if not res:
        print('no ScriptTests ran (filter matched nothing?)')
        ok = False
        continue

    # ScriptTests against the list
    listed = {}
    for line in open(listfile, encoding='utf-8'):
        line = line.strip()
        if not line or line.startswith('#'):
            continue
        parts = line.split()
        if len(parts) < 2:
            print(f'bad line in known-failures.txt: {line}')
            ok = False
            continue
        listed[(parts[0], parts[1])] = parts[2] if len(parts) > 2 else ''

    failing, passing = set(), set()
    for n, o in res:
        m = name_re.match(n or '')
        if not m:
            print(f'cannot read the test case from the name: {n}')
            ok = False
            continue
        case = (m.group(2) + '/' + m.group(1), m.group(3) or '-')
        if o == 'Failed':
            failing.add(case)
        elif o == 'Passed':
            passing.add(case)

    new = sorted(f for f in failing if f not in listed)
    fixed = sorted(p for p in passing if p in listed)
    print(f'known failures listed: {len(listed)}')
    print(f'new failures (failing, not in tests/known-failures.txt): {len(new)}')
    for f in new:
        print(f'  {f[0]} {f[1]}')
    print(f'now passing (in tests/known-failures.txt, passed; remove them from the list): {len(fixed)}')
    for f in fixed:
        print(f'  {f[0]} {f[1]} {listed[f]}')
    if new or fixed:
        ok = False
    if os.environ.get('FILTERED') != '1':
        # without a filter every listed case must have run
        stale = sorted(l for l in listed if l not in failing and l not in passing)
        if stale:
            print(f'listed but not run (renamed, removed or skipped?): {len(stale)}')
            for f in stale:
                print(f'  {f[0]} {f[1]} {listed[f]}')
            ok = False

print('RESULT: OK' if ok else 'RESULT: FAILED')
sys.exit(0 if ok else 1)
EOF
