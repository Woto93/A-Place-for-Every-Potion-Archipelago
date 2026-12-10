"""Translate requested ranks to precollected progressive items, including prerequisites."""
from collections import Counter
CHAINS={'extra_hand':'Progressive Extra Hand','greater_vat':'Progressive Greater Vat','apron':'Progressive Apron','big_jump':'Progressive Big Jump','kinship_sight':'Progressive Kinship Sight','separator_holder':'Progressive Separator Holder','separator_loop':'Progressive Separator Loop','separator_vat_link':'Progressive Separator Vat Link'}
SINGLES={'step_back':'StepBack','sprint':'Sprint','cohort_sight':'CohortSight','shelf_pour':'ShelfPour','auto_shelve':'AutoShelve'}
def resolve(request, data, maxima):
    if set(request)-set(CHAINS)-set(SINGLES): raise ValueError('Unknown starting skill')
    ranks=Counter(); native=set()
    for key,name in CHAINS.items():
        n=request.get(key,0)
        if type(n) is not int or not 0<=n<=maxima.get(name,len(data['progressive'][name])): raise ValueError('Invalid starting rank: '+key)
        ranks[name]=n
        native.update(data['progressive'][name][:n])
    for key,name in SINGLES.items():
        v=request.get(key,False)
        if type(v) is not bool: raise ValueError('Expected boolean: '+key)
        if v:native.add(name)
    native.update(('SeparatorHolder4','SeparatorLoop1'))
    req={s['Id']:s['Requires'] for s in data['skills']}
    for n in list(native):
        while req[n]!='None':
            n=req[n];native.add(n)
    grouped=set()
    for name,chain in data['progressive'].items():
        grouped.update(chain)
        ranks[name]=max(ranks[name],max((i+1 for i,n in enumerate(chain) if n in native),default=0))
    return list(sorted(native-grouped))+[name for name,n in ranks.items() for _ in range(n)]
