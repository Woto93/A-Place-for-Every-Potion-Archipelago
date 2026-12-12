import importlib.util
import pathlib
import unittest
from types import SimpleNamespace

spec = importlib.util.spec_from_file_location("tracker_sync", pathlib.Path(__file__).resolve().parents[1] / "APWorld/a_place_for_every_potion/tracker_sync.py")
tracker = importlib.util.module_from_spec(spec)
spec.loader.exec_module(tracker)

class TrackerScalingTests(unittest.TestCase):
    def world(self):
        values = dict(victory_condition=4, potion_check_scaling_mode=1, potion_check_percentage=25, potion_check_count=500)
        w = SimpleNamespace(options_dataclass=SimpleNamespace(__annotations__=values), options=SimpleNamespace(**{k: SimpleNamespace(value=v) for k,v in values.items()}))
        for k in tracker.FIELDS:
            setattr(w,k,0)
        w.beaker_map = [0]*544
        return w

    def test_roundtrip(self):
        w = self.world()
        payload = tracker.export(w)
        restored = self.world()
        tracker.restore(restored,payload)
        self.assertEqual(tracker.export(restored),payload)

    def test_legacy_defaults(self):
        for schema in (9,10):
            w = self.world()
            payload = tracker.export(w)
            payload['schema'] = schema
            for key in ('potion_check_scaling_mode','potion_check_percentage','potion_check_count'):
                del payload['options'][key]
            tracker.restore(w,payload)
            self.assertEqual(w.options.potion_check_percentage.value,100)
            self.assertEqual(w.options.potion_check_scaling_mode.value,0)
            self.assertEqual(w.legacy_milestones,schema==9)

    def test_missing_current_option(self):
        w = self.world()
        payload = tracker.export(w)
        del payload['options']['potion_check_count']
        with self.assertRaises(ValueError):
            tracker.restore(w,payload)

if __name__ == '__main__':
    unittest.main()
