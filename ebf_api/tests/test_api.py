"""Tests for ebf_api:  python -m unittest ebf_api.tests.test_api  (from the repository root)."""
import glob
import json
import os
import subprocess
import sys
import tempfile
import unittest

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, ROOT)

from ebf_api import BeamFile, EbfDocument, EbfError, net_double, schema  # noqa: E402
from ebf_api.document import RawFloat  # noqa: E402
from dt_solver.ebf_import import load_ebf  # noqa: E402

CASES = os.path.join(ROOT, "verification", "cases")


def case(name):
    return os.path.join(CASES, name + ".ebf")


class TempDirCase(unittest.TestCase):
    def setUp(self):
        self._tmp = tempfile.TemporaryDirectory()
        self.tmp = self._tmp.name

    def tearDown(self):
        self._tmp.cleanup()

    def out(self, name="out"):
        return os.path.join(self.tmp, name + ".ebf")

    def roundtrip(self, b, name="out"):
        """Save, re-open with ebf_api (ids valid) and with the solver's reader."""
        p = b.save(self.out(name))
        self.assertEqual(EbfDocument.open(p).validate(), [])
        return p, load_ebf(p)


class RoundTrip(unittest.TestCase):
    def test_every_case_is_byte_identical(self):
        files = sorted(glob.glob(os.path.join(CASES, "*.ebf"))) + sorted(glob.glob(os.path.join(ROOT, "samples", "*.ebf")))
        self.assertGreaterEqual(len(files), 37)
        for p in files:
            with self.subTest(file=os.path.basename(p)):
                with open(p, "rb") as f:
                    raw = f.read()
                d = EbfDocument.from_bytes(raw)
                self.assertEqual(d.to_bytes(), raw)
                self.assertEqual(d.validate(), [])
                self.assertFalse(d.modified)

    def test_setting_the_same_value_keeps_the_bytes(self):
        with open(case("T-Hollow Core Slab"), "rb") as f:
            raw = f.read()
        d = EbfDocument.from_bytes(raw)
        v = d.get("Reinforcement.StrandGroups[0].TotalArea")       # stored as 1.5030000000000001
        d.set("Reinforcement.StrandGroups[0].TotalArea", v)
        d.set("ConcreteExtents.Length", 360)                      # int given for a float field
        self.assertEqual(d.to_bytes(), raw)

    def test_net_double_matches_newtonsoft(self):
        for v, s in ((6e-06, "6E-06"), (1.5030000000000001, "1.5030000000000001"), (0.1, "0.1"),
                     (100.0, "100.0"), (1e-5, "1E-05"), (0.0020689655172413794, "0.0020689655172413794"),
                     (2.0 / 3.0, "0.66666666666666663"), (720, "720.0"), (-60000.0, "-60000.0")):
            self.assertEqual(net_double(v), s)


