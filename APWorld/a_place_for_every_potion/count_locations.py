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
