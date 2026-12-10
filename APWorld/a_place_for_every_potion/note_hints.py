"""Prepare a bounded hint deck from final placements, never from reachability guesses."""

def build_deck(locations, player, budget, rng, own_weight=75, other_weight=25,
               local=True, remote=True, prioritize_skills=True, skill_names=()):
    groups = {True: [], False: []}
    seen = set()
    for loc in sorted(locations, key=lambda l: (l.player, l.address or 0)):
        item = loc.item
        if loc.address is None or item is None or item.code is None or loc.locked:
            continue
        if not (local if loc.player == player else remote):
            continue
        # AP ItemClassification progression=1, useful=2, trap=4.
        if int(item.classification) & 4 or not int(item.classification) & 3:
            continue
        key = (loc.player, loc.address)
        if key in seen:
            continue
        seen.add(key)
        skill = item.name in skill_names and item.player == player
        groups[item.player == player].append(({
            'location_id': loc.address, 'location': loc.name, 'world': loc.player,
            'item_id': item.code, 'item': item.name, 'recipient': item.player,
            'classification': int(item.classification)}, 4 if prioritize_skills and skill else 1))
    result = []
    weights = {True: own_weight, False: other_weight}
    for _ in range(max(0, budget)):
        available = [g for g in groups if groups[g] and weights[g] > 0]
        if not available:
            break
        g = rng.choices(available, weights=[weights[k] for k in available])[0]
        pool = groups[g]
        index = rng.choices(range(len(pool)), weights=[x[1] for x in pool])[0]
        result.append(pool.pop(index)[0])
    return result
