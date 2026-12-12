"""Global count checks for the three supported victory modes."""
MIXED={f'Potions Mixed {n:04d}':170000000+n for n in range(1,4161)}
SHELVED={f'Potions Shelved {n:04d}':171000000+n for n in range(1,4161)}

def normalize(mode,mixed,shelved,section,shelf):
    if mode not in ('full_lab','potion_count','mixed_potion_count'): raise ValueError('Unknown victory mode')
    if mode == 'mixed_potion_count':
        return True, bool(shelved), bool(section and shelved), bool(shelf and shelved)
    return bool(mixed), True, bool(section), bool(shelf)

def active(mixed,shelved,mode):
    if mode not in ('full_lab','potion_count','mixed_potion_count'): raise ValueError('Unknown victory mode')
    return (MIXED if mixed else {}) | (SHELVED if shelved else {})

def goal(mode,potion_goal,mixed_goal):
    if mode=='mixed_potion_count': ids,target=set(MIXED.values()),mixed_goal
    elif mode in ('full_lab','potion_count'): ids,target=set(SHELVED.values()),4160 if mode=='full_lab' else potion_goal
    else: raise ValueError('Unknown victory mode')
    if not 1<=target<=len(ids): raise ValueError('Invalid victory target')
    return ids,target


def scaled_count(mode, percentage, fixed_count, capacity=4160):
    """Resolve exactly one scaling mode; round percentages half up."""
    if not 1 <= capacity <= 4160:
        raise ValueError("Invalid potion check capacity")
    if mode == "percentage":
        if not 1 <= percentage <= 100:
            raise ValueError("Potion check percentage must be 1..100")
        return max(1, (capacity * percentage + 50) // 100)
    if mode == "fixed":
        if not 1 <= fixed_count <= 4160:
            raise ValueError("Fixed potion check count must be 1..4160")
        return min(capacity, fixed_count)
    raise ValueError("Unknown potion check scaling mode")


from functools import lru_cache


@lru_cache(maxsize=128)
def scaled_thresholds(count, capacity=4160):
    """Evenly spaced count thresholds, including the first and last potion.

    This is a planning helper; callers must validate progression and client
    victory reporting before activating reduced location sets.
    """
    if not 1 <= count <= capacity <= 4160:
        raise ValueError("Invalid potion check count or capacity")
    if count == 1:
        return (1,)
    return tuple(1 + i * (capacity - 1) // (count - 1) for i in range(count))
