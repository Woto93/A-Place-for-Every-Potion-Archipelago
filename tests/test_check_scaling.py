"""Standalone scaling regression tests; run python -m unittest discover -s tests."""
import importlib.util
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1] / "APWorld" / "a_place_for_every_potion"

def load(name):
    spec = importlib.util.spec_from_file_location(name, ROOT / (name + ".py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module

counts = load("count_locations")
licenses = load("license_preview")

class ScalingTests(unittest.TestCase):
    def test_percentage(self):
        for percentage, expected in [(1,42),(5,208),(10,416),(25,1040),(100,4160)]:
            self.assertEqual(counts.scaled_count("percentage", percentage, 0), expected)

    def test_fixed(self):
        for n in (1, 500, 2000, 4160):
            self.assertEqual(counts.scaled_count("fixed", 0, n), n)

    def test_invalid(self):
        for args in [("percentage",0,500),("fixed",100,4161),("unknown",100,500)]:
            with self.assertRaises(ValueError):
                counts.scaled_count(*args)

    def test_thresholds(self):
        for n in (1,2,42,416,500,1040,2000,4160):
            values = counts.scaled_thresholds(n)
            self.assertEqual(len(values), n)
            self.assertEqual(tuple(sorted(set(values))), values)
            self.assertEqual(values[0], 1)
            if n > 1:
                self.assertEqual(values[-1], 4160)
        self.assertEqual(counts.scaled_thresholds(4160), tuple(range(1,4161)))

    def test_ids(self):
        active = counts.active(True, True, "mixed_potion_count")
        thresholds = set(counts.scaled_thresholds(500))
        selected = {name: code for name, code in active.items()
                    if code % 1000000 in thresholds}
        self.assertEqual(len(selected), 1000)
        self.assertTrue(all(active[name] == code for name, code in selected.items()))

    def test_licenses(self):
        self.assertEqual(licenses.required(5,5),831)
        self.assertEqual(licenses.required(5,5,1000),199)
        self.assertEqual(licenses.required(50,5,20),0)
        self.assertEqual(licenses.choose_size(5,2,5,200,1000),5)
        with self.assertRaises(ValueError):
            licenses.choose_size(5,2,5,198,1000)

if __name__ == "__main__":
    unittest.main()
