"""Independent replayable witnesses: never add counts across alternatives."""
from .reach_cache import ReachCache

class AlternativeAccess:
    def __init__(self, certificates, goal_indices, xp_function):
        self.certificates=tuple(certificates)
        self.caches=tuple(ReachCache(c.finished,c.initial,goal_indices,xp_function) for c in self.certificates)
    def get(self,state,player):
        # Each metric is independently attainable, not necessarily jointly attainable.
        values=[c.get(state,player) for c in self.caches]
        return tuple(max(v[i] for v in values) for i in range(3))
    def section_requirements(self,start,size):
        return tuple(frozenset().union(*(c.finished[i] for i in range(start,start+size))) for c in self.certificates)
