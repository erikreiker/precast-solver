"""Controlling results of an analysed project, in engineering units.

Values come from the same summaries Beam's load tables use (BeamStrengthResultsSummary /
BeamServiceResultsSummary), with code values from ACI318_2014.GetACI318Parameters.
Eriksson stores lb, in and psi internally; moments are converted to kip-ft, forces to kip.
"""
from dataclasses import dataclass, asdict, fields


@dataclass
class Results:
    span_ft: float
    live_plf: float
    sdl_plf: float
    flexure_util: float
    mu_kft: float
    phi_mn_kft: float
    fps_ksi: float
    shear_util: float
    vu_k: float
    phi_vn_k: float
    vs_req_k: float
    vuh_psi: float
    service_class: str
    ft_psi: float
    class_u_limit_psi: float
    class_t_limit_psi: float
    fc_total_psi: float
    fc_total_limit_psi: float
    fc_sust_psi: float
    fc_sust_limit_psi: float
    defl_total_in: float
    defl_total_allow_in: float
    defl_live_in: float
    defl_live_allow_in: float
    losses_pct: float
    messages: list

    # PASS: flexure, service class, compression and deflections. Shear > 1.0 means stirrups
    # are required (see vs_req_k), not a failure.
    @property
    def passes(self):
        return (self.flexure_util <= 1.0 and self.service_class != "C"
                and self.fc_total_psi <= self.fc_total_limit_psi
                and self.fc_sust_psi <= self.fc_sust_limit_psi
                and abs(self.defl_total_in) <= self.defl_total_allow_in
                and abs(self.defl_live_in) <= self.defl_live_allow_in)

    @property
    def status(self):
        return "PASS" if self.passes else "FAIL"

    @property
    def live_span_ratio(self):
        return self.span_ft * 12.0 / abs(self.defl_live_in) if self.defl_live_in else None

    @classmethod
    def from_project(cls, p):
        from Eriksson.Compliance.ACI318 import ACI318_2014
        from Eriksson.Core.Project.Beam.Results import BeamServiceResultsSummary, BeamStrengthResultsSummary

        in_place = p.Results.InPlace
        strength = BeamStrengthResultsSummary.Create(in_place.StrengthResults)
        service = BeamServiceResultsSummary.Create(in_place.ServiceResults)
        aci = lambda entry: ACI318_2014.GetACI318Parameters(entry.ControllingParameter)

        loads = p.StructuralModel.DistributedLoads
        load = loads[0].StartLoad if loads.Count > 0 else None

        flex = aci(strength.Flexure)
        shear = aci(strength.PureShear).Strength.Shear
        tension = aci(service.Tension).Service.ControllingTension
        comp_total = aci(service.TotalCompression).Service.ControllingCompressionTotal
        comp_sust = aci(service.SustainedCompression).Service.ControllingCompressionSustained
        defl = aci(service.DeflectionSummary.LiveLoadDeflectionMin).Service.Deflections

        messages = []
        for m in in_place.AnalysisMessages:
            if m.MessageText not in messages:
                messages.append(m.MessageText)

        return cls(
            span_ft=p.ConcreteExtents.Length / 12.0,
            live_plf=load.Live if load else 0.0,
            sdl_plf=load.DeadComposite if load else 0.0,
            flexure_util=strength.Flexure.ControllingValue,
            mu_kft=strength.MaximumAnalysisResults.MomentZ.ControllingValue / 12000.0,
            phi_mn_kft=flex.Strength.Flexure.PhiMnz / 12000.0,
            fps_ksi=flex.Strength.Flexure.Fps / 1000.0,
            shear_util=shear.Utilization,
            vu_k=strength.MaximumAnalysisResults.ShearY.ControllingValue / 1000.0,
            phi_vn_k=shear.PhiVn / 1000.0,
            vs_req_k=shear.VsRequired / 1000.0,
            vuh_psi=aci(strength.HorizontalShear).Strength.HorizontalShear.vuh,
            service_class=str(service.ServiceClass),
            ft_psi=tension.Tension,
            class_u_limit_psi=tension.ClassUTensionLimit,
            class_t_limit_psi=tension.ClassTTensionLimit,
            fc_total_psi=comp_total.CompressionTotal,
            fc_total_limit_psi=comp_total.TotalCompressionLimit,
            fc_sust_psi=comp_sust.CompressionSustained,
            fc_sust_limit_psi=comp_sust.SustainedCompressionLimit,
            defl_total_in=service.DeflectionSummary.TotalDeflectionMin.ControllingValue,
            defl_total_allow_in=defl.AllowableTotalDeflection,
            defl_live_in=service.DeflectionSummary.LiveLoadDeflectionMin.ControllingValue,
            defl_live_allow_in=defl.AllowableLiveLoadDeflection,
            losses_pct=flex.Losses.TL * 100.0,
            messages=messages,
        )

    # ---- output

    CSV_HEADER = [
        "status", "span_ft", "live_plf", "sdl_plf",
        "flexure_util", "Mu_kft", "phiMn_kft", "fps_ksi",
        "shear_util", "Vu_k", "phiVn_k", "Vs_req_k", "vuh_psi",
        "service_class", "ft_psi", "classU_limit_psi", "classT_limit_psi",
        "fc_total_psi", "fc_total_limit_psi", "fc_sust_psi", "fc_sust_limit_psi",
        "defl_total_in", "defl_total_allow_in", "defl_live_in", "defl_live_allow_in", "live_span_ratio",
        "losses_pct", "messages",
    ]

    def csv_values(self):
        def f(v, decimals=3, trim=True):
            s = f"{v:.{decimals}f}"
            if trim and "." in s:
                s = s.rstrip("0").rstrip(".")
            return "0" if s in ("-0", "") else s

        ratio = self.live_span_ratio
        return [
            self.status, f(self.span_ft), f(self.live_plf), f(self.sdl_plf),
            f(self.flexure_util), f(self.mu_kft, 1, False), f(self.phi_mn_kft, 1, False), f(self.fps_ksi, 1, False),
            f(self.shear_util), f(self.vu_k, 1, False), f(self.phi_vn_k, 1, False), f(self.vs_req_k, 1, False),
            f(self.vuh_psi, 1, False),
            self.service_class, f(self.ft_psi, 0), f(self.class_u_limit_psi, 0), f(self.class_t_limit_psi, 0),
            f(self.fc_total_psi, 0), f(self.fc_total_limit_psi, 0), f(self.fc_sust_psi, 0), f(self.fc_sust_limit_psi, 0),
            f(self.defl_total_in, 2, False), f(self.defl_total_allow_in, 2, False),
            f(self.defl_live_in, 2, False), f(self.defl_live_allow_in, 2, False),
            "" if ratio is None else f"L/{ratio:.0f}",
            f(self.losses_pct, 1, False), "; ".join(self.messages),
        ]

    def as_dict(self):
        d = asdict(self)
        d["status"] = self.status
        d["live_span_ratio"] = self.live_span_ratio
        return d

    def to_text(self):
        lines = [
            f"Span {self.span_ft:g} ft, live {self.live_plf:.0f} plf, superimposed dead {self.sdl_plf:.0f} plf  =>  {self.status}",
            f"  Flexure    Mu/phiMn {self.flexure_util:.3f}   Mu {self.mu_kft:.1f} kip-ft   phiMn {self.phi_mn_kft:.1f} kip-ft   fps {self.fps_ksi:.1f} ksi",
            f"  Shear      Vu/phiVn {self.shear_util:.3f}   Vu {self.vu_k:.1f} kip   phiVn {self.phi_vn_k:.1f} kip   Vs req'd {self.vs_req_k:.1f} kip",
            f"  Horiz. shear vuh {self.vuh_psi:.1f} psi",
            f"  Service    class {self.service_class}   ft {self.ft_psi:.0f} psi (U {self.class_u_limit_psi:.0f} / T {self.class_t_limit_psi:.0f})",
            f"             fc total {self.fc_total_psi:.0f} / {self.fc_total_limit_psi:.0f} psi   fc sustained {self.fc_sust_psi:.0f} / {self.fc_sust_limit_psi:.0f} psi",
            f"  Deflection total {self.defl_total_in:.2f} in (allow {self.defl_total_allow_in:.2f})   live {self.defl_live_in:.2f} in (allow {self.defl_live_allow_in:.2f})",
            f"  Losses     {self.losses_pct:.1f} %",
        ]
        if self.messages:
            lines.append("  Messages:  " + "; ".join(self.messages))
        return "\n".join(lines) + "\n"
