TRAPS = {'Drop Everything': 120090000, 'Jump Lock': 120090002, 'Sprint Lock': 120090003, 'Auto Shelve Lock': 120090005, 'Separator Lock': 120090006}
def trap_pool(count, percentage, enabled, rng):
    n = (count * percentage + 50)//100 if enabled else 0
    return [rng.choice(enabled) for _ in range(n)]
