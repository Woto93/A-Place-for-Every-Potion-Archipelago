def filler_pool(count):
    if count < 0:
        raise ValueError("Invalid filler pool")
    return ["Hot Air"] * count


def distribute(count, required, trap_percentage, enabled_traps, rng,
               notes_enabled=False, note_percentage=0):
    """Allocate only unoccupied locations; preserve existing trap rounding."""
    from_traps = __import__(__package__ + '.traps', fromlist=['trap_pool']) if __package__ else __import__('traps')
    if not 0 <= required <= count or not 0 <= trap_percentage <= 100 or not 0 <= note_percentage <= 100:
        raise ValueError('APFEP: invalid item budget or percentage')
    free = count - required
    traps = from_traps.trap_pool(free, trap_percentage, enabled_traps, rng)
    rest = free - len(traps)
    notes = rest * note_percentage // 100 if notes_enabled else 0
    return traps + ['Mysterious Note'] * notes + filler_pool(rest - notes)
