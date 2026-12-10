def goal_spec(potions, mode, potion_goal, mixed_goal):
    if mode not in ('full_lab','potion_count','mixed_potion_count'):
        raise ValueError('Unknown victory condition')
    ids = set()
    for name, code in potions.items():
        ids.add(code + (20000000 if mode == 'mixed_potion_count' else 0))
    target = potion_goal if mode == 'potion_count' else mixed_goal if mode == 'mixed_potion_count' else len(ids)
    if not 1 <= target <= len(ids): raise ValueError('Invalid victory target')
    return ids, target
