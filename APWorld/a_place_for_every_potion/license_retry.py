"""Opt-in generator subprocess override, never used for tracker regeneration."""
import os

def retry_minimum(minimum, maximum):
    floor = int(os.environ.get('APFEP_LICENSE_RETRY_FLOOR', '2'))
    if not 2 <= floor <= 5 or not 2 <= minimum <= maximum <= 5:
        raise ValueError('APFEP: invalid retry floor or dynamic bounds')
    return min(maximum, max(minimum, floor))
