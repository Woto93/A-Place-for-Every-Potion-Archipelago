"""Conservative monotone witness, staged with initial vessels first."""
from collections import Counter
from bisect import bisect_right
import json,pkgutil
from .strict_logic import Vessel
from .scalable import plan,replay
from .unlock_planner import UnlockCertificate

def build(catalog, requirements, beaker_map, families, reverse=False):
    ids=[(i//320+1)*1000000+(i//80%4+1)*100000+i%80+1 for i in range(4160)]+list(range(14000001,14000545))
    req=[frozenset(requirements(i)) for i in range(4160)]+[frozenset() if b<0 else frozenset([f'Beaker Bundle {b+1:04d}']) for b in beaker_map]
    v=[Vessel(4,families[i//320] if i<4160 else None) for i in range(4704)]
    s=[list(catalog[str(uid)]['units']) for uid in ids]; original=[a[:] for a in s]; moves=[]
    # Start with only initially available vessels, then admit all others.
    for active in ([i for i,r in enumerate(req) if not r],list(range(4704))):
        localv=[v[i] for i in active]; locals_=[s[i] for i in active]
        counts=Counter(c for a in locals_ for c in a)
        targets=[]; used=Counter()
        for j,i in enumerate(active):
            c=v[i].target
            if c is not None and len(s[i])==4 and all(x==c for x in s[i]):used[c]+=1
        for j in (range(len(active)-1,-1,-1) if reverse else range(len(active))):
            i=active[j]
            c=v[i].target
            if c is not None and not (len(s[i])==4 and all(x==c for x in s[i])) and used[c]<counts[c]//4:
                targets.append(j);used[c]+=1
        m,done,ok=plan(localv,locals_,targets)
        for a,b in m:
            i,j=active[a],active[b];s[j].append(s[i].pop());moves.append((i,j))
    cert=UnlockCertificate(v,original,moves,req)
    if len(cert.finished)!=4160:raise ValueError('Strict Logic: incomplete full-lab witness; generation refused')
    return cert
