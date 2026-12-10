"""Deterministic independent beaker ownership, indexed by native UID."""
def build_beakers(rng, catalog, mode, size, lo, hi, per_bundle, starting_beakers=20):
    if not 1 <= lo <= hi <= 50 or not 0 <= size <= 50:
        raise ValueError('Invalid beaker bundle size or bounds')
    mapping = [-1]*544
    locked = [i for i in range(544) if mode != 'vanilla' and not (mode == 'empty_only' and not catalog[str(14000001+i)]['units']) and not (mode == 'filled_only' and catalog[str(14000001+i)]['units'])]
    if mode == "limited_empty":
        empty = [i for i in range(544) if not catalog[str(14000001+i)]["units"]]
        if not 1 <= starting_beakers <= len(empty):
            raise ValueError("Invalid starting_beakers for limited_empty")
        initial = set(rng.sample(empty, starting_beakers))
        locked = [i for i in range(544) if i not in initial]
    rng.shuffle(locked)
    fixed = size or (rng.randint(lo, hi) if not per_bundle else 0)
    b = 0
    while locked:
        n = fixed or rng.randint(lo, hi)
        for i in locked[:n]: mapping[i] = b
        del locked[:n]
        b += 1
    return mapping, b
