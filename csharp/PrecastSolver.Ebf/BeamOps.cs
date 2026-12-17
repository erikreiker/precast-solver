// beam.py: the operation registry (OPS, filled by the @op decorator in definition order) and schema().
// Each entry carries what Python reads from the method's signature (parameter names, annotation type names,
// defaults) and from the decorator (description, parameter help), and an invoker that calls the C# method.
using System;
using System.Collections.Generic;
using System.Linq;

namespace PrecastSolver.Ebf
{
    public sealed class OpParam
    {
        public string Name { get; }
        public string Type { get; }
        public bool Required { get; }
        public object? Default { get; }
        public string? Help { get; internal set; }

        internal OpParam(string name, string type, bool required, object? dflt)
        {
            Name = name; Type = type; Required = required; Default = dflt;
        }
    }

    public sealed class OpInfo
    {
        public string Name { get; }
        public string Description { get; }
        public IReadOnlyList<OpParam> Params { get; }
        readonly Func<BeamFile, PyArg[], object?> _invoke;

        internal OpInfo(string name, string description, OpParam[] prms, Func<BeamFile, PyArg[], object?> invoke)
        {
            Name = name; Description = description; Params = prms; _invoke = invoke;
        }

        /// <summary>fn(self, **kwargs): parameters not in kwargs take their defaults; a missing required one is
        /// Python's TypeError. The keys must already be known parameter names.</summary>
        public object? Call(BeamFile b, PyDict kwargs)
        {
            var missing = Params.Where(p => p.Required && !kwargs.Has(p.Name)).Select(p => "'" + p.Name + "'").ToList();
            if (missing.Count > 0)
            {
                string names = missing.Count == 1 ? missing[0]
                    : missing.Count == 2 ? missing[0] + " and " + missing[1]
                    : string.Join(", ", missing.Take(missing.Count - 1)) + ", and " + missing[missing.Count - 1];
                throw new PyTypeError($"BeamFile.{Name}() missing {missing.Count} required positional argument"
                                      + (missing.Count == 1 ? "" : "s") + ": " + names);
            }
            var args = Params.Select(p => kwargs.Has(p.Name) ? PyArg.From(kwargs[p.Name]) : default).ToArray();
            return _invoke(b, args);
        }
    }

    public static partial class Beam
    {
        static OpParam R(string name, string type) => new OpParam(name, type, true, null);
        static OpParam O(string name, string type, object? dflt = null) => new OpParam(name, type, false, dflt);

        static readonly List<OpInfo> _ops = new List<OpInfo>();

        static void Op(string name, string description, OpParam[] prms, Func<BeamFile, PyArg[], object?> invoke,
                       params (string param, string help)[] help)
        {
            foreach (var (pn, h) in help)
            {
                var p = prms.FirstOrDefault(x => x.Name == pn);
                if (p != null) p.Help = h;
            }
            _ops.Add(new OpInfo(name, description, prms, invoke));
        }

        /// <summary>OPS: the high-level operations by name, in definition order.</summary>
        public static IReadOnlyList<OpInfo> Ops { get { EnsureOps(); return _ops; } }

        public static OpInfo? FindOp(string name) => Ops.FirstOrDefault(o => o.Name == name);

        static readonly object _lock = new object();
        static volatile bool _ready;

        static void EnsureOps()
        {
            if (_ready) return;   // published only once Register() has finished (no half-built list seen by another thread)
            lock (_lock)
            {
                if (!_ready) { Register(); _ready = true; }
            }
        }

        const string F_ = "float", B_ = "bool", I_ = "int", S_ = "str", D_ = "dict", L_ = "list";

