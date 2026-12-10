"""Tracker-only bounds. Never used by real seed generation."""
def checked_count(checked, base):
    return max((i-base for i in checked if base < i <= base+4160), default=0)

def bounds(witness_count, cap, checked):
    mixed=checked_count(checked,170000000)
    shelved=checked_count(checked,171000000)
    # Do not add witness and observed counts: their bottle identities may overlap.
    return max(mixed,shelved,min(cap,witness_count))

class TrackerBoundCache:
    """One immutable inventory/observed-check snapshot per tracker refresh."""
    def __init__(self):
        self.key = None
        self.value = 0

    def get(self, state, player, cap, witness):
        counts = getattr(state, "prog_items", None)
        checked = getattr(state, "apfep_checked_ids", ())
        if counts is None or player not in counts or not isinstance(checked, (tuple, frozenset)):
            return bounds(witness(state, player)[0], cap, checked)
        current = counts[player]
        if not isinstance(current, dict):
            return bounds(witness(state, player)[0], cap, checked)
        if self.key is not None:
            old_player, old_cap, old_counts, old_checked = self.key
            if player == old_player and cap == old_cap and current == old_counts and checked is old_checked:
                return self.value
        self.value = bounds(witness(state, player)[0], cap, checked)
        self.key = (player, cap, dict(current), checked)
        return self.value
