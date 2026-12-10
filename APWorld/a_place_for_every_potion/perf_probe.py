"""Opt-in sampled wall-clock measurements; no state mutation."""
import atexit
import os
from time import perf_counter_ns

class Probe:
    def __init__(self, player, caches=(), stride=256):
        self.player=player
        self.caches=caches
        self.stride=stride
        self.stats={}
        atexit.register(self.report)

    def wrap(self, name, fn):
        stat=self.stats.setdefault(name,[0,0,0])
        def measured(*args, **kwargs):
            stat[0]+=1
            if stat[0]%self.stride:
                return fn(*args, **kwargs)
            start=perf_counter_ns()
            try:
                return fn(*args, **kwargs)
            finally:
                stat[1]+=1
                stat[2]+=perf_counter_ns()-start
        return measured

    def report(self):
        for name,(calls,samples,ns) in sorted(self.stats.items()):
            print(f"APFEP PERF player={self.player} name={name} calls={calls} samples={samples} sampled_ns={ns} estimated_seconds={ns*calls/max(1,samples)/1e9:.3f}",flush=True)
        for name,fn in self.caches:
            print(f"APFEP PERF CACHE player={self.player} name={name} {fn.cache_info()}",flush=True)

def enabled():
    return os.environ.get("APFEP_PROFILE")=="1"
