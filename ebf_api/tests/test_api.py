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
from dt_solver.ebf_import import load_ebf, strands_from  # noqa: E402

CASES = os.path.join(ROOT, "verification", "cases")


def read_bytes(path):
    with open(path, "rb") as f:
        return f.read()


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
        before = b.to_bytes()
        with self.assertRaises(EbfError):             # a third row at y=17 in, x=2 in is beside the stem
            b.edit_strand_group(0, rows=3)
        self.assertEqual(b.to_bytes(), before)
        b.edit_strand_group(0, columns=3, right_in=2.0)   # 2 more strands before group 2
        self.assertEqual(b.doc.get("Reinforcement.Debonding[0].StrandIDs"), [24, 26, 29])
        g2 = b.summary()["strand_groups"][2]
        self.assertEqual((g2["ids"], g2["first_id"], g2["last_id"]), ("23-30", 23, 30))   # computed, not stored
        # every group's text is rewritten: Eriksson numbers a group's strands from its ID text (probed)
        self.assertEqual(b.doc.get("Reinforcement.StrandGroups[2].ID"), "23-30")
        self.assertFalse([w for w in b.check() if "ID text" in w])
        self.assertEqual(b.doc.get("Reinforcement.StrandGroups[0].ID"), "1-6")     # edited group: rewritten
        st = b.strands()
        self.assertEqual(len(st), 32)
        self.assertEqual([s["id"] for s in st if s["debonded"]], [24, 26, 29])
        self.assertEqual({s["group"] for s in st if s["id"] in (23, 30)}, {2})
        self.assertEqual((st[0]["x_in"], st[0]["y_in"]), (2.0, 2.0))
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
        b = BeamFile.open(case("DT 50ft 750"))              # 32 in deep, 2 in flange
        r = b.set_dap("start", length_in=8.0, recess_height_in=14.0)
        self.assertEqual(r, {"recess_height_in": 14.0, "nib_height_in": 18.0})
        self.assertEqual(b.doc.get("StructuralModel.Dap.StartDap.Height"), 14.0)   # Eriksson: recess height
        b.set_dap("end", length_in=8.0, nib_height_in=16.0, deck_held_back=True)   # 32 - 2 - 16 = 14
        self.assertEqual(b.doc.get("StructuralModel.Dap.EndDap.Height"), 14.0)
        self.assertEqual(b.summary()["dap"]["end"]["nib_height_in"], 16.0)
        with self.assertRaises(EbfError):
            b.set_dap("start", length_in=8.0, recess_height_in=14.0, nib_height_in=18.0)  # one or the other
        with self.assertRaises(EbfError):
            b.set_dap("start", length_in=8.0, recess_height_in=31.0)    # into the flange
        b.remove_dap("end")
        p = b.save(self.out())
        raw = EbfDocument.open(p)
        self.assertTrue(raw.get("StructuralModel.Dap.Dapped"))
        self.assertTrue(raw.get("StructuralModel.Dap.StartDap.DapEnd"))
        self.assertFalse(raw.get("StructuralModel.Dap.EndDap.DapEnd"))
        try:
            dt = load_ebf(p)                    # the solver reads the dap (dap checks module)...
            self.assertTrue(dt is not None)
            from dt_solver.checks import dap as dapmod
            opts = dapmod.from_ebf(raw.plain(raw.root), dt)
            self.assertEqual(opts.start.height, 14.0)
            self.assertEqual(dapmod.nib_depth(dt.shape, opts.start), 18.0)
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
            b.set_dap("start", length_in=8.0, recess_height_in=40.0)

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
                laid = strands_from(b.doc.get("Reinforcement.StrandGroups"), dt.shape)
                self.assertEqual(b.strand_count(), len(laid))
                # strands on / too near a face are left out of the analysis (dt_solver README item 24) and
                # reported by check()
                out = len(laid) - len(dt.strands)
                self.assertGreaterEqual(out, 0)
                self.assertEqual(out > 0, any("d/(2 sqrt 2)" in w for w in b.check()))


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
        rc, out, err = self.run_cli("set", o, "StructuralModel.PatternLiveLoads", "true")
        self.assertEqual(rc, 2)                      # set needs -o or --in-place, like apply
        self.assertIn("--in-place", err)
        rc, out, _ = self.run_cli("set", o, "StructuralModel.PatternLiveLoads", "true", "--in-place", "--backup")
        self.assertEqual(rc, 0)
        self.assertTrue(EbfDocument.open(o).get("StructuralModel.PatternLiveLoads"))
        self.assertTrue(os.path.exists(o + ".bak"))
        rc, out, err = self.run_cli("set", o, "ConcreteExtents.Length", "abc", "--in-place")
        self.assertEqual(rc, 2)
        rc, out, _ = self.run_cli("set", o, "DesignCriteria.Properties.DesignNumber", "007", "--in-place")
        self.assertEqual(rc, 0)
        self.assertEqual(EbfDocument.open(o).get("DesignCriteria.Properties.DesignNumber"), "007")   # raw text
        rc, out, _ = self.run_cli("summary", o)
        self.assertEqual(json.loads(out)["length_ft"], 60.0)

    def test_cli_writes_only_when_told_and_reads_stdin(self):
        src = case("DT 50ft 750")
        rc, out, err = self.run_cli("ops", src, '[{"op": "set_span_ft", "value": 60}]')
        self.assertEqual(rc, 2)
        self.assertIn("nothing would be written", err)
        rc, out, err = self.run_cli("ops", src, '[{"op": "set_span_ft", "value": 60}]', "--dry-run")
        self.assertEqual(rc, 0, err)
        self.assertIn("ConcreteExtents.Length", out)
        o = self.out("stdin")
        r = subprocess.run([sys.executable, "-m", "ebf_api", "apply", src, "-", "-o", o], cwd=ROOT,
                           input='﻿[{"op": "set_span_ft", "value": 60}]', capture_output=True, text=True,
                           encoding="utf-8")
        self.assertEqual(r.returncode, 0, r.stderr)
        self.assertEqual(EbfDocument.open(o).get("ConcreteExtents.Length"), 720.0)
        rc, out, err = self.run_cli("ops", src, '[{"op": "set", "value": 3}]', "-o", o)
        self.assertEqual(rc, 2)
        self.assertIn("missing key 'path'", err)
        rc, out, err = self.run_cli("ops", src, '[{"op": "add_point_load"}]', "-o", o)
        self.assertEqual(rc, 2)
        self.assertIn("loads_kips", err)
        rc, out, err = self.run_cli("ops", src, "[{op: set}]", "-o", o)
        self.assertEqual(rc, 2)
        self.assertIn("not valid JSON", err)
        rc, out, err = self.run_cli("ops", src, '[{"op": "set_span_ft", "value": 60, "bogus": 1}]', "-o", o)
        self.assertEqual(rc, 2)
        self.assertIn("bogus", err)


