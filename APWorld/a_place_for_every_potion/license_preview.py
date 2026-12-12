"""License arithmetic and conservative generation witness."""
def required(start, size, target=4160):
    """Number of licenses needed to reach a physical potion target."""
    if not 1<=start<=4160 or not 1<=size<=4160 or not 1<=target<=4160:
        raise ValueError('Invalid license settings')
    return max(0, (target-start+size-1)//size)

def limit(start,size,received):
    required(start,size)
    if received<0: raise ValueError('Negative license count')
    return min(4160,start+size*received)

class LicensedWitness:
    """Conservative monotone subset: reserve a fixed global completion prefix.
    A later unlocked target never displaces an earlier target in the prefix.
    This is deliberately stricter than the native global count limit.
    """
    def __init__(self,finished,initial,goal,xp):
        self.order=tuple(i for i in finished if not finished[i])+tuple(i for i in finished if finished[i]); self.req=finished; self.initial=frozenset(initial); self.goal=frozenset(goal); self.xp=xp
        self.rank={i:n+1 for n,i in enumerate(self.order)}
        from functools import lru_cache
        names=sorted(set().union(*finished.values())) if finished else []
        self.bits={n:1<<j for j,n in enumerate(names)}
        self.masks={i:sum(self.bits[n] for n in r) for i,r in finished.items()}
        self._ordered_masks=tuple((i,self.masks[i]) for i in self.order)
        self._sections=tuple(frozenset(range(j,j+80)) for j in range(0,4160,80))
        self.evaluate=lru_cache(maxsize=128)(self._evaluate)
        self.section_requirements=lru_cache(maxsize=256)(self._section_requirements)
        self._last_counts=None
        self._last_player=None
        self._last_mask=0
        self._result_key=None
        self._result=None
    def get(self,state,player,cap):
        counts=getattr(state,'prog_items',None)
        if counts is not None and player in counts:
            current=counts[player]
            # Exact content comparison, not state identity or inventory length.
            # Counter equality in Python is expensive; dict equality is exact
            # (including zero entries) and implemented in C.
            if isinstance(current,dict):
                if self._last_player==player and self._last_counts is not None and dict.__eq__(current,self._last_counts):
                    mask=self._last_mask
                    key=self._result_key
                    if key is not None and key[0]==mask and key[1]==cap:
                        return self._result
                else:
                    mask=sum(self.bits.get(n,0) for n,c in current.items() if c>0)
                    self._last_counts=dict(current)
                    self._last_player=player
                    self._last_mask=mask
            else:
                mask=sum(self.bits.get(n,0) for n,c in current.items() if c>0)
        else:mask=sum(b for n,b in self.bits.items() if state.has(n,player))
        # Reuse only an exact semantic key, including after state copies/removals.
        key=self._result_key
        if key is not None and key[0]==mask and key[1]==cap:
            return self._result
        key=(mask,cap)
        result=self.evaluate(mask,cap)
        self._result_key=key
        self._result=result
        return result
    def _evaluate(self,mask,cap):
        done=frozenset(i for i,req in self._ordered_masks[:cap] if req&mask==req)
        sections=sum(section.issubset(done) for section in self._sections)
        return len(done),self.xp(len(done-self.initial),len(done),sections),len(done&self.goal),done
    def _section_requirements(self,start,size):
        rank=0; names=set()
        for i in range(start,start+size):
            rank=max(rank,self.rank.get(i,4161))
            names.update(self.req.get(i,()))
        return rank,tuple(sorted(names))
    def section(self,state,player,cap,start,size):
        rank,names=self.section_requirements(start,size)
        return rank<=cap and all(state.has(n,player) for n in names)


def choose_size(start, minimum, maximum, budget, target=4160):
    if not 2 <= minimum <= maximum <= 5:
        raise ValueError('APFEP: dynamic license bounds must be ordered within 2..5')
    for size in range(minimum, maximum+1):
        if required(start,size,target)<=budget:
            return size
    raise ValueError(f'APFEP: no dynamic license size fits budget {budget} (maximum {maximum})')


def minimum_licenses(n,start,size):
    required(start,size)
    if not 1<=n<=4160: raise ValueError('Invalid count threshold')
    return max(0,(n-start+size-1)//size)

def gated_count_rule(n,minimum,player,count_bound):
    if not minimum:
        return lambda state: count_bound(state)>=n
    return lambda state: state.count('Progressive Potion License',player)>=minimum and count_bound(state)>=n


def direct_licensed_count_rule(n, start, size, player, get):
    """Generation-only equivalent of gated_count_rule + licensed count bound."""
    minimum = minimum_licenses(n, start, size)
    def rule(state):
        received = state.count('Progressive Potion License', player)
        if minimum and received < minimum:
            return False
        if received < 0:
            raise ValueError('Negative license count')
        cap = min(4160, start + size * received)
        return get(state, player, cap)[0] >= n
    return rule
