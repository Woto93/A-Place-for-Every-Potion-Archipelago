"""Exercise actual generator methods with lightweight AP stand-ins."""
import ast
from pathlib import Path
from types import SimpleNamespace as NS
import unittest

ROOT = Path(__file__).resolve().parents[1] / "APWorld/a_place_for_every_potion"
TREE = ast.parse((ROOT / "__init__.py").read_text())

def method(name, namespace):
    node = next(n for n in ast.walk(TREE) if isinstance(n, ast.FunctionDef) and n.name == name)
    exec(compile(ast.Module(body=[node], type_ignores=[]), str(ROOT / "__init__.py"), "exec"), namespace)
    return namespace[name]

class LicensePolicyTests(unittest.TestCase):
    def test_solo_normalization(self):
        # Execute the actual normalization block, without the unrelated layout builder.
        node = next(n for n in ast.walk(TREE) if isinstance(n, ast.FunctionDef) and n.name == "generate_early")
        block = next(n for n in node.body if isinstance(n, ast.If) and ast.unparse(n.test) == "self.multiworld.players == 1")
        code = compile(ast.Module(body=[block], type_ignores=[]), "<solo policy>", "exec")
        for players in (1, 2):
            for enabled in (0, 1):
                options = NS(potion_license=NS(value=enabled), local_items=NS(value={"Progressive Potion License"}), non_local_items=NS(value={"Progressive Potion License"}))
                exec(code, {"self": NS(multiworld=NS(players=players), options=options)})
                self.assertEqual(options.potion_license.value, enabled if players > 1 else 0)

    def test_completion_rules(self):
        def region(*args):
            return NS(locations=[])
        def location(player, name, code, parent):
            return NS(name=name, item_rule=lambda item: True)
        create = method("create_regions", dict(Region=region, Location=location, D={"beakers":{}}, SECTION_COMPLETIONS={"section":1}, SHELF_COMPLETIONS={"shelf":2}, owner_only=lambda w,n:n=="section"))
        for fake in (False, True):
            w = NS(game="APFEP", player=1, multiworld=NS(regions=[], generation_is_fake=fake), pack_items={}, milestone_locations=lambda:{}, completion_locations=lambda:{"section":1,"shelf":2}, potion_locations=lambda:{"count":3}, beaker_checks_enabled=lambda:False, skill_point_locations=lambda:{})
            create(w)
            rules = {l.name:l.item_rule for l in w.multiworld.regions[0].locations}
            for player in (1,2):
                license = NS(game="APFEP",name="Progressive Potion License",player=player)
                other = NS(game="APFEP",name="Hot Air",player=player)
                self.assertEqual(rules["section"](license), fake and player==1)
                self.assertEqual(rules["shelf"](license), fake)
                self.assertTrue(rules["count"](license))
                self.assertEqual(rules["section"](other), player==1)
                self.assertTrue(rules["shelf"](other))

if __name__ == "__main__":
    unittest.main()
