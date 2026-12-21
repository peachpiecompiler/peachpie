# Compares the compile-time overload choice (src/Tests/Peachpie.DiagnosticTests/tests/overload_choice_01.php)
# with the runtime binder's choice for a CLR-typed call site (OverloadRanking.Expected.cs, "typed" column).
# Usage: python3 compile_vs_runtime.py > compile-vs-runtime.md
import re
import os
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
lit={'null':'null','bool':'true','int':'5','float':'5.5','numeric-string':'"5"','string':'"abc"','mutable-string':'$m','array':'[1, 2]','object':'$o','reference':'$r'}
def split(a):
    out=[];d=0;cur=''
    for ch in a:
        if ch in '([':d+=1
        if ch in ')]':d-=1
        if ch==',' and d==0: out.append(cur.strip()); cur=''
        else: cur+=ch
    if cur.strip(): out.append(cur.strip())
    return out
rt={}
cur=None
src=open(ROOT+'/src/Tests/Peachpie.Runtime.Tests/OverloadRanking.Expected.cs').read()
for l in src.splitlines():
    m=re.search(r'## (\S+?):',l)
    if m: cur=m.group(1); continue
    m=re.match(r'(\d+) args, #(\d+) (\S+): value (.*); typed \S+ (.*)$',l)
    if m and cur: rt[(cur.lower(),int(m.group(1)),int(m.group(2)),m.group(3))]=(m.group(4),m.group(5))
dis=[];n=0;skipped=[]
for l in open(ROOT+'/src/Tests/Peachpie.DiagnosticTests/tests/overload_choice_01.php'):
    m=re.match(r'\s*(\w+)\((.*)\)/\*\{overload:([^}]*)\}\*/; // (\S+)',l)
    if not m: continue
    fn,args,ov,kind=m.groups()
    if kind=='mixed' or ov=='runtime': continue
    a=split(args)
    pos=[i for i,x in enumerate(a) if x==lit[kind]]
    if len(pos)!=1: skipped.append(l.strip()); continue
    key=(fn.lower(),len(a),pos[0]+1,kind)
    if key not in rt: skipped.append(l.strip()); continue
    n+=1
    typed=rt[key][1]; value=rt[key][0]
    if typed!=ov: dis.append((fn,args,kind,ov,typed,value))
print('Compared %d calls with a literal argument; the compiler and the runtime binder disagree on %d.\n' % (n, len(dis)))
print('| Call | Kind | Compile time | Runtime, typed call site | Runtime, PhpValue arguments |')
print('|---|---|---|---|---|')
for d in dis: print('| `%s(%s)` | %s | %s | %s | %s |'%d)
print('\nNot compared (no matching runtime row, or the varied position is ambiguous):\n')
for s_ in skipped: print('- `' + s_ + '`')
