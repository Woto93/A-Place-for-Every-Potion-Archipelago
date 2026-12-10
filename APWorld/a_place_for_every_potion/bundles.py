def build_bundles(rng, colors, sections, size, cap, lo, hi, clo, chi, per_bundle):
    if lo > hi or clo > chi: raise ValueError('Invalid random bundle bounds')
    def draw(): return size or rng.randint(lo,hi), cap or rng.randint(clo,chi)
    fixed=draw() if not per_bundle else None
    remaining=[list(range(f*320,(f+1)*320)) for f in range(13)]
    for r in remaining: rng.shuffle(r)
    result=[-1]*4160
    b=0
    while any(remaining):
        n,c=fixed or draw()
        families=[f for f in range(13) if remaining[f]]
        rng.shuffle(families)
        if b==0:
            families.sort(key=lambda f:not any(colors&(1<<f) and sections&(1<<(i//80)) for i in remaining[f]))
            r=remaining[families[0]]
            r.sort(key=lambda i:bool(colors&(1<<(i//320)) and sections&(1<<(i//80))))
        families=families[:min(c,n)]
        for _ in range(n):
            available=[f for f in families if remaining[f]]
            if not available: break
            f=available[0] if b==0 else rng.choice(available)
            result[remaining[f].pop()]=b
        b+=1
    return result,b