class Document(TempDirCase):
    def test_paths_and_ref_write_through(self):
        d = EbfDocument.open(case("DT 50ft 750"))
        self.assertEqual(d.get("ConcreteExtents.Length"), 600.0)
        self.assertEqual(d.get("StructuralModel.DistributedLoads[ID=L1].StartLoad.Live"), 750.0)
        self.assertEqual(d.get("Reinforcement.Debonding[-1].StrandIDs"), [3, 4])
        # jEnd is a $ref to iEnd: reading resolves it, writing lands on iEnd
        self.assertEqual(d.get("ConcreteExtents.Sections[0].jEnd.StemHeight"), 30.0)
        d.set("ConcreteExtents.Sections[0].jEnd.StemHeight", 28.0)
        self.assertEqual(d.get("ConcreteExtents.Sections[0].iEnd.StemHeight"), 28.0)
        self.assertIn("$ref", d.node("ConcreteExtents.Sections[0]")["jEnd"])

    def test_type_checks(self):
        d = EbfDocument.open(case("DT 50ft 750"))
        with self.assertRaises(EbfError):
            d.set("ConcreteExtents.TypicalSection.StemQuantity", 2.5)    # int field
        with self.assertRaises(EbfError):
            d.set("Reinforcement.IsMemberPrestressed", 1)                  # bool field
        with self.assertRaises(EbfError):
            d.set("ConcreteExtents.Length", "long")
        with self.assertRaises(EbfError):
            d.set("ConcreteExtents.TypicalSection", 3)                     # object
        with self.assertRaises(EbfError):
            d.set("ConcreteExtents.Nope", 3)
        with self.assertRaises(EbfError):
            d.get("StructuralModel.DistributedLoads[5]")
        d.set("ConcreteExtents.TypicalSection.StemQuantity", 3.0)          # integral float is fine
        self.assertIsInstance(d.get("ConcreteExtents.TypicalSection.StemQuantity"), int)
        d.set("Reinforcement.Debonding[0].StrandIDs", [1, 2, 9])
        self.assertEqual(d.get("Reinforcement.Debonding[0].StrandIDs"), [1, 2, 9])

    def test_new_objects_get_unique_ids(self):
        d = EbfDocument.open(case("DT 50ft 750"))
        before = set(d._ids)
        i = d.add("StructuralModel.DistributedLoads", {"StartLoad.Live": 10, "EndLoad.Live": 20, "ID": "L2"})
        j = d.add("Reinforcement.Rebar")                         # empty list: bundled template
        k = d.add("Reinforcement.TransverseReinforcement.TransverseEntity")
        d._reindex()
        self.assertEqual(d.validate(), [])
        new = set(d._ids) - before
        self.assertTrue(new)
        self.assertTrue(all(x.isdigit() for x in new))
        self.assertEqual(len(d._ids), len(set(d._ids)))
        self.assertEqual(d.get(f"StructuralModel.DistributedLoads[{i}].EndLoad.Live"), 20.0)
        self.assertEqual((j, k), (0, 0))
        # round trip through bytes keeps everything
        d2 = EbfDocument.from_bytes(d.to_bytes())
        self.assertEqual(d2.diff(d), [])
        self.assertEqual(d2.validate(), [])

    def test_template_reference_points_at_this_file(self):
        d = EbfDocument.open(case("Single tee 50ft"))
        d.clear("Reinforcement.StrandGroups")
        d.add("Reinforcement.StrandGroups", type_name="DoubleTStrand")
        sec = d.node("Reinforcement.StrandGroups[0]")["Section"]
        self.assertEqual(sec, {"$ref": d.node("ConcreteExtents.TypicalSection")["$id"]})
        self.assertEqual(d.validate(), [])

    def test_template_version_follows_the_file(self):
        d = EbfDocument.open(case("DT 50ft 750"))
        text = d.to_json_text().replace("ErikssonDataStructure, Version=5.1.2.0", "ErikssonDataStructure, Version=5.9.9.0")
        d2 = EbfDocument.from_json_text(text)
        d2.add("Reinforcement.Rebar")
        self.assertIn("Version=5.9.9.0", d2.node("Reinforcement.Rebar[0]")["$type"])
        self.assertNotIn("ErikssonDataStructure, Version=5.1.2.0", d2.to_json_text())

    def test_removing_a_definition_moves_it_to_its_reference(self):
        d = EbfDocument.open(case("DT 50ft 750"))
        sc = d.node("ConcreteExtents.Sections[0].iEnd.Material.StrainCurve")
        self.assertIn("$ref", d.node("ConcreteExtents")["TypicalSection"]["Material"]["StrainCurve"])
        d.remove("ConcreteExtents.Sections[0]")
        self.assertIs(d.node("ConcreteExtents.TypicalSection.Material.StrainCurve"), sc)
        self.assertEqual(d.validate(), [])

    def test_forward_reference_is_reordered(self):
        d = EbfDocument.open(case("DT 50ft 750"))
        # put a $ref ahead of its definition (StrainCurve #10 is defined in Sections[0].iEnd)
        ce = d.node("ConcreteExtents")
        ts_mat = ce["TypicalSection"]["Material"]
        iend_mat = ce["Sections"]["$values"][0]["iEnd"]["Material"]
        ts_mat["StrainCurve"], iend_mat["StrainCurve"] = iend_mat["StrainCurve"], ts_mat["StrainCurve"]
        # Sections comes before TypicalSection, so now the ref precedes the def
        self.assertTrue(any("before its definition" in p for p in d.validate()))
        d.normalize_references()
        self.assertEqual(d.validate(), [])

    def test_diff(self):
        a = EbfDocument.open(case("DT 50ft 750"))
        b = EbfDocument.open(case("DT 60ft"))
        paths = {r["path"] for r in a.diff(b)}
        self.assertEqual(paths, {"ConcreteExtents.Length", "StructuralModel.DistributedLoads[0].EndLoad.Live",
                                 "StructuralModel.DistributedLoads[0].StartLoad.Live"})


