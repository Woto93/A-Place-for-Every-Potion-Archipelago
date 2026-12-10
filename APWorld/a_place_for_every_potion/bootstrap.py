"""Ownership-only bootstrap; target recipe solvability is not verified."""
def plan_beaker_bootstrap(mapping, unlocks, rng):
    groups = {}
    for i, bundle in enumerate(mapping):
        groups.setdefault(bundle, []).append(i)
    free = list(groups.get(-1, []))
    rng.shuffle(free)
    pending = sorted(b for b in groups if b >= 0)
    rng.shuffle(pending)
    unlocks = list(unlocks)
    rng.shuffle(unlocks)
    if len(unlocks) + len(pending) > len(mapping):
        raise ValueError('Safe bootstrap: insufficient independent beaker checks')
    plan = []
    for b in pending:
        if not free:
            raise ValueError('Safe bootstrap needs initially owned beakers')
        plan.append((free.pop(), f'Beaker Bundle {b+1:04d}'))
        new = groups[b][:]
        rng.shuffle(new)
        free.extend(new)
        # Spread non-beaker progression across stages; keep one check in reserve.
        quota = max(1, len(unlocks) // max(1, len(pending)))
        for _ in range(min(quota, len(unlocks), max(0, len(free)-1))):
            plan.append((free.pop(), unlocks.pop()))
    rng.shuffle(free)
    if len(unlocks) > len(free):
        raise ValueError('Safe bootstrap: insufficient independent beaker checks')
    plan.extend(zip(free, unlocks))
    return plan
