"""Conservative constructive resource model; not an AP access rule yet.
Stacks are bottom-to-top. Only explicitly provided accessible vessels are used.
No assumed vat capacity, no separator, no flip XP. A failed search is unknown.
"""
from dataclasses import dataclass
from collections import Counter, deque
from bisect import bisect_right
import json
from pathlib import Path
ROOT=Path(__file__).parent
import pkgutil
THRESHOLDS=json.loads(pkgutil.get_data(__package__, 'Experience.json'))['thresholds']
@dataclass(frozen=True)
class Vessel:
    capacity:int
    target:str|None=None
    uniform:bool=False

def solve(vessels, stacks, targets, limit=50000):
    """Find a legal witness for jointly finishing specified targets.
    Completed targets are sealed immediately; other targets are also sealed
    if filled correctly. Returns None on exhaustion or search budget.
    """
    vessels=tuple(vessels); stacks=tuple(tuple(s) for s in stacks); targets=frozenset(targets)
    if len(vessels)!=len(stacks): raise ValueError('length mismatch')
    if any(v.capacity<1 or len(s)>v.capacity or (v.uniform and len(set(s))>1) for v,s in zip(vessels,stacks)): raise ValueError('invalid vessel')
    if any(i<0 or i>=len(vessels) or vessels[i].target is None or vessels[i].capacity!=4 for i in targets): raise ValueError('invalid target')
    def sealed(i,s): return vessels[i].target is not None and len(s)==4 and all(c==vessels[i].target for c in s)
    def done(state): return all(sealed(i,state[i]) for i in targets)
    need=Counter(vessels[i].target for i in targets if not sealed(i,stacks[i]))
    available=Counter(c for i,s in enumerate(stacks) if not sealed(i,s) for c in s)
    if any(available[c]<4*n for c,n in need.items()): return None
    parents={stacks:None}; queue=deque([stacks])
    while queue:
        state=queue.popleft()
        if done(state):
            moves=[]
            while parents[state] is not None:
                state,move=parents[state]; moves.append(move)
            return list(reversed(moves))
        for i,s in enumerate(state):
            if not s or sealed(i,s): continue
            for j,t in enumerate(state):
                if i==j or sealed(j,t) or len(t)>=vessels[j].capacity: continue
                if vessels[j].uniform and t and t[-1]!=s[-1]: continue
                nxt=list(state); nxt[i]=s[:-1]; nxt[j]=t+(s[-1],); nxt=tuple(nxt)
                if nxt in parents: continue
                if len(parents)>=limit: return None
                parents[nxt]=(state,(i,j)); queue.append(nxt)
    return None

def guaranteed_xp(mixed=0,shelved=0,sections=0,tiers=0,start_xp=0):
    return start_xp+15*mixed+5*shelved+100*sections+25*tiers

def skill_points(xp): return bisect_right(THRESHOLDS,xp)
