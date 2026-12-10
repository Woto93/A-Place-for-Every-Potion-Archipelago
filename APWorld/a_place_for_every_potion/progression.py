def plan_unlocks(requirements, rng, limit=None):
    """Construct an ownership-reachable chain; does not model essence resources."""
    owned=set(); used=set(); plan=[]
    req=[set(r) for r in requirements]
    while True:
        free=[i for i,r in enumerate(req) if i not in used and r <= owned]
        if limit is not None and len(plan)>=limit: break
        candidates={frozenset(r-owned) for r in req if r-owned and len(r-owned)<=len(free)}
        if not candidates: break
        # Prefer bundles that open many additional checks per required item.
        scores={c:0 for c in candidates}
        for r in req:
            missing=frozenset(r-owned)
            if missing in scores: scores[missing]+=1
        best=max(sorted(candidates,key=lambda c:tuple(sorted(c))),key=lambda c:(scores[c]/len(c),-len(c)))
        if limit is not None and len(plan)+len(best)>limit: break
        rng.shuffle(free)
        for i,item in zip(free,sorted(best,key=lambda n:(not n.startswith('Potion Bundle '),n))):
            plan.append((i,item)); used.add(i); owned.add(item)
    return plan, sum(r<=owned for r in req)
