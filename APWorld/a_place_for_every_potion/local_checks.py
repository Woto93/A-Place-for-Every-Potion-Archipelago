"""Deterministic owner-only count locations, shared by placement and preflight."""
def shelved_local(index, percentage):
    return index > 0 and index * percentage // 100 > (index - 1) * percentage // 100

def owner_only(world, name):
    if getattr(world, 'game', None) != 'A Place for Every Potion':
        return False
    from_count = name.startswith('Potions Shelved ') and name[16:].isdigit()
    options = world.options
    if from_count:
        return shelved_local(int(name[16:]), options.potion_shelved_local_percentage.value)
    return bool(options.beaker_local_only.value and name in world.beaker_location_names)
