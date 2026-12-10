"""Optional convenience upgrades; never required by reachability rules."""
QOL = {'progressive_auto_shelve': ('Progressive Auto Shelve', 120000208, 5), 'progressive_auto_collect': ('Progressive Auto Collect', 120000209, 3), 'progressive_sprint': ('Progressive Sprint', 120000213, 5)}
def pool(options):
    return [name for key,(name,code,count) in QOL.items() if getattr(options,key).value for _ in range(count)]

# Starting ranks count additional upgrades, not the native prerequisite.
def starting(request, options):
    native = dict(request)
    upgrades = []
    for key, (name, code, maximum) in QOL.items():
        rank = native.pop(key, 0)
        if type(rank) is not int or not 0 <= rank <= maximum:
            raise ValueError('Invalid starting QoL rank: ' + key)
        if rank and not getattr(options, key).value:
            raise ValueError('Starting QoL rank requires enabled option: ' + key)
        if rank and key in ('progressive_auto_shelve', 'progressive_sprint'):
            prerequisite = 'auto_shelve' if key == 'progressive_auto_shelve' else 'sprint'
            if prerequisite in native and type(native[prerequisite]) is not bool:
                raise ValueError('Expected boolean: ' + prerequisite)
            native[prerequisite] = True
        upgrades.extend([name] * rank)
    return native, upgrades
