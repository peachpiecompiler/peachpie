#!/usr/bin/env python3
"""Joins the stage 4b proposal report with real PHP.

1. Run the Runtime test OverloadRankingProposalTest.ProposedRankingReport; it writes overload-proposal.tsv and
   overload-proposal.php next to the test assembly.
2. php overload-proposal.php > php.tsv
3. python3 proposal_table.py overload-proposal.tsv php.tsv > would-change.md

Each changed call is classified by comparing PeachPie's result today and with the proposed overload
(both run with today's binder and conversions) against PHP's result of the same call:
fixed (proposed matches PHP, today does not), regression (today matches PHP, proposed does not),
both match, both differ.
"""
import sys
from collections import OrderedDict

rows = [l.rstrip('\n').split('\t') for l in open(sys.argv[1], encoding='utf-8') if l.strip()]
php = {}
for l in open(sys.argv[2], encoding='utf-8'):
    if '\t' in l:
        i, r = l.rstrip('\n').split('\t', 1)
        php[i] = r

def cls(r):
    rid, today_res, prop_res = r[0], r[9], r[10]
    if rid not in php: return 'not run'
    p = php[rid]
    t, n = today_res == p, prop_res == p
    if t and n: return 'both match'
    if n: return 'fixed'
    if t: return 'regression'
    return 'both differ'

order = ['fixed', 'regression', 'both match', 'both differ', 'not run']
per = OrderedDict()
tot = {k: 0 for k in order}
for r in rows:
    c = cls(r)
    per.setdefault(r[1], {k: 0 for k in order})[c] += 1
    tot[c] += 1

def cell(s):
    s = s.replace('|', '\\|')
    return s if len(s) <= 70 else s[:67] + '...'

print('Changed calls: %d. ' % len(rows) + ', '.join('%s %d' % (k, tot[k]) for k in order) + '.\n')
print('| Routine | ' + ' | '.join(order) + ' |')
print('|---|' + '---:|' * len(order))
for name, c in per.items():
    print('| %s | ' % name + ' | '.join(str(c[k]) for k in order) + ' |')
print()
print('| # | Routine | Args | Pos | Kind | Path | Today | Proposed | Result today | Result proposed | PHP 8.4 | Class |')
print('|---:|---|---:|---:|---|---|---|---|---|---|---|---|')
for r in rows:
    prop = r[7] + ('' if r[8] == '1' else ' (none converts)')
    print('| ' + ' | '.join([r[0], r[1], r[2], r[3], r[4], r[5], cell(r[6]), cell(prop), cell(r[9]), cell(r[10]), cell(php.get(r[0], '')), cls(r)]) + ' |')
