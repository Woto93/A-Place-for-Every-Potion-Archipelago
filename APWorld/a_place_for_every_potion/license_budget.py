"""Conservative static screening; final Archipelago fill remains authoritative."""
from .local_checks import owner_only

def eligible_remote_locations(world, locations):
    license_item = world.create_item('Progressive Potion License')
    for loc in locations:
        if loc.player == world.player or loc.address is None or loc.item is not None or getattr(loc, 'locked', False):
            continue
        target = world.multiworld.worlds[loc.player]
        if not loc.item_rule(license_item):
            continue
        if owner_only(target, loc.name):
            continue
        excluded = getattr(getattr(target.options, 'exclude_locations', None), 'value', ())
        if loc.name in excluded or getattr(getattr(loc, 'progress_type', None), 'name', '') == 'EXCLUDED':
            continue
        yield loc


def allocate(demands, capacities):
    """Integer max flow: each recipient can use every foreign world's shared budget."""
    from collections import deque
    graph = {}
    def edge(a,b,c):
        graph.setdefault(a,{})[b]=c
        graph.setdefault(b,{})[a]=0
    source=('source',0); sink=('sink',0)
    for p,n in sorted(demands.items()):
        edge(source,('recipient',p),n)
        for q,c in sorted(capacities.items()):
            if p!=q and c: edge(('recipient',p),('world',q),n)
    for q,c in sorted(capacities.items()): edge(('world',q),sink,c)
    flow=0
    while True:
        prev={source:None}; queue=deque([source])
        while queue and sink not in prev:
            a=queue.popleft()
            for b,c in graph.get(a,{}).items():
                if c>0 and b not in prev: prev[b]=a; queue.append(b)
        if sink not in prev: break
        b=sink; amount=sum(demands.values())
        while prev[b] is not None:
            a=prev[b]; amount=min(amount,graph[a][b]); b=a
        b=sink
        while prev[b] is not None:
            a=prev[b]; graph[a][b]-=amount; graph[b][a]+=amount; b=a
        flow+=amount
    return flow


def shared_sizes(specs, capacities):
    """Find a feasible vector, increasing dynamic sizes only; fixed sizes stay fixed."""
    from .license_preview import required
    sizes={p:spec[1] for p,spec in specs.items()}
    targets={p:spec[3] if len(spec)==4 else 4160 for p,spec in specs.items()}
    while True:
        demands={p:required(specs[p][0],s,targets[p]) for p,s in sizes.items()}
        if allocate(demands,capacities)==sum(demands.values()): return sizes
        candidates=[p for p,s in sizes.items() if s<specs[p][2]]
        if not candidates: raise ValueError('APFEP: shared remote license budget exhausted at maximum configured sizes')
        # Prefer the largest reduction in demand; stable player-ID tie break.
        p=max(candidates,key=lambda p:(demands[p]-required(specs[p][0],sizes[p]+1,targets[p]),-sizes[p],-p))
        sizes[p]+=1


def prepare_shared(world):
    mw=world.multiworld
    if getattr(mw,'generation_is_fake',False) or mw.players<=1 or getattr(mw,'_apfep_shared_license_ready',False): return
    specs={}
    for p,w in mw.worlds.items():
        if getattr(w,'game',None)!=world.game: continue
        o=w.options
        if not (o.potion_license.value and o.potion_license_remote_only.value): continue
        lo=hi=o.potion_license_size.value
        if o.potion_license_mode.value:
            lo,hi=o.potion_license_min_size.value,o.potion_license_max_size.value
            if not 2<=lo<=hi<=5: raise ValueError('APFEP: invalid dynamic license bounds')
        specs[p]=(o.starting_potion_limit.value,lo,hi,w.license_target())
    capacities={}
    # Union of eligible locations, grouped by owner. Eligibility differs only by recipient ownership.
    for p in specs:
        counts={}
        for loc in eligible_remote_locations(mw.worlds[p],mw.get_locations()):
            counts[loc.player]=counts.get(loc.player,0)+1
        for q,c in counts.items(): capacities[q]=max(capacities.get(q,0),c)
    sizes=shared_sizes(specs,capacities)
    for p,s in sizes.items(): mw.worlds[p].options.potion_license_size.value=s
    mw._apfep_shared_license_ready=True
    print(f'APFEP SHARED LICENSE sizes={sizes} capacities={capacities}',flush=True)
