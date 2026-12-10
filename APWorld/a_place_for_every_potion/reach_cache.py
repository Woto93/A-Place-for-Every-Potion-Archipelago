"""Bounded cache keyed by owned unlocks, never by mutable CollectionState."""
from functools import lru_cache
from collections import defaultdict

class ReachCache:
    def __init__(self, finished, initial, goal_indices, xp_function, maxsize=128):
        self.items=tuple(sorted(set().union(*finished.values())))
        bits={name:1<<i for i,name in enumerate(self.items)}
        self.bits=bits
        groups=defaultdict(list)
        for i,req in finished.items():
            groups[sum(bits[n] for n in req)].append(i)
        groups=tuple((mask,tuple(ids)) for mask,ids in groups.items())
        initial=frozenset(initial); goal_indices=frozenset(goal_indices)
        @lru_cache(maxsize=maxsize)
        def evaluate(mask):
            done=frozenset(i for req,ids in groups if mask & req == req for i in ids)
            sections=sum(all(i in done for i in range(j,j+80)) for j in range(0,4160,80))
            return len(done),xp_function(len(done-initial),len(done),sections),len(done & goal_indices)
        self.evaluate=evaluate
    def get(self,state,player):
        # CollectionState exposes a per-player Counter. Use its sparse keys when available.
        counts=getattr(state,"prog_items",None)
        if counts is not None and player in counts:
            mask=0
            for name,count in counts[player].items():
                if count>0: mask |= self.bits.get(name,0)
        else:
            mask=sum(1<<i for i,name in enumerate(self.items) if state.has(name,player))
        return self.evaluate(mask)