        static void Register()
        {
            // ================================================================ geometry
            Op("set_span_ft",
               "Set the member length (span between member ends) in feet. Bearings, lifts, dap and debonding stay "
               + "measured from their ends. scale=false (default): items measured from the start keep their position "
               + "(check() then reports anything past the new end). scale=true: loads, drape points, stirrup zones and "
               + "rebar start / end positions measured along the member are stretched in proportion.",
               new[] { R("value", F_), O("scale", B_, false) },
               (b, a) => { b.SetSpanFt(a[0], a[1]); return null; },
               ("value", "new length, ft"), ("scale", "stretch along-member positions in proportion (default false)"));
            Op("set_length_in", "Set the member length in inches (scale as set_span_ft).",
               new[] { R("value", F_), O("scale", B_, false) },
               (b, a) => { b.SetLengthIn(a[0], a[1]); return null; },
               ("value", "new length, in"));
            Op("set_section",
               "Change cross-section dimensions of the file's section type (only the dimensions given change). "
               + "See schema['section_dimensions'] for the names per type. Kept consistent the way Eriksson does: tees "
               + "with centred stems get the first stem recomputed and MultipleLegs follows the stem count; inverted tees "
               + "/ L beams get StemEccentricity from the flange width, stem width and stem_location_in (L beams: stem "
               + "from the right edge; center_stem=true makes an inverted tee); a constant-width topping that matched the "
               + "old flange width follows it; flange mesh of a tee stays the same distance below the top and stem mesh "
               + "moves with its stem; the stored end sections are synced. Returns check() warnings about steel now "
               + "outside the concrete or above the precast (in the topping).",
               new[] { R("dims", D_) },
               (b, a) => b.SetSection(a[0]).Cast<object?>().ToList(),
               ("dims", "dimension name -> value, e.g. {'stem_height_in': 26, 'flange_width_in': 120}"));

            // ================================================================ concrete
            Op("set_concrete",
               "Set precast concrete strengths and unit weight. Ec / Eci are recomputed (ACI 33 wc^1.5 sqrt f'c, "
               + "rounded to 10 psi as Eriksson stores it: 5000 psi / 150 pcf -> 4286830) unless given or "
               + "recompute_modulus is false. concrete_type sets the lightweight factor lambda Eriksson uses "
               + "(all_lightweight 0.75, sand_lightweight 0.85, normalweight 1.0); lambda_value overrides it "
               + "(Eriksson's 'user defined' lambda).",
               new[] { O("fc_psi", F_), O("fci_psi", F_), O("unit_weight_pcf", F_), O("ec_psi", F_), O("eci_psi", F_),
                       O("recompute_modulus", B_, true), O("concrete_type", S_), O("lambda_value", F_) },
               (b, a) => { b.SetConcrete(a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[7]); return null; },
               ("fc_psi", "28-day f'c"), ("fci_psi", "release f'ci"), ("unit_weight_pcf", "wc"), ("ec_psi", "Ec override"),
               ("eci_psi", "Eci override"), ("recompute_modulus", "recompute Ec/Eci from f'c and wc"),
               ("concrete_type", "all_lightweight / sand_lightweight / normalweight"),
               ("lambda_value", "user-defined lambda 0.75 .. 1.0 (omit to use the calculated one)"));
            Op("set_topping", "Add or change a cast-in-place composite topping (constant thickness).",
               new[] { R("thickness_in", F_), O("width_in", F_), O("fc_psi", F_), O("unit_weight_pcf", F_),
                       O("haunch_thickness_in", F_), O("haunch_width_in", F_), O("alignment", S_), O("add_weight", B_, true) },
               (b, a) => { b.SetTopping(a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[7]); return null; },
               ("thickness_in", "topping thickness"),
               ("width_in", "topping width, user defined (default: keep; with Eriksson's calculated width the stored width is "
                            + "recomputed: top width + min(16t, bay, L/6) centred, min(6t, bay/2, L/12) left / right)"),
               ("fc_psi", "topping f'c"), ("unit_weight_pcf", "topping wc"), ("haunch_thickness_in", "haunch thickness"),
               ("haunch_width_in", "haunch width (Eriksson uses the stem / wall width whatever is stored; no haunch on tees "
                                   + "and hollow core)"),
               ("alignment", "left / center / right (left / right: slab edge flush with the stem face)"),
               ("add_weight", "add the topping weight to the dead load"));
            Op("remove_topping", "Remove the topping (as Eriksson saves an untopped member).",
               new OpParam[0], (b, a) => { b.RemoveTopping(); return null; });

            // ================================================================ strands
            Op("add_strand_group",
               "Add a strand group. Double tees: rows x columns per stem, placed at the stems (left/right ignored). "
               + "Other sections: columns spread evenly from left_in (from the left edge) to right_in (from the right edge) "
               + "or at column_spacing_in. Strand IDs of later groups shift; debonding and draping stay on the same strands. "
               + "Strands outside the concrete are refused.",
               new[] { R("rows", I_), R("bottom_in", F_), O("columns", I_, 1L), O("diameter_in", F_, 0.5),
                       O("row_spacing_in", F_, 2.0), O("left_in", F_), O("right_in", F_), O("pull", F_, 0.75),
                       O("bottom_from", S_, "bottom"), O("index", I_), O("column_spacing_in", F_) },
               (b, a) => (long)b.AddStrandGroup(rows: a[0], bottomIn: a[1], columns: a[2], diameterIn: a[3], rowSpacingIn: a[4],
                                                leftIn: a[5], rightIn: a[6], pull: a[7], bottomFrom: a[8], index: a[9],
                                                columnSpacingIn: a[10]),
               ("rows", "number of rows"), ("columns", "number of columns (per stem for tees)"), ("diameter_in", "0.375 .. 0.7"),
               ("bottom_in", "bottom row height"), ("row_spacing_in", "spacing between rows"),
               ("left_in", "first column from the left edge"), ("right_in", "last column from the right edge"),
               ("column_spacing_in", "column spacing (instead of right_in)"), ("pull", "fraction of fpu (e.g. 0.75)"),
               ("bottom_from", "'bottom' (default) or 'top': datum of bottom_in"), ("index", "insert position (default: last)"));
            Op("edit_strand_group",
               "Edit a strand group (only the parameters given change). Debonding / draping stay on the same strands; "
               + "ids of strands that no longer exist are dropped. left_in / right_in / column_spacing_in do not apply "
               + "to double-tee groups (error).",
               new[] { R("index", I_), O("rows", I_), O("columns", I_), O("diameter_in", F_), O("bottom_in", F_),
                       O("row_spacing_in", F_), O("left_in", F_), O("right_in", F_), O("pull", F_), O("bottom_from", S_),
                       O("column_spacing_in", F_) },
               (b, a) => { b.EditStrandGroup(index: a[0], rows: a[1], columns: a[2], diameterIn: a[3], bottomIn: a[4],
                                             rowSpacingIn: a[5], leftIn: a[6], rightIn: a[7], pull: a[8], bottomFrom: a[9],
                                             columnSpacingIn: a[10]); return null; },
               ("index", "group index (0-based)"));
            Op("remove_strand_group", "Remove a strand group; its debonding / draping ids are dropped and later ids shift down.",
               new[] { R("index", I_) }, (b, a) => { b.RemoveStrandGroup(a[0]); return null; },
               ("index", "group index (0-based)"));
            Op("set_strand_pull", "Set the jacking stress (fraction of fpu) of every strand group.",
               new[] { R("pull", F_) }, (b, a) => { b.SetStrandPull(a[0]); return null; },
               ("pull", "e.g. 0.75"));
            Op("set_strand_steel", "Set strand steel grade.",
               new[] { O("fpu_ksi", F_), O("low_relaxation", B_) },
               (b, a) => { b.SetStrandSteel(a[0], a[1]); return null; },
               ("fpu_ksi", "250 or 270"), ("low_relaxation", "low-relaxation (true) or stress-relieved"));
            Op("add_debonding",
               "Debond strands (shield them) from each end. Strand ids are Eriksson's numbers "
               + "(row by row, group by group; a double-tee group numbers both stems; see strands()).",
               new[] { R("strand_ids", L_), O("length_ft", F_), O("length_in", F_), O("end_length_ft", F_), O("end_length_in", F_) },
               (b, a) => (long)b.AddDebonding(a[0], a[1], a[2], a[3], a[4]),
               ("strand_ids", "list of strand ids"), ("length_ft", "debonded length at the start (also at the end unless given)"),
               ("end_length_ft", "debonded length at the end"));
            Op("edit_debonding", "Change a debonding entry (only what is given changes).",
               new[] { R("index", I_), O("strand_ids", L_), O("length_ft", F_), O("length_in", F_), O("end_length_ft", F_),
                       O("end_length_in", F_) },
               (b, a) => { b.EditDebonding(a[0], a[1], a[2], a[3], a[4], a[5]); return null; },
               ("index", "entry index (0-based)"), ("strand_ids", "new list of strand ids"),
               ("length_ft", "debonded length at the start"), ("end_length_ft", "at the end"));
            Op("remove_debonding", "Remove one debonding entry.",
               new[] { R("index", I_) }, (b, a) => { b.RemoveDebonding(a[0]); return null; },
               ("index", "entry index (0-based)"));
            Op("clear_debonding", "Remove all debonding.", new OpParam[0], (b, a) => { b.ClearDebonding(); return null; });
            Op("add_drape",
               "Drape (harp) strands: one or two hold-down points; heights are the strand height above the bottom "
               + "at the hold-down. The strands keep their group position at the member ends.",
               new[] { R("strand_ids", L_), R("first_height_in", F_), O("first_ft", F_), O("first_in", F_), O("second_ft", F_),
                       O("second_in", F_), O("second_height_in", F_) },
               (b, a) => (long)b.AddDrape(strandIds: a[0], firstHeightIn: a[1], firstFt: a[2], firstIn: a[3], secondFt: a[4],
                                          secondIn: a[5], secondHeightIn: a[6]),
               ("strand_ids", "strand ids to drape"), ("first_ft", "first hold-down from the start"),
               ("first_height_in", "strand height there"), ("second_ft", "second hold-down from the start (two-point drape)"),
               ("second_height_in", "strand height there"));
            Op("edit_drape", "Change a drape entry (only what is given changes; one_point=true drops the second hold-down).",
               new[] { R("index", I_), O("strand_ids", L_), O("first_ft", F_), O("first_in", F_), O("first_height_in", F_),
                       O("second_ft", F_), O("second_in", F_), O("second_height_in", F_), O("one_point", B_, false) },
               (b, a) => { b.EditDrape(index: a[0], strandIds: a[1], firstFt: a[2], firstIn: a[3], firstHeightIn: a[4],
                                       secondFt: a[5], secondIn: a[6], secondHeightIn: a[7], onePoint: a[8]); return null; },
               ("index", "entry index (0-based)"));
            Op("remove_drape", "Remove one drape entry.",
               new[] { R("index", I_) }, (b, a) => { b.RemoveDrape(a[0]); return null; },
               ("index", "entry index (0-based)"));

            // ================================================================ mild steel
            Op("add_rebar",
               "Add a longitudinal rebar group: rows spread from bottom_in to top_in (one row sits at bottom_in), "
               + "columns from left_in (from the left edge) to right_in (from the right edge; one column sits at left_in), "
               + "running from start (measured from the member start) to end (measured back from the member end). "
               + "Bars outside the concrete are refused.",
               new[] { R("size", S_), R("bottom_in", F_), R("left_in", F_), O("rows", I_, 1L), O("columns", I_, 1L),
                       O("top_in", F_), O("right_in", F_), O("bottom_from", S_, "bottom"), O("top_from", S_, "top"),
                       O("start_ft", F_), O("start_in", F_), O("end_ft", F_), O("end_in", F_),
                       O("start_anchor", S_, "straight"), O("end_anchor", S_, "straight") },
               (b, a) => (long)b.AddRebar(size: a[0], bottomIn: a[1], leftIn: a[2], rows: a[3], columns: a[4], topIn: a[5],
                                          rightIn: a[6], bottomFrom: a[7], topFrom: a[8], startFt: a[9], startIn: a[10],
                                          endFt: a[11], endIn: a[12], startAnchor: a[13], endAnchor: a[14]),
               ("size", "#3 .. #11"), ("rows", "rows"), ("columns", "columns"), ("bottom_in", "bottom row height"),
               ("top_in", "top row (for rows > 1)"), ("top_from", "datum of top_in: 'top' (default) or 'bottom'"),
               ("bottom_from", "datum of bottom_in: 'bottom' (default) or 'top'"), ("left_in", "first column from the left edge"),
               ("right_in", "last column from the right edge"), ("start_ft", "bar start, from the member start"),
               ("end_ft", "bar end, measured back from the member end"),
               ("start_anchor", "straight/headed/hook90/hook180/mechanical"), ("end_anchor", "as start_anchor"));
            Op("edit_rebar",
               "Change a rebar group (only what is given changes; the others keep their current values, positions "
               + "re-expressed with the default datums). Same parameters as add_rebar.",
               new[] { R("index", I_), O("size", S_), O("bottom_in", F_), O("left_in", F_), O("rows", I_), O("columns", I_),
                       O("top_in", F_), O("right_in", F_), O("bottom_from", S_), O("top_from", S_), O("start_ft", F_),
                       O("start_in", F_), O("end_ft", F_), O("end_in", F_), O("start_anchor", S_), O("end_anchor", S_) },
               (b, a) => { b.EditRebar(index: a[0], size: a[1], bottomIn: a[2], leftIn: a[3], rows: a[4], columns: a[5],
                                       topIn: a[6], rightIn: a[7], bottomFrom: a[8], topFrom: a[9], startFt: a[10], startIn: a[11],
                                       endFt: a[12], endIn: a[13], startAnchor: a[14], endAnchor: a[15]); return null; },
               ("index", "group index (0-based)"));
            Op("remove_rebar", "Remove a rebar group.",
               new[] { R("index", I_) }, (b, a) => { b.RemoveRebar(a[0]); return null; },
               ("index", "group index (0-based)"));
            Op("add_mesh",
               "Add welded wire mesh. Horizontal mesh: line wires across the width at elevation_in. Vertical mesh: "
               + "line wires up a stem whose centre is at x = elevation_in. Wires outside the concrete are refused.",
               new[] { R("orientation", S_), R("elevation_in", F_), R("spacing_in", F_), O("wire", S_, "D4"), O("cross_wire", S_),
                       O("cross_spacing_in", F_), O("start_in_section_in", F_, 0.0), O("end_in_section_in", F_, 0.0),
                       O("start_ft", F_), O("start_in", F_), O("end_ft", F_), O("end_in", F_), O("use_for_flexure", B_, true),
                       O("use_for_av", B_, false) },
               (b, a) => (long)b.AddMesh(orientation: a[0], elevationIn: a[1], spacingIn: a[2], wire: a[3], crossWire: a[4],
                                         crossSpacingIn: a[5], startInSectionIn: a[6], endInSectionIn: a[7], startFt: a[8],
                                         startIn: a[9], endFt: a[10], endIn: a[11], useForFlexure: a[12], useForAv: a[13]),
               ("orientation", "'horizontal' or 'vertical'"), ("elevation_in", "height (horizontal) or x of the stem (vertical)"),
               ("wire", "line wire size, e.g. D4 (deformed) or W2.9 (smooth)"), ("spacing_in", "line wire spacing"),
               ("cross_wire", "cross wire size"), ("cross_spacing_in", "cross wire spacing"),
               ("start_in_section_in", "clear distance from the left edge / bottom"),
               ("end_in_section_in", "clear distance from the right edge / top"), ("start_ft", "mesh start, from the member start"),
               ("end_ft", "mesh end, back from the member end"), ("use_for_flexure", "count line wires in phiMn"),
               ("use_for_av", "count as shear reinforcement"));
            Op("edit_mesh", "Change a mesh (only what is given changes). Same parameters as add_mesh.",
               new[] { R("index", I_), O("orientation", S_), O("elevation_in", F_), O("spacing_in", F_), O("wire", S_),
                       O("cross_wire", S_), O("cross_spacing_in", F_), O("start_in_section_in", F_), O("end_in_section_in", F_),
                       O("start_ft", F_), O("start_in", F_), O("end_ft", F_), O("end_in", F_), O("use_for_flexure", B_),
                       O("use_for_av", B_) },
               (b, a) => { b.EditMesh(index: a[0], orientation: a[1], elevationIn: a[2], spacingIn: a[3], wire: a[4],
                                      crossWire: a[5], crossSpacingIn: a[6], startInSectionIn: a[7], endInSectionIn: a[8],
                                      startFt: a[9], startIn: a[10], endFt: a[11], endIn: a[12], useForFlexure: a[13],
                                      useForAv: a[14]); return null; },
               ("index", "mesh index (0-based)"));
            Op("remove_mesh", "Remove a mesh.",
               new[] { R("index", I_) }, (b, a) => { b.RemoveMesh(a[0]); return null; },
               ("index", "mesh index (0-based)"));
            Op("add_stirrup_zone",
               "Add a stirrup (transverse reinforcement) zone and switch Eriksson to 'Av provided'. Quantity follows "
               + "Eriksson: length / spacing + 1, rounded down to whole stirrups, and the zone length is snapped to "
               + "(quantity - 1) x spacing. symmetric=true mirrors the zone at the other end (must end by midspan). "
               + "from_end=true measures start from the member end; the zone then runs toward the start.",
               new[] { R("size", S_), R("spacing_in", F_), O("legs", I_, 2L), O("start_ft", F_), O("start_in", F_),
                       O("length_ft", F_), O("length_in", F_), O("quantity", I_), O("symmetric", B_, true),
                       O("shape", S_, "vertical"), O("from_end", B_, false), O("use_for_shear", B_, true),
                       O("use_for_torsion", B_, false) },
               (b, a) => (long)b.AddStirrupZone(size: a[0], spacingIn: a[1], legs: a[2], startFt: a[3], startIn: a[4],
                                                lengthFt: a[5], lengthIn: a[6], quantity: a[7], symmetric: a[8], shape: a[9],
                                                fromEnd: a[10], useForShear: a[11], useForTorsion: a[12]),
               ("size", "#3 .. #11"), ("legs", "legs per stirrup set (all webs)"), ("spacing_in", "spacing"),
               ("start_ft", "zone start (from the start, or from the end with from_end)"), ("length_ft", "zone length"),
               ("quantity", "number of stirrups (instead of a length)"), ("symmetric", "mirror at the other end"),
               ("shape", "vertical / closed / u_open_up / ..."), ("from_end", "measure start from the member end"),
               ("use_for_shear", "use in shear"), ("use_for_torsion", "use for torsion (inner and outer)"));
            Op("edit_stirrup_zone",
               "Change a stirrup zone (only what is given changes; give length or quantity). Same parameters as "
               + "add_stirrup_zone.",
               new[] { R("index", I_), O("size", S_), O("spacing_in", F_), O("legs", I_), O("start_ft", F_), O("start_in", F_),
                       O("length_ft", F_), O("length_in", F_), O("quantity", I_), O("symmetric", B_), O("shape", S_),
                       O("from_end", B_), O("use_for_shear", B_), O("use_for_torsion", B_) },
               (b, a) => { b.EditStirrupZone(index: a[0], size: a[1], spacingIn: a[2], legs: a[3], startFt: a[4], startIn: a[5],
                                             lengthFt: a[6], lengthIn: a[7], quantity: a[8], symmetric: a[9], shape: a[10],
                                             fromEnd: a[11], useForShear: a[12], useForTorsion: a[13]); return null; },
               ("index", "zone index (0-based)"));
            Op("remove_stirrup_zone", "Remove a stirrup zone.",
               new[] { R("index", I_) }, (b, a) => { b.RemoveStirrupZone(a[0]); return null; },
               ("index", "zone index (0-based)"));
            Op("set_stirrup_mode",
               "Eriksson's transverse design mode: 'provided' (check the stirrup zones) or 'required' (report Av required).",
               new[] { R("mode", S_) }, (b, a) => { b.SetStirrupMode(a[0]); return null; },
               ("mode", "'provided' or 'required'"));

            // ================================================================ loads
            Op("set_uniform_load",
               "Set load case values on an existing line (distributed) load, both ends alike unless end_loads_plf is "
               + "given; other cases keep their values.",
               new[] { R("loads_plf", D_), O("end_loads_plf", D_), O("index", I_, 0L) },
               (b, a) => { b.SetUniformLoad(a[0], a[1], a[2]); return null; },
               ("loads_plf", "case -> plf, e.g. {'L': 500, 'D': 120}"), ("end_loads_plf", "case -> plf at the end (tapered)"),
               ("index", "line load index (0-based, default the first)"));
            Op("set_live_load_plf", "Live load on the first line load, plf.",
               new[] { R("value", F_) }, (b, a) => { b.SetLiveLoadPlf(a[0]); return null; }, ("value", "plf"));
            Op("set_superimposed_dead_load_plf", "Superimposed (composite) dead load on the first line load, plf.",
               new[] { R("value", F_) }, (b, a) => { b.SetSuperimposedDeadLoadPlf(a[0]); return null; }, ("value", "plf"));
            Op("add_line_load", "Add a line load from start to end (default the full member).",
               new[] { R("loads_plf", D_), O("end_loads_plf", D_), O("start_ft", F_), O("start_in", F_), O("end_ft", F_),
                       O("end_in", F_), O("eccentricity_in", F_, 0.0), O("label", S_) },
               (b, a) => (long)b.AddLineLoad(loadsPlf: a[0], endLoadsPlf: a[1], startFt: a[2], startIn: a[3], endFt: a[4],
                                             endIn: a[5], eccentricityIn: a[6], label: a[7]),
               ("loads_plf", "case -> plf at the start (Ws = wind suction: positive acts downward, as Eriksson applies it; "
                             + "uplift is negative)"),
               ("end_loads_plf", "case -> plf at the end (default = start)"),
               ("start_ft", "start, from the member start"), ("end_ft", "end, from the member start (default: member end)"),
               ("eccentricity_in", "eccentricity (torsion)"), ("label", "ID shown in Eriksson (default: a unique L<n>)"));
            Op("edit_line_load",
               "Change a line load: extent, eccentricity, label, and / or case values (cases given replace those "
               + "cases; with replace_loads=true every other case is set to 0).",
               new[] { R("index", I_), O("loads_plf", D_), O("end_loads_plf", D_), O("start_ft", F_), O("start_in", F_),
                       O("end_ft", F_), O("end_in", F_), O("eccentricity_in", F_), O("label", S_), O("replace_loads", B_, false) },
               (b, a) => { b.EditLineLoad(index: a[0], loadsPlf: a[1], endLoadsPlf: a[2], startFt: a[3], startIn: a[4],
                                          endFt: a[5], endIn: a[6], eccentricityIn: a[7], label: a[8], replaceLoads: a[9]); return null; },
               ("index", "line load index (0-based)"));
            Op("remove_line_load", "Remove a line load.",
               new[] { R("index", I_) }, (b, a) => { b.RemoveLineLoad(a[0]); return null; },
               ("index", "line load index (0-based)"));
            Op("add_point_load", "Add a concentrated (point) load.",
               new[] { R("loads_kips", D_), O("x_ft", F_), O("x_in", F_), O("eccentricity_in", F_, 0.0), O("from_end", B_, false),
                       O("label", S_, "") },
               (b, a) => (long)b.AddPointLoad(loadsKips: a[0], xFt: a[1], xIn: a[2], eccentricityIn: a[3], fromEnd: a[4], label: a[5]),
               ("x_ft", "location, from the start (or the end with from_end)"),
               ("loads_kips", "case -> kips, e.g. {'D': 2, 'L': 4} (Ws: positive acts downward; uplift is negative)"),
               ("eccentricity_in", "eccentricity (torsion)"), ("from_end", "measure x from the member end"));
            Op("edit_point_load",
               "Change a point load (only what is given changes; cases given replace those cases, replace_loads=true "
               + "zeroes the others).",
               new[] { R("index", I_), O("loads_kips", D_), O("x_ft", F_), O("x_in", F_), O("from_end", B_),
                       O("eccentricity_in", F_), O("label", S_), O("replace_loads", B_, false) },
               (b, a) => { b.EditPointLoad(index: a[0], loadsKips: a[1], xFt: a[2], xIn: a[3], fromEnd: a[4], eccentricityIn: a[5],
                                           label: a[6], replaceLoads: a[7]); return null; },
               ("index", "point load index (0-based)"));
            Op("remove_point_load", "Remove a point load.",
               new[] { R("index", I_) }, (b, a) => { b.RemovePointLoad(a[0]); return null; },
               ("index", "point load index (0-based)"));
            Op("add_point_moment", "Add an applied (vertical-plane) moment; positive values as Eriksson (stored in lb-in).",
               new[] { R("moments_kip_ft", D_), O("x_ft", F_), O("x_in", F_), O("from_end", B_, false) },
               (b, a) => (long)b.AddPointMoment(momentsKipFt: a[0], xFt: a[1], xIn: a[2], fromEnd: a[3]),
               ("x_ft", "location from the start"), ("moments_kip_ft", "case -> kip-ft, e.g. {'D': 8.3}"));
            Op("edit_point_moment", "Change an applied moment (only what is given changes).",
               new[] { R("index", I_), O("moments_kip_ft", D_), O("x_ft", F_), O("x_in", F_), O("from_end", B_),
                       O("replace_loads", B_, false) },
               (b, a) => { b.EditPointMoment(index: a[0], momentsKipFt: a[1], xFt: a[2], xIn: a[3], fromEnd: a[4],
                                             replaceLoads: a[5]); return null; },
               ("index", "moment index (0-based)"));
            Op("remove_point_moment", "Remove an applied moment.",
               new[] { R("index", I_) }, (b, a) => { b.RemovePointMoment(a[0]); return null; },
               ("index", "moment index (0-based)"));
            Op("set_load_options", "Global load options (only the ones given change).",
               new[] { O("roof_as_live", B_), O("pattern_live", B_), O("self_weight_multiplier", F_),
                       O("auto_add_topping_weight", B_), O("contains_torsion", B_), O("include_lateral", B_) },
               (b, a) => { b.SetLoadOptions(roofAsLive: a[0], patternLive: a[1], selfWeightMultiplier: a[2],
                                            autoAddToppingWeight: a[3], containsTorsion: a[4], includeLateral: a[5]); return null; },
               ("roof_as_live", "treat roof loads as live"), ("pattern_live", "pattern live loads (cantilevers)"),
               ("self_weight_multiplier", "self-weight factor"), ("auto_add_topping_weight", "add topping weight automatically"),
               ("contains_torsion", "analyse torsion from eccentric loads"), ("include_lateral", "include lateral loads"));

            // ================================================================ supports and handling
            Op("set_bearing",
               "Bearing location and size. offset is from the member end the bearing belongs to "
               + "(start bearing from the start, end bearing from the end).",
               new[] { O("end", S_, "both"), O("offset_in", F_), O("offset_ft", F_), O("length_in", F_), O("width_in", F_),
                       O("support", S_) },
               (b, a) => { b.SetBearing(end: a[0], offsetIn: a[1], offsetFt: a[2], lengthIn: a[3], widthIn: a[4], support: a[5]); return null; },
               ("end", "'start', 'end' or 'both'"), ("offset_in", "centre of bearing from that member end"),
               ("length_in", "bearing length along the member"), ("width_in", "bearing width"), ("support", "'pin' or 'fixed'"));
            Op("set_handling", "Stripping / transportation / erection stage: lift points measured from each end.",
               new[] { R("stage", S_), O("include", B_), O("left_ft", F_), O("left_in", F_), O("right_ft", F_), O("right_in", F_),
                       O("multiplier", F_), O("pick_points", I_) },
               (b, a) => { b.SetHandling(stage: a[0], include: a[1], leftFt: a[2], leftIn: a[3], rightFt: a[4], rightIn: a[5],
                                         multiplier: a[6], pickPoints: a[7]); return null; },
               ("stage", "'stripping', 'transportation' or 'erection'"), ("include", "analyse this stage"),
               ("left_ft", "lift point from the start"), ("right_ft", "lift point from the end (default = left)"),
               ("multiplier", "dynamic / impact load multiplier"), ("pick_points", "2, 3 or 4"));

            // ================================================================ dap and ledge
            Op("set_dap",
               "Dap one or both ends. Eriksson's dap Height is the RECESS height: the notch cut out of the bottom "
               + "of the member end (dt_solver/checks/dap.py). The nib that carries the reaction is the remaining depth "
               + "above it: nib = section height - recess height (- flange thickness if the deck is held back). Give "
               + "recess_height_in, or nib_height_in and it is converted. Turns Eriksson's dap design on.",
               new[] { R("end", S_), R("length_in", F_), O("recess_height_in", F_), O("nib_height_in", F_),
                       O("deck_held_back", B_, false), O("load_eccentricity_in", F_), O("nu_vu", F_), O("ash_cover_in", F_),
                       O("assumed_bar_diameter_in", F_), O("thin_webbed", B_) },
               (b, a) => b.SetDap(end: a[0], lengthIn: a[1], recessHeightIn: a[2], nibHeightIn: a[3], deckHeldBack: a[4],
                                  loadEccentricityIn: a[5], nuVu: a[6], ashCoverIn: a[7], assumedBarDiameterIn: a[8], thinWebbed: a[9]),
               ("end", "'start', 'end' or 'both'"), ("length_in", "recess length along the member, from the member end"),
               ("recess_height_in", "height of the recess (notch) from the bottom of the member"),
               ("nib_height_in", "depth of the nib above the recess (instead of recess_height_in)"),
               ("deck_held_back", "flange / deck held back at the dap (its thickness is not part of the nib)"),
               ("load_eccentricity_in", "reaction eccentricity"), ("nu_vu", "Nu / Vu ratio"), ("ash_cover_in", "cover to Ash"),
               ("assumed_bar_diameter_in", "assumed bar diameter for the dap design (0 = Eriksson's default)"),
               ("thin_webbed", "ThinWebbedMember (thin-webbed member provisions)"));
            Op("remove_dap", "Remove the dap at one or both ends.",
               new[] { O("end", S_, "both") }, (b, a) => { b.RemoveDap(a[0]); return null; },
               ("end", "'start', 'end' or 'both'"));
            Op("set_ledge_options",
               "Ledge design options (inverted tees, L beams, spandrels). Only the options given change. Note: the "
               + "ledge provisions changed in recent PCI editions; check ledge results independently.",
               new[] { R("options", D_) }, (b, a) => { b.SetLedgeOptions(a[0]); return null; },
               ("options", "name -> value: " + string.Join(", ", LedgeFields.Keys)));

            // ================================================================ criteria
            Op("add_load_combination",
               "Add a load combination; factors not given are 0 (the new combination does not inherit anything "
               + "from existing ones).",
               new[] { R("kind", S_), R("label", S_), R("factors", D_), O("include", B_, true) },
               (b, a) => (long)b.AddLoadCombination(a[0], a[1], a[2], a[3]),
               ("kind", "'service' or 'strength'"), ("label", "e.g. '1.2D + 1.6L'"),
               ("factors", "factor name -> value: D L Lr R W E T O H_Max H_Min"), ("include", "include it in the analysis"));
            Op("edit_load_combination", "Change a load combination's factors, label or include flag (find it by index or label).",
               new[] { R("kind", S_), O("index", I_), O("label", S_), O("factors", D_), O("include", B_), O("new_label", S_) },
               (b, a) => { b.EditLoadCombination(a[0], a[1], a[2], a[3], a[4], a[5]); return null; });
            Op("remove_load_combination", "Remove a load combination (by index or label).",
               new[] { R("kind", S_), O("index", I_), O("label", S_) },
               (b, a) => { b.RemoveLoadCombination(a[0], a[1], a[2]); return null; });
            Op("set_allowable_stresses",
               "Allowable concrete stresses (ACI 318 / PCI; only those given change). Compression as a fraction of "
               + "f'c (f'ci at transfer), tension as a multiple of sqrt(f'c) (sqrt(f'ci) at transfer).",
               new[] { O("service_compression_sustained", F_), O("service_compression_total", F_),
                       O("service_tension_class_u", F_), O("service_tension_class_c", F_), O("transfer_compression_ends", F_),
                       O("transfer_compression_other", F_), O("transfer_tension_ends", F_), O("transfer_tension_other", F_),
                       O("transfer_support", S_), O("transfer_end_zone", S_), O("deflection_limit", F_),
                       O("live_load_deflection_limit", F_) },
               (b, a) => { b.SetAllowableStresses(a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[7], a[8], a[9], a[10], a[11]); return null; },
               ("service_compression_sustained", "sustained-load compression, x f'c (e.g. 0.45)"),
               ("service_compression_total", "total-load compression, x f'c (e.g. 0.60)"),
               ("service_tension_class_u", "class U tension limit, x sqrt(f'c) (e.g. 7.5)"),
               ("service_tension_class_c", "class C limit, x sqrt(f'c) (e.g. 12)"),
               ("transfer_compression_ends", "transfer compression at the ends of simply supported members, x f'ci"),
               ("transfer_compression_other", "transfer compression elsewhere, x f'ci"),
               ("transfer_tension_ends", "transfer tension at the ends, x sqrt(f'ci)"),
               ("transfer_tension_other", "transfer tension elsewhere, x sqrt(f'ci)"),
               ("transfer_support", "'simply_supported' or 'stripping_locations' (support at transfer)"),
               ("transfer_end_zone", "'transfer_length' or 'double_transfer_length'"),
               ("deflection_limit", "total deflection limit, span / n"), ("live_load_deflection_limit", "live-load limit, span / n"));
            Op("set_resistance_factors", "Strength reduction (phi) factors; only those given change.",
               new[] { O("tension", F_), O("compression", F_), O("shear", F_), O("torsion", F_) },
               (b, a) => { b.SetResistanceFactors(a[0], a[1], a[2], a[3]); return null; },
               ("tension", "phi, tension-controlled (0.9)"), ("compression", "phi, compression-controlled (0.65)"),
               ("shear", "phi, shear (0.75)"), ("torsion", "phi, torsion (0.75)"));
            Op("set_losses", "Prestress loss parameters (only those given change).",
               new[] { O("method", S_), O("initial", F_), O("final", F_), O("humidity_pct", F_), O("release_days", F_),
                       O("loading_days", F_), O("cure", S_), O("everywhere", B_) },
               (b, a) => { b.SetLosses(a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[7]); return null; },
               ("method", "'pci', 'time_dependent' or 'manual'"), ("initial", "manual initial loss fraction (e.g. 0.10)"),
               ("final", "manual final (long-term) loss fraction"), ("humidity_pct", "relative humidity %"),
               ("release_days", "age at release (stripping), days"), ("loading_days", "age at loading, days"),
               ("cure", "'moist' or 'accelerated'"), ("everywhere", "compute losses everywhere (false: midspan only)"));
            Op("set_project_info", "Title-block / project text (design number, job number, ...).",
               new[] { R("fields", D_) }, (b, a) => { b.SetProjectInfo(a[0]); return null; },
               ("fields", "name -> text: " + string.Join(", ", ProjectFields.Keys)));
        }

