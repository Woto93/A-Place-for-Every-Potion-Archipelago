"""Monotone causal certificates for a single globally replayable witness.
Independent transfers need not wait for unrelated unlocks. No completeness claim.
"""
from .scalable import replay
from .strict_logic import guaranteed_xp, skill_points

class UnlockCertificate:
    def __init__(self, vessels, stacks, moves, requirements):
        if not len(vessels)==len(stacks)==len(requirements): raise ValueError('length mismatch')
        expected=replay(vessels,stacks,moves)
        s=[list(x) for x in stacks]; deps=[frozenset(r) for r in requirements]
        self.initial={}; self.finished={}; self.moves=[]
        def sealed(i): return vessels[i].target is not None and len(s[i])==4 and all(c==vessels[i].target for c in s[i])
        for i in range(len(s)):
            if sealed(i): self.initial[i]=deps[i]; self.finished[i]=deps[i]
        for i,j in moves:
            r=deps[i]|deps[j]; deps[i]=deps[j]=r
            s[j].append(s[i].pop()); self.moves.append((i,j,r))
            if sealed(j): self.finished[j]=r
        if set(self.finished)!=expected: raise ValueError('certificate mismatch')
    def reachable(self,owned):
        owned=frozenset(owned)
        return frozenset(i for i,r in self.finished.items() if r<=owned)
    def witness(self,owned):
        owned=frozenset(owned)
        return [(i,j) for i,j,r in self.moves if r<=owned]
    def progress(self,owned,sections=(),shelves=()):
        done=self.reachable(owned); mixed=done-self.initial.keys()
        ns=sum(bool(g) and set(g)<=done for g in sections)
        nf=sum(bool(g) and set(g)<=done for g in shelves)
        xp=guaranteed_xp(mixed=len(mixed),shelved=len(done),sections=ns)
        return dict(completed=done,mixed=mixed,sections=ns,shelves=nf,xp=xp,skill_points=skill_points(xp))
