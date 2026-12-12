"""Versioned reconstruction payload for Universal Tracker."""
SCHEMA=11
FIELDS=('start_mask','section_mask','combined','beaker_map','beaker_count','pack_size','pack_start')

def export(world):
    fields={k:getattr(world,k) for k in FIELDS}
    if world.combined:
        fields.update({k:getattr(world,k) for k in ('bundle_map','bundle_count','bundle_start')})
    return {'schema':SCHEMA,'legacy_milestones':bool(getattr(world,'legacy_milestones',False)),'options':{k:getattr(world.options,k).value for k in world.options_dataclass.__annotations__},'layout':fields}

def restore(world,payload):
    if not isinstance(payload,dict) or payload.get('schema') not in (9,10,SCHEMA):
        raise ValueError('APFEP: missing or unsupported tracker snapshot; use the APWorld version matching the seed')
    options=dict(payload['options']); layout=payload['layout']
    if options.get('victory_condition') not in (0,3,4): raise ValueError('APFEP: legacy regional victory requires original APWorld')
    if 'hide_finished_potions' in world.options_dataclass.__annotations__:
        options.setdefault('hide_finished_potions',0)
    for key in ('progressive_auto_shelve','progressive_auto_collect','progressive_sprint'):
        if key in world.options_dataclass.__annotations__: options.setdefault(key,0)
    for key, default in (('potion_check_scaling_mode', 0), ('potion_check_percentage', 100), ('potion_check_count', 500)):
        if payload['schema'] in (9,10) and key in world.options_dataclass.__annotations__:
            options.setdefault(key, default)
    if set(options)!=set(world.options_dataclass.__annotations__): raise ValueError('APFEP tracker option mismatch')
    if len(layout['beaker_map'])!=544: raise ValueError('APFEP invalid beaker map')
    if layout['combined'] and len(layout['bundle_map'])!=4160: raise ValueError('APFEP invalid potion map')
    world.legacy_milestones = payload['schema']==9 or (payload['schema']==SCHEMA and bool(payload.get('legacy_milestones',False)))
    for k,v in options.items(): getattr(world.options,k).value=v
    for k in FIELDS: setattr(world,k,layout[k])
    if world.combined:
        for k in ('bundle_map','bundle_count','bundle_start'): setattr(world,k,layout[k])