class HighLevel(TempDirCase):
    def test_span_and_loads(self):
        b = BeamFile.open(case("DT 50ft 750"))
        b.set_span_ft(60)
        b.set_live_load_plf(500)
        b.set_superimposed_dead_load_plf(80)
        _, dt = self.roundtrip(b)
        self.assertEqual(dt.length, 720.0)
        self.assertAlmostEqual(dt.line_loads[0].w_start["L"] * 12, 500.0)
        self.assertAlmostEqual(dt.line_loads[0].w_start["D"] * 12, 80.0)
        with self.assertRaises(EbfError):
            b.set_span_ft(-3)

    def test_section_dimensions(self):
        b = BeamFile.open(case("DT 50ft 750"))
        b.set_section({"stem_height_in": 26.0, "flange_width_in": 120.0, "stem_spacing_in": 60.0})
        self.assertAlmostEqual(b.doc.get("ConcreteExtents.TypicalSection.FirstStemLocation"), 30.0)
        _, dt = self.roundtrip(b)
        self.assertAlmostEqual(dt.shape.height, 28.0)
        with self.assertRaises(EbfError):
            b.set_section({"stem_spacing_in": 200.0})          # stems outside the flange
        with self.assertRaises(EbfError):
            b.set_section({"stem_hieght_in": 20})
        hc = BeamFile.open(case("T-Hollow Core Slab"))
        hc.set_section({"slab_thickness_in": 10.0, "core_height_in": 6.0})
        _, dt = self.roundtrip(hc, "hc")
        self.assertAlmostEqual(dt.shape.height, 10.0)
        sp = BeamFile.open(case("T-Spandrel"))
        sp.set_section({"stem_height_in": 72.0, "stem_side": "right"})
        _, dt = self.roundtrip(sp, "sp")
        self.assertAlmostEqual(dt.shape.height, 72.0 + 14.0)   # wall above the ledge + ledge

    def test_concrete_and_topping(self):
        b = BeamFile.open(case("DT 50ft 750"))
        b.set_concrete(fc_psi=6000, fci_psi=4500, unit_weight_pcf=145)
        b.set_topping(thickness_in=2.0, fc_psi=5000)
        _, dt = self.roundtrip(b)
        self.assertEqual((dt.concrete.fc, dt.concrete.fci, dt.concrete.unit_weight), (6000.0, 4500.0, 145.0))
        self.assertAlmostEqual(dt.concrete.Ec, round(33 * 145 ** 1.5 * 6000 ** 0.5, -1))
        self.assertAlmostEqual(dt.topping.thickness, 2.0)
        b.remove_topping()
        _, dt = self.roundtrip(b, "untopped")
        self.assertFalse(dt.topping.thickness)
        with self.assertRaises(EbfError):
            b.set_concrete(fci_psi=7000)

    def test_strand_groups_and_debonding(self):
        b = BeamFile.open(case("DT 50ft 750"))
        i = b.add_strand_group(rows=1, bottom_in=8.0, diameter_in=0.6, pull=0.75)
        self.assertEqual(i, 1)
        self.assertEqual(b.doc.get("Reinforcement.StrandGroups[1].ID"), "11-12")
        b.add_debonding([11, 12], length_ft=4)
        _, dt = self.roundtrip(b)
        self.assertEqual(len(dt.strands), 12)
        self.assertAlmostEqual(dt.strands[10].y, 8.0)
        self.assertAlmostEqual(dt.strands[10].diameter, 0.6)
        self.assertAlmostEqual(dt.strands[11].debond_start, 48.0)
        self.assertAlmostEqual(dt.strands[2].debond_start, 60.0)     # existing debonding kept
        with self.assertRaises(EbfError):
            b.add_debonding([3], length_ft=2)                       # already debonded
        with self.assertRaises(EbfError):
            b.add_debonding([13], length_ft=2)                      # no strand 13
        # a group inserted first shifts the debonded ids
        b.add_strand_group(rows=1, bottom_in=4.0, index=0)
        self.assertEqual(b.doc.get("Reinforcement.Debonding[0].StrandIDs"), [5, 6])
        self.assertEqual(b.doc.get("Reinforcement.Debonding[1].StrandIDs"), [13, 14])
        # fewer rows drops the ids that no longer exist
        b.edit_strand_group(1, rows=1)
        self.assertEqual(b.strand_counts(), [2, 2, 2])
        self.assertEqual(b.doc.list_len("Reinforcement.Debonding"), 1)
        self.assertEqual(b.doc.get("Reinforcement.Debonding[0].StrandIDs"), [5, 6])
        _, dt = self.roundtrip(b, "edited")
        self.assertEqual(len(dt.strands), 6)

    def test_strands_other_sections(self):
        b = BeamFile.open(case("T-Inverted T"))
        b.add_strand_group(rows=1, columns=4, bottom_in=6.0, diameter_in=0.6, left_in=10.0, right_in=10.0)
        _, dt = self.roundtrip(b)
        self.assertEqual(len(dt.strands), 36)
        self.assertEqual([round(s.x, 3) for s in dt.strands[-4:]], [10.0, 16.667, 23.333, 30.0])
        b.remove_strand_group(1)                         # 16 strands, ids 5-20
        self.assertEqual(b.doc.get("Reinforcement.Debonding[0].StrandIDs"), [6, 8, 11, 13])
        _, dt = self.roundtrip(b, "removed")
        self.assertEqual(len(dt.strands), 20)
        with self.assertRaises(EbfError):
            b.add_strand_group(rows=1, columns=2, bottom_in=50.0, left_in=4, right_in=4)   # above the section

    def test_reshaping_a_group_keeps_debonded_strands(self):
        b = BeamFile.open(case("T-Inverted T"))      # debonded 22, 24, 27, 29 in group 2 (ids 21-30, 10 columns)
        b.edit_strand_group(2, columns=8, left_in=11.5, right_in=11.5)
        self.assertEqual(b.doc.get("Reinforcement.Debonding[0].StrandIDs"), [22, 24, 27])   # column 9 is gone
        b.edit_strand_group(0, rows=3)                # 2 more strands before group 2
        self.assertEqual(b.doc.get("Reinforcement.Debonding[0].StrandIDs"), [24, 26, 29])
        self.assertEqual(b.doc.get("Reinforcement.StrandGroups[2].ID"), "23-30")
        _, dt = self.roundtrip(b)
        self.assertEqual(len(dt.strands), 32)
        self.assertEqual([s.id for s in dt.strands if s.debond_start], [24, 26, 29])

    def test_drape(self):
        b = BeamFile.open(case("DT 50ft 750"))
        b.add_drape([9, 10], first_height_in=3.0, first_ft=20, second_ft=30)
        _, dt = self.roundtrip(b)
        self.assertEqual(dt.strands[8].profile, [(0.0, dt.strands[8].y), (240.0, 3.0), (360.0, 3.0), (600.0, dt.strands[8].y)])
        with self.assertRaises(EbfError):
            b.add_drape([7], first_height_in=40.0, first_ft=25)

    def test_rebar_and_mesh(self):
        b = BeamFile.open(case("DT 50ft 750"))
        b.add_rebar("#6", bottom_in=3.0, left_in=35.75, columns=2, right_in=35.75)
        b.add_mesh("horizontal", elevation_in=31.0, spacing_in=12.0, start_in_section_in=6.0, end_in_section_in=6.0,
                   start_in=6.0, end_in=6.0)
        _, dt = self.roundtrip(b)
        bars = [m for m in dt.bars if m.kind != "mesh"]
        mesh = [m for m in dt.bars if m.kind == "mesh"]
        self.assertEqual(len(bars), 2)
        self.assertAlmostEqual(bars[0].area, 0.44)
        self.assertAlmostEqual(bars[0].y, 3.0)
        self.assertEqual(len(mesh), 11)
        self.assertTrue(b.doc.get("Reinforcement.ContainsMild"))
        b.remove_rebar(0)
        b.remove_mesh(0)
        self.assertFalse(b.doc.get("Reinforcement.ContainsMild"))
        with self.assertRaises(EbfError):
            b.add_rebar("#12", bottom_in=3, left_in=3)

    def test_stirrups(self):
        b = BeamFile.open(case("DT 60ft"))
        b.add_stirrup_zone("#3", spacing_in=6.0, length_in=72.0, legs=2)
        _, dt = self.roundtrip(b)
        self.assertEqual(len(dt.stirrup_zones), 1)
        z = dt.stirrup_zones[0]
        self.assertAlmostEqual(z.spacing, 6.0)
        self.assertAlmostEqual(z.av, 0.22)
        self.assertEqual(b.doc.get("Reinforcement.TransverseReinforcement.TransverseEntity[0].Quantity"), 13)
        with self.assertRaises(EbfError):
            b.add_stirrup_zone("#3", spacing_in=6.0, length_ft=40)    # symmetric past midspan

    def test_point_loads_and_moments(self):
        b = BeamFile.open(case("DT 50ft 750"))
        b.add_point_load({"D": 2, "L": 4}, x_ft=12.5)
        b.add_point_moment({"D": 100000 / 12000.0, "L": 200000 / 12000.0}, x_ft=15)
        b.add_line_load({"D": 50, "Lr": 30}, start_ft=10, end_ft=30, eccentricity_in=2.0)
        _, dt = self.roundtrip(b)
        self.assertEqual(len(dt.point_loads), 1)
        self.assertAlmostEqual(dt.point_loads[0].x, 150.0)
        self.assertAlmostEqual(dt.point_loads[0].P["L"], 4000.0)
        self.assertAlmostEqual(dt.point_moments[0].M["D"], 100000.0)
        ll = dt.line_loads[1]
        self.assertEqual((ll.start, ll.end), (120.0, 360.0))
        self.assertAlmostEqual(ll.w_start["D"] * 12, 50.0)
        b.remove_point_load(0)
        b.remove_point_moment(0)
        b.remove_line_load(1)
        _, dt = self.roundtrip(b, "removed")
        self.assertEqual((len(dt.point_loads), len(dt.point_moments), len(dt.line_loads)), (0, 0, 1))
        with self.assertRaises(EbfError):
            b.add_point_load({"X": 1}, x_ft=3)

    def test_bearing_handling_options(self):
        b = BeamFile.open(case("DT 50ft 750"))
        b.set_bearing("both", offset_in=6.0, length_in=4.0)
        b.set_handling("erection", include=True, left_ft=3, multiplier=1.3)
        b.set_load_options(pattern_live=True, self_weight_multiplier=1.1)
        b.set_strand_pull(0.75)
        _, dt = self.roundtrip(b)
        self.assertEqual((dt.bearing_start, dt.bearing_end), (6.0, 6.0))   # each from its own end
        self.assertTrue(dt.erection.include)
        self.assertAlmostEqual(dt.erection.left_lift, 36.0)
        self.assertAlmostEqual(dt.erection.multiplier, 1.3)
        self.assertTrue(dt.pattern_live)
        self.assertAlmostEqual(dt.self_weight_multiplier, 1.1)
        self.assertAlmostEqual(dt.strands[0].pull, 0.75)

    def test_combinations_and_losses(self):
        b = BeamFile.open(case("DT 50ft 750"))
        b.add_load_combination("strength", "1.4D only", {"D": 1.4})
        b.edit_load_combination("service", label="1.0D + 1.0L", factors={"L": 0.8})
        b.set_losses(method="manual", initial=0.10, final=0.12)
        _, dt = self.roundtrip(b)
        labels = [c.label for c in dt.criteria.strength_combos]
        self.assertIn("1.4D only", labels)
        self.assertEqual(dt.criteria.strength_combos[labels.index("1.4D only")].factors, {"D": 1.4})
        svc = {c.label: c for c in dt.criteria.service_combos}
        self.assertAlmostEqual(svc["1.0D + 1.0L"].factors["L"], 0.8)
        self.assertEqual(dt.criteria.losses.method, "MANUAL")
        self.assertAlmostEqual(dt.criteria.losses.manual_final, 0.12)
        b.remove_load_combination("strength", label="1.4D only")
        self.assertNotIn("1.4D only", [c["label"] for c in b.summary()["combinations"]["strength"]])

    def test_dap_and_ledge(self):
        b = BeamFile.open(case("DT 50ft 750"))
        b.set_dap("start", length_in=8.0, height_in=16.0)
        p = b.save(self.out())
        raw = EbfDocument.open(p)
        self.assertTrue(raw.get("StructuralModel.Dap.Dapped"))
        self.assertTrue(raw.get("StructuralModel.Dap.StartDap.DapEnd"))
        self.assertFalse(raw.get("StructuralModel.Dap.EndDap.DapEnd"))
        try:
            dt = load_ebf(p)                    # the solver reads the dap (dap checks module)...
            self.assertTrue(dt is not None)
        except NotImplementedError as e:        # ...or refuses dapped ends until it has one
            self.assertIn("dap", str(e))
        b.remove_dap("both")
        self.assertFalse(b.doc.get("StructuralModel.Dap.Dapped"))
        it = BeamFile.open(case("T-Inverted T"))
        it.set_ledge_options({"vu_left_kips": 40, "cover_in": 1.5, "closed_ties": False})
        self.assertEqual(it.doc.get("StructuralModel.Ledge.VuLeft"), 40000.0)
        _, dt = self.roundtrip(it)
        with self.assertRaises(EbfError):
            it.set_ledge_options({"bogus": 1})
        with self.assertRaises(EbfError):
            b.set_dap("start", length_in=8.0, height_in=40.0)

    def test_templates_used_for_empty_lists(self):
        b = BeamFile.open(case("DT 48ft pull75 fci4500"))       # no debonding, no draping
        self.assertEqual(b.doc.list_len("Reinforcement.Debonding"), 0)
        b.add_debonding([1, 2], length_in=30)
        b.add_drape([7, 8], first_height_in=4.0, first_ft=24)
        _, dt = self.roundtrip(b)
        self.assertAlmostEqual(dt.strands[0].debond_start, 30.0)
        self.assertEqual(len(dt.strands[6].profile), 3)

    def test_apply_and_summary(self):
        b = BeamFile.open(case("DT 50ft 750"))
        res = b.apply([
            {"op": "set_span_ft", "value": 55},
            {"op": "set_uniform_load", "loads_plf": {"L": 600}},
            {"op": "add_point_load", "x_ft": 20, "loads_kips": {"D": 1.5}},
            {"op": "set", "path": "DesignCriteria.Properties.DesignNumber", "value": "T99"},
            {"op": "add", "path": "DesignCriteria.ServiceCombinations", "value": {"Label": "test", "D": 1.0}},
        ])
        self.assertEqual(res[2], 0)
        s = b.summary()
        self.assertEqual(s["length_ft"], 55.0)
        self.assertEqual(s["line_loads"][0]["start_plf"]["L"], 600.0)
        self.assertEqual(s["point_loads"][0]["kips"], {"D": 1.5})
        self.assertEqual(s["combinations"]["service"][-1]["label"], "test")
        json.dumps(s)
        with self.assertRaises(EbfError):
            b.apply([{"op": "no_such_op"}])
        with self.assertRaises(EbfError):
            b.apply([{"op": "set_span_ft", "valu": 3}])

    def test_schema_lists_every_operation(self):
        s = schema()
        names = {o["op"] for o in s["operations"]}
        for n in ("set_span_ft", "set_section", "add_strand_group", "add_debonding", "add_drape", "add_rebar",
                  "add_mesh", "add_stirrup_zone", "add_point_load", "add_point_moment", "add_line_load", "set_bearing",
                  "set_handling", "set_dap", "set_ledge_options", "add_load_combination", "set_losses"):
            self.assertIn(n, names)
        json.dumps(s)

    def test_every_case_summarises(self):
        for p in sorted(glob.glob(os.path.join(CASES, "*.ebf"))):
            with self.subTest(file=os.path.basename(p)):
                b = BeamFile.open(p)
                s = b.summary()
                self.assertGreater(s["strand_count"], 0)
                json.dumps(s)
                dt = load_ebf(p)              # the API's section size agrees with the solver's shape
                g = dt.shape.geometry()
                self.assertAlmostEqual(b.section_height_in(), dt.shape.height, places=6)
                self.assertAlmostEqual(b.section_width_in(), g.xmax - g.xmin, places=6)
                self.assertEqual(b.strand_count(), len(dt.strands))