        static List<object?> L(IEnumerable<string> xs) => xs.Cast<object?>().ToList();

        /// <summary>The high-level operations with their parameters, as plain JSON-able data.</summary>
        public static PyDict Schema()
        {
            var out_ = new List<object?>();
            foreach (var fn in Ops)
            {
                var prms = new List<object?>();
                foreach (var p in fn.Params)
                {
                    var entry = PyDict.Of("name", p.Name, "type", p.Type, "required", p.Required);
                    if (!p.Required) entry["default"] = p.Default;
                    if (p.Help != null) entry["help"] = p.Help;
                    prms.Add(entry);
                }
                out_.Add(PyDict.Of("op", fn.Name, "description", fn.Description, "params", prms));
            }
            var alternates = new PyDict();
            foreach (var kv in CaseFields) if (kv.Key != kv.Value) alternates[kv.Key] = kv.Value;
            var enums = PyDict.Of(
                "bar_sizes", L(BarSizes.Keys),
                "strand_diameters_in", new List<object?> { 0.375, 0.438, 0.5, 0.52, 0.563, 0.6, 0.7 },
                "wire_sizes", "D or W followed by the area in 0.01 in^2 (D1 .. D50, W1.4 .. W31); D = deformed",
                "anchorages", L(Anchorages.Keys), "stirrup_shapes", L(StirrupShapes.Keys), "loss_methods", L(LossMethods.Keys),
                "handling_stages", L(HandlingStages.Keys), "pick_points", PickPoints.Select(p => (object?)p.n).ToList(),
                "cure", L(CureMethods.Keys),
                "support", L(SupportTypes.Keys), "transfer_support", L(TransferSupport.Keys), "concrete_types", L(ConcreteTypes.Keys),
                "topping_alignment", L(new[] { "left", "center", "right" }), "mesh_orientation", L(new[] { "horizontal", "vertical" }),
                "dap_end", L(new[] { "start", "end", "both" }), "combination_kind", L(new[] { "service", "strength" }),
                "combination_factors", L(ComboFactors),
                "datums", PyDict.Of("along member", "start / end", "height", "bottom / top", "width", "left / right"));
            foreach (var kv in EnumWords) enums[kv.Key] = L(kv.Value.Keys);
            var sections = new PyDict();
            foreach (var kv in SectionFields) sections[kv.Key] = L(kv.Value.Keys);
            return PyDict.Of(
                "operations", out_,
                "low_level", new List<object?>
                {
                    PyDict.Of("op", "set", "params", L(new[] { "path", "value" }), "description", "set one scalar (or a list of scalars) at a path"),
                    PyDict.Of("op", "add", "params", L(new[] { "path", "value (optional dict of relative path -> value)", "index (optional)" }),
                              "description", "append a new item to the list at path (from the bundled template Eriksson wrote for "
                                             + "that list, else a clone of the list's last item); loads, load factors and strand ids "
                                             + "start at 0 / empty, a combination starts included; then the given fields are set"),
                    PyDict.Of("op", "remove", "params", L(new[] { "path" }), "description", "remove the list item at path, e.g. Reinforcement.Rebar[1]"),
                    PyDict.Of("op", "clear", "params", L(new[] { "path" }), "description", "remove every item of the list at path"),
                },
                "transactions", "every op is all-or-nothing; apply() is all-or-nothing for the whole list",
                "units", "along member *_ft or *_in; section/heights *_in; *_psi; *_pcf; line loads plf; point loads kips; "
                         + "moments kip_ft",
                "load_cases", PyDict.Of("D", "DeadComposite (superimposed dead)", "Dnc", "DeadNonComposite", "L", "Live",
                                        "Lr", "Roof", "E", "Seismic", "W", "Pressure (wind, downward)",
                                        "Ws", "Suction (wind; Eriksson applies it with the sign entered, positive downward like "
                                              + "pressure: enter uplift as a negative number)",
                                        "Topping", "Topping"),
                "load_case_alternates", alternates,
                "enums", enums,
                "section_dimensions", sections,
                "labels", "line loads get a unique ID L<n> unless label is given; point loads take an optional label");
        }
    }
}