class ReviewFixes(TempDirCase):
    """One test per reviewer finding."""

    def assert_unchanged(self, b, fn):
        before = b.to_bytes()
        with self.assertRaises(EbfError):
            fn()
        self.assertEqual(b.to_bytes(), before)

    def test_failed_ops_leave_the_file_untouched(self):
        b = BeamFile.open(case("DT 50ft 750"))
        self.assert_unchanged(b, lambda: b.add_strand_group(rows=1, bottom_in=100))
        self.assert_unchanged(b, lambda: b.edit_strand_group(0, rows=20))
        self.assert_unchanged(b, lambda: b.set_section({"stem_spacing_in": 200}))
        self.assert_unchanged(b, lambda: b.add_load_combination("service", "x", {"D": 9}))
        self.assert_unchanged(b, lambda: b.apply([{"op": "set_span_ft", "value": 40}, {"op": "bogus"}]))
        self.assert_unchanged(b, lambda: b.set_concrete(fc_psi=6000, ec_psi=5))
        self.assert_unchanged(b, lambda: b.add_rebar("#5", bottom_in=3.0, left_in=10.0))   # in the air under the flange
        self.assert_unchanged(b, lambda: b.add_mesh("vertical", elevation_in=10.0, spacing_in=6.0))
        self.assertEqual(b.to_bytes(), read_bytes(case("DT 50ft 750")))

    def test_l_beam_stem_eccentricity_follows_the_geometry(self):
        b = BeamFile.open(case("T-L Beam"))           # flange 32, stem 24, stemLocation 0 -> 4.0 (as Eriksson saved)
        self.assertEqual(b.summary()["section"]["stem_eccentricity_in"], 4.0)
        b.set_section({"flange_width_in": 36.0})
        self.assertEqual(b.doc.get("ConcreteExtents.TypicalSection.StemEccentricity"), 6.0)
        b.set_section({"stem_location_in": 2.0})
        self.assertEqual(b.doc.get("ConcreteExtents.TypicalSection.StemEccentricity"), 4.0)
        self.assertEqual(b.doc.get("ConcreteExtents.Sections[0].iEnd.FlangeWidth"), 36.0)   # end sections synced
        self.roundtrip(b)
        with self.assertRaises(EbfError):
            b.set_section({"stem_eccentricity_in": 3.0})      # derived, not an input
        with self.assertRaises(EbfError):
            b.set_section({"stem_location_in": 20.0})         # stem off the flange
        with self.assertRaises(EbfError):
            # centred: StemEccentricity 0, which Eriksson re-derives as 6 + 6 = 12 on opening (README 31)
            b.set_section({"stem_location_in": 6.0})
        self.assertEqual(b.doc.get("ConcreteExtents.TypicalSection.StemEccentricity"), 4.0)
        b.set_section({"center_stem": True})
        self.assertEqual(b.doc.get("ConcreteExtents.TypicalSection.StemEccentricity"), 0.0)

    def test_section_change_updates_dependents(self):
        b = BeamFile.open(case("DT 50ft mesh"))      # flange mesh at 31 (H 32), stem mesh at x 35.75
        b.set_section({"stem_height_in": 26.0, "flange_width_in": 120.0, "stem_spacing_in": 60.0})
        self.assertEqual(b.doc.get("ConcreteExtents.Topping.Width"), 120.5)      # 143.5 + 0.5 joint -> 120 + 0.5
        self.assertEqual(b.doc.get("Reinforcement.Mesh[0].Elevation"), 27.0)       # 1 in below the top
        self.assertEqual(b.doc.get("Reinforcement.Mesh[1].Elevation"), 30.0)       # first stem centre
        self.assertEqual(b.doc.get("ConcreteExtents.Sections[0].iEnd.StemHeight"), 26.0)
        self.assertEqual([w for w in b.check() if "outside" in w], [])
        self.roundtrip(b)
        st = BeamFile.open(case("DT 50ft 750"))
        self.assertTrue(st.doc.get("ConcreteExtents.TypicalSection.MultipleLegs"))
        st.set_section({"stem_count": 1})                              # a single tee
        self.assertFalse(st.doc.get("ConcreteExtents.TypicalSection.MultipleLegs"))
        self.assertEqual(st.doc.get("ConcreteExtents.TypicalSection.FirstStemLocation"), 71.75)
        dt = BeamFile.open(case("DT 50ft 750"))
        dt.add_rebar("#6", bottom_in=20.0, left_in=35.75)
        warnings = dt.set_section({"stem_height_in": 16.0})          # the bar is now above the section
        self.assertTrue(any(w.startswith("rebar 0:") for w in warnings), warnings)

    def test_check_catches_what_a_span_change_leaves_behind(self):
        b = BeamFile.open(case("DT 50ft 750"))
        b.add_line_load({"D": 10}, start_ft=0, end_ft=45)
        b.add_rebar("#5", bottom_in=3.0, left_in=35.75, start_ft=30, end_ft=2)
        b.add_stirrup_zone("#3", spacing_in=6.0, start_ft=2, length_ft=20)
        z = b.add_stirrup_zone("#3", spacing_in=12.0, start_ft=2, length_ft=10, from_end=True, symmetric=False)
        zs = b.summary()["stirrups"]["zones"][z]
        self.assertEqual((zs["x_from_in"], zs["x_to_in"]), (600.0 - 24.0 - 120.0, 600.0 - 24.0))
        self.assertEqual(b.check(), [])
        b.set_span_ft(30)
        w = " | ".join(b.check())
        for text in ("line load", "rebar 0: runs from 360 to 336", "is symmetric but runs past midspan"):
            self.assertIn(text, w)
        b2 = BeamFile.open(case("DT 50ft 750"))
        b2.apply([{"op": "set", "path": "StructuralModel.Bearing.StartBearing.Location.Location", "value": 400.0},
                  {"op": "set", "path": "Reinforcement.StrandGroups[0].BottomRowLocation.Location", "value": 40.0}])
        w = " | ".join(b2.check())
        self.assertIn("start bearing", w)
        self.assertIn("strand group 0", w)
        self.assertIn("outside the concrete", w)

    def test_outside_concrete_without_the_inclusion_rule(self):
        # when dt_solver's d / (2 sqrt 2) rule cannot be evaluated, a strand outside the concrete is still reported
        # (centre test) - not silently dropped
        import dt_solver.ebf_import as imp
        from unittest import mock
        b = BeamFile.open(case("DT 50ft 750"))
        b.apply([{"op": "set", "path": "Reinforcement.StrandGroups[0].BottomRowLocation.Location", "value": 40.0}])
        with mock.patch.object(imp, "strands_in_concrete", side_effect=RuntimeError("unreadable")):
            w = " | ".join(b.check())
        self.assertIn("strand group 0", w)
        self.assertIn("outside the concrete", w)
        b2 = BeamFile.open(case("DT 50ft 750"))
        with mock.patch.object(imp, "strands_in_concrete", side_effect=RuntimeError("unreadable")):
            self.assertFalse([m for m in b2.check() if "outside the concrete" in m])

    def test_set_span_scale(self):
        b = BeamFile.open(case("DT 50ft 750"))
        b.add_point_load({"D": 1}, x_ft=25)
        b.add_stirrup_zone("#3", spacing_in=6.0, start_ft=2, length_ft=10)
        b.set_span_ft(60, scale=True)
        s = b.summary()
        self.assertAlmostEqual(s["point_loads"][0]["x_in"], 360.0)
        z = s["stirrups"]["zones"][0]
        self.assertAlmostEqual(z["start_in"], 28.8)
        self.assertEqual((z["quantity"], z["length_in"]), (25, 144.0))
        self.assertEqual(b.check(), [])

    def test_new_items_do_not_inherit_loads_or_factors(self):
        b = BeamFile.open(case("DT 50ft 750"))
        last = b.doc.get("DesignCriteria.ServiceCombinations[-1]")
        self.assertTrue(last["E"] != 0 or not last["IncludeCombination"])   # what a clone would have copied
        i = b.doc.add("DesignCriteria.ServiceCombinations", values={"Label": "test", "D": 1.0})
        c = b.doc.get(f"DesignCriteria.ServiceCombinations[{i}]")
        self.assertEqual((c["D"], c["L"], c["E"], c["IncludeCombination"]), (1.0, 0.0, 0.0, True))
        j = b.add_load_combination("service", "1.0D + 0.5L", {"D": 1.0, "L": 0.5})
        c = b.doc.get(f"DesignCriteria.ServiceCombinations[{j}]")
        self.assertEqual((c["E"], c["W"], c["IncludeCombination"]), (0.0, 0.0, True))
        k = b.doc.add("StructuralModel.ConcentratedLoads")
        self.assertEqual(b.summary()["point_loads"][k]["kips"], {})

    def test_line_load_labels_are_unique(self):
        b = BeamFile.open(case("DT 50ft 750"))
        b.add_line_load({"D": 10})
        b.add_line_load({"D": 20})
        b.remove_line_load(1)
        b.add_line_load({"D": 30})
        ids = [d["id"] for d in b.summary()["line_loads"]]
        self.assertEqual(len(ids), len(set(ids)), ids)
        with self.assertRaises(EbfError):
            b.add_line_load({"D": 1}, label=ids[0])

    def test_stirrup_quantity_is_whole_stirrups(self):
        b = BeamFile.open(case("DT 60ft"))
        i = b.add_stirrup_zone("#3", spacing_in=6.0, length_in=75.0)
        z = b.doc.get(f"Reinforcement.TransverseReinforcement.TransverseEntity[{i}]")
        self.assertEqual((z["Quantity"], z["ZoneLength"]), (13, 72.0))
        b.edit_stirrup_zone(i, spacing_in=8.0)                     # keeps the length, re-fits
        z = b.doc.get(f"Reinforcement.TransverseReinforcement.TransverseEntity[{i}]")
        self.assertEqual((z["Quantity"], z["ZoneLength"]), (10, 72.0))
        b.edit_stirrup_zone(i, quantity=5)
        self.assertEqual(b.doc.get(f"Reinforcement.TransverseReinforcement.TransverseEntity[{i}].ZoneLength"), 32.0)

    def test_low_level_set_is_checked(self):
        b = BeamFile.open(case("DT 50ft 750"))
        self.assert_unchanged(b, lambda: b.doc.set("Reinforcement.StrandGroups[0].StrandDiameter", 9))
        self.assert_unchanged(b, lambda: b.doc.set("Reinforcement.StrandGroups[0].RowQuantity", 0))
        self.assert_unchanged(b, lambda: b.doc.set("ConcreteExtents.Length", -5.0))
        self.assert_unchanged(b, lambda: b.doc.set("StructuralModel.SHOptions.StrippingConfiguration.PickPoints", 3))
        b.doc.set("Reinforcement.Debonding[0].StrandIDs", [3, 3])
        self.assertTrue(any("StrandIDs" in p for p in b.doc.validate()))
        b.doc.set("Reinforcement.Debonding[0].StrandIDs", [3, 40])
        self.assertTrue(any("beyond" in w for w in b.check()))

    def test_concrete_modulus_and_lightweight(self):
        b = BeamFile.open(case("DT 50ft 750"))
        b.set_concrete(fc_psi=5000, fci_psi=3500, unit_weight_pcf=150)    # as Eriksson stores them
        self.assertEqual((b.doc.get("DesignCriteria.Concrete.Precast.Ec"), b.doc.get("DesignCriteria.Concrete.Precast.Eci")),
                         (4286830.0, 3586620.0))
        b.set_concrete(unit_weight_pcf=115, concrete_type="sand_lightweight")
        pre = b.doc.get("DesignCriteria.Concrete.Precast")
        self.assertEqual((pre["ConcreteType"], pre["CalculatedLambda"], pre["LambdaCalculationMethod"]), (1, 0.85, 0))
        b.set_concrete(lambda_value=0.8)
        pre = b.doc.get("DesignCriteria.Concrete.Precast")
        self.assertEqual((pre["UserDefinedLambda"], pre["LambdaCalculationMethod"]), (0.8, 1))
        self.assertEqual(b.summary()["concrete"]["lambda"], 0.8)
        _, dt = self.roundtrip(b)
        self.assertAlmostEqual(dt.concrete.unit_weight, 115.0)

    def test_calculated_topping_width(self):
        it = BeamFile.open(case("T-Inverted T"))      # calculated width 72 = 16 x 3 + 24
        self.assertEqual(it._calculated_topping_width(), 72.0)
        it.set_topping(thickness_in=4.0)
        self.assertEqual(it.doc.get("ConcreteExtents.Topping.Width"), 88.0)
        lb = BeamFile.open(case("T-L Beam"))          # 42 = 6 x 3 + 24
        self.assertEqual(lb._calculated_topping_width(), 42.0)
        lb.set_topping(thickness_in=4.0)
        self.assertEqual(lb.doc.get("ConcreteExtents.Topping.Width"), 48.0)
        lb.doc.set("ConcreteExtents.Topping.Width", 60.0)
        self.assertTrue(any("calculated" in w for w in lb.check()))

    def test_bom_and_escapes(self):
        data = read_bytes(case("DT 50ft 750"))
        d = EbfDocument.from_bytes(b"\xef\xbb\xbf" + data)
        self.assertEqual(d.get("ConcreteExtents.Length"), 600.0)
        self.assertEqual(d.to_bytes(), b"\xef\xbb\xbf" + data)
        src = read_bytes(os.path.join(ROOT, "ebf_api", "document.py"))
        self.assertTrue(all(c < 128 for c in src), "document.py must be plain ASCII (escapes, no raw characters)")
        d.set("DesignCriteria.Properties.Description", "a b c\u0085")
        self.assertIn('a\\u2028b\\u2029c\\u0085', d.to_json_text())

    def test_strand_group_details(self):
        b = BeamFile.open(case("DT 50ft 750"))
        with self.assertRaises(EbfError):
            b.edit_strand_group(0, left_in=3.0)        # a double-tee group sits at the stems
        st = b.strands()
        self.assertEqual(len(st), 10)
        self.assertEqual(sum(s["debonded"] for s in st), len({i for d in b.summary()["debonding"] for i in d["strand_ids"]}))
        it = BeamFile.open(case("T-Inverted T"))
        i = it.add_strand_group(rows=1, columns=4, bottom_in=6.0, diameter_in=0.6, left_in=10.0, column_spacing_in=5.0)
        g = it.summary()["strand_groups"][i]
        self.assertEqual(g["right_in"], 40.0 - 10.0 - 15.0)
        self.assertEqual([s["x_in"] for s in it.strands()[-4:]], [10.0, 15.0, 20.0, 25.0])

    def test_one_point_drape_and_edit_ops(self):
        b = BeamFile.open(case("DT 50ft 750"))
        i = b.add_drape([9, 10], first_height_in=3.0, first_ft=25)
        self.assertEqual(b.doc.get(f"Reinforcement.Draping[{i}].SecondLocation.Datum"), 1)   # as Eriksson
        b.edit_drape(i, second_ft=30, second_height_in=3.0)
        self.assertEqual(b.summary()["draping"][i]["second_x_in"], 360.0)
        b.edit_drape(i, one_point=True)
        self.assertEqual(b.summary()["draping"][i]["points"], 1)
        b.edit_debonding(0, length_ft=3)
        self.assertEqual(b.summary()["debonding"][0]["start_in"], 36.0)
        p = b.add_point_load({"D": 2}, x_ft=10, label="P1")
        b.edit_point_load(p, x_ft=12, loads_kips={"L": 3})
        pl = b.summary()["point_loads"][p]
        self.assertEqual((pl["x_in"], pl["kips"]), (144.0, {"D": 2.0, "L": 3.0}))
        b.edit_point_load(p, loads_kips={"L": 1}, replace_loads=True)
        self.assertEqual(b.summary()["point_loads"][p]["kips"], {"L": 1.0})
        m = b.add_point_moment({"D": 5}, x_ft=10)
        b.edit_point_moment(m, x_ft=11)
        self.assertEqual(b.summary()["point_moments"][m]["x_in"], 132.0)
        k = b.add_line_load({"D": 50}, start_ft=10, end_ft=30)
        b.edit_line_load(k, end_ft=40, eccentricity_in=3.0, loads_plf={"L": 20})
        ll = b.summary()["line_loads"][k]
        self.assertEqual((ll["end_x_in"], ll["eccentricity_in"], ll["start_plf"]), (480.0, 3.0, {"D": 50.0, "L": 20.0}))
        r = b.add_rebar("#5", bottom_in=3.0, left_in=35.75)
        b.edit_rebar(r, size="#6", bottom_in=4.0, end_anchor="hook90")
        rb = b.summary()["rebar"][r]
        self.assertEqual((rb["size"], rb["bottom_row_height_in"], rb["end_anchor"], rb["left_in"]), ("#6", 4.0, "hook90", 35.75))
        me = b.add_mesh("horizontal", elevation_in=31.0, spacing_in=12.0, start_in_section_in=6.0, end_in_section_in=6.0)
        b.edit_mesh(me, spacing_in=6.0, wire="D2.9")
        ms = b.summary()["mesh"][me]
        self.assertEqual((ms["spacing_in"], ms["wire"], ms["cross_wire"]), (6.0, "D2.9", "D2.9"))
        self.roundtrip(b)

    def test_criteria_ops(self):
        b = BeamFile.open(case("DT 50ft 750"))
        b.set_allowable_stresses(service_tension_class_u=6.0, transfer_support="simply_supported",
                                 transfer_end_zone="double_transfer_length", deflection_limit=360)
        sr = b.doc.get("DesignCriteria.ServiceabilityRequirements")
        self.assertEqual((sr["Service"]["TensionClassULimit"], sr["Transfer"]["SupportType"],
                          sr["Transfer"]["EndZoneLength"], sr["DeflectionLimit"]), (6.0, 0, 1, 360.0))
        b.set_resistance_factors(shear=0.7)
        self.assertEqual(b.doc.get("DesignCriteria.ResistanceFactors.Shear"), 0.7)
        b.set_dap("both", length_in=8.0, recess_height_in=14.0, assumed_bar_diameter_in=0.75, thin_webbed=True)
        self.assertEqual((b.doc.get("StructuralModel.Dap.AssumedBarDiameter"),
                          b.doc.get("StructuralModel.Dap.ThinWebbedMember")), (0.75, True))
        b.set_losses(cure="accelerated")
        self.assertEqual(b.summary()["losses"]["cure"], "accelerated")
        with self.assertRaises(EbfError):
            b.set_allowable_stresses(transfer_support="sideways")
        self.roundtrip(b)

    def test_schema_has_enums_and_help(self):
        s = schema()
        self.assertIn("transfer_support", s["enums"])
        self.assertIn("stirrup_shapes", s["enums"])
        self.assertIn("downward", s["load_cases"]["Ws"])   # Eriksson applies suction with the sign entered
        names = {o["op"] for o in s["operations"]}
        for n in ("edit_point_load", "edit_line_load", "edit_rebar", "edit_mesh", "edit_stirrup_zone",
                  "edit_debonding", "edit_drape", "set_allowable_stresses", "set_resistance_factors",
                  "edit_point_moment"):
            self.assertIn(n, names)
        dap = next(o for o in s["operations"] if o["op"] == "set_dap")
        self.assertIn("RECESS", dap["description"])
        self.assertEqual({p["name"] for p in dap["params"]} >= {"recess_height_in", "nib_height_in"}, True)


if __name__ == "__main__":
    unittest.main()
