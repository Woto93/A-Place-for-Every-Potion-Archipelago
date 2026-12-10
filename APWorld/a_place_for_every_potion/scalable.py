"""Constructive bounded planner. No AP reachability claims on failure."""
from collections import Counter
from .strict_logic import Vessel

def plan(vessels, stacks, targets):
    s=[list(x) for x in stacks]; moves=[]; completed=set()
    def sealed(i):
        return vessels[i].target is not None and len(s[i])==4 and all(c==vessels[i].target for c in s[i])
    completed.update(i for i in range(len(s)) if sealed(i))
    def accepts(i,c):
        return i not in completed and len(s[i])<vessels[i].capacity and (not vessels[i].uniform or not s[i] or s[i][-1]==c)
    def move(i,j):
        assert i!=j and i not in completed and s[i] and accepts(j,s[i][-1])
        s[j].append(s[i].pop()); moves.append((i,j))
        if sealed(j): completed.add(j)
    def park(i,exclude):
        c=s[i][-1]
        candidates=(j for j in range(len(s)) if j not in exclude and accepts(j,c))
        # Avoid accidentally finishing a different potion; prefer non-target storage.
        j=min(candidates,key=lambda j:(vessels[j].target==c and len(s[j])==3 and all(x==c for x in s[j]),vessels[j].target is not None,not bool(s[j]),-len(s[j])),default=None)
        if j is None:return False
        move(i,j);return True
    for t in targets:
        if t in completed:continue
        c=vessels[t].target
        if c is None:raise ValueError('not a potion')
        while s[t] and any(x!=c for x in s[t]):
            if not park(t,{t}):return moves,completed,False
        while t not in completed:
            sources=[i for i in range(len(s)) if i!=t and i not in completed and c in s[i]]
            if not sources:return moves,completed,False
            i=min(sources,key=lambda i:len(s[i])-1-max(k for k,x in enumerate(s[i]) if x==c))
            while s[i][-1]!=c:
                if not park(i,{i,t}):return moves,completed,False
            move(i,t)
    return moves,completed,True

def replay(vessels,stacks,moves):
    s=[list(x) for x in stacks]
    def sealed(i):return vessels[i].target is not None and len(s[i])==4 and all(x==vessels[i].target for x in s[i])
    before=Counter(x for a in s for x in a)
    for i,j in moves:
        assert i!=j and not sealed(i) and not sealed(j) and s[i] and len(s[j])<vessels[j].capacity
        assert not vessels[j].uniform or not s[j] or s[j][-1]==s[i][-1]
        s[j].append(s[i].pop())
    assert before==Counter(x for a in s for x in a)
    return {i for i in range(len(s)) if sealed(i)}
