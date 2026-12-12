"""Deterministic owner-only count locations, shared by placement and preflight."""
def shelved_local(index, percentage):
    return index > 0 and index * percentage // 100 > (index - 1) * percentage // 100

def owner_only(world, name):
    if getattr(world, 'game', None) != 'A Place for Every Potion':
        return False
    from_count = name.startswith('Potions Shelved ') and name[16:].isdigit()
    options = world.options
    if from_count:
        from .count_locations import scaled_count, scaled_thresholds
        count = scaled_count(options.potion_check_scaling_mode.current_key,
                             options.potion_check_percentage.value,
                             options.potion_check_count.value)
        threshold = int(name[16:])
        if count == 4160:
            return shelved_local(threshold, options.potion_shelved_local_percentage.value)
        from bisect import bisect_left
        mode = options.victory_condition.current_key
        goal = (options.mixed_potion_goal.value if mode == "mixed_potion_count"
                else options.potion_goal.value if mode == "potion_count" else 4160)
        thresholds = scaled_thresholds(count, max(count, goal))
        index = bisect_left(thresholds, threshold)
        return (index < len(thresholds) and thresholds[index] == threshold
                and shelved_local(index + 1, options.potion_shelved_local_percentage.value))
    return bool(options.beaker_local_only.value and name in world.beaker_location_names)