class Cli(TempDirCase):
    def run_cli(self, *args):
        r = subprocess.run([sys.executable, "-m", "ebf_api", *args], cwd=ROOT, capture_output=True, text=True)
        return r.returncode, r.stdout, r.stderr

    def test_cli(self):
        rc, out, _ = self.run_cli("get", case("DT 50ft 750"), "ConcreteExtents.Length")
        self.assertEqual((rc, json.loads(out)), (0, 600.0))
        rc, out, _ = self.run_cli("schema")
        self.assertIn("add_strand_group", out)
        edits = os.path.join(self.tmp, "edits.json")
        with open(edits, "w") as f:
            json.dump([{"op": "set_span_ft", "value": 60}, {"op": "set_live_load_plf", "value": 500}], f)
        o = self.out()
        rc, out, err = self.run_cli("apply", case("DT 50ft 750"), edits, "-o", o)
        self.assertEqual(rc, 0, err)
        rc, out, _ = self.run_cli("diff", case("DT 60ft"), o)
        self.assertEqual(out.strip(), "")            # same edits Eriksson made for DT 60ft
        rc, out, _ = self.run_cli("set", o, "StructuralModel.PatternLiveLoads", "true")
        self.assertEqual(rc, 0)
        self.assertTrue(EbfDocument.open(o).get("StructuralModel.PatternLiveLoads"))
        rc, out, err = self.run_cli("set", o, "ConcreteExtents.Length", "abc")
        self.assertEqual(rc, 2)
        rc, out, _ = self.run_cli("summary", o)
        self.assertEqual(json.loads(out)["length_ft"], 60.0)


if __name__ == "__main__":
    unittest.main()
