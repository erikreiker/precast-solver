"""Scripting API over Eriksson Beam projects.

    from eriksson_beam import Beam
    beam = Beam.open("Test File.ebf")
    beam.span_ft = 60
    beam.live_plf = 500
    r = beam.analyse()
    print(r.status, r.flexure_util, r.phi_mn_kft)
    beam.save("Test File - 60ft.ebf")

`beam.project` is the underlying Eriksson.Core.Project.Beam.BeamProject for anything not wrapped here.
"""
import os

from . import runtime
from .results import Results


class Beam:
    def __init__(self, project, path=None):
        self.project = project
        self.path = path

    @classmethod
    def open(cls, path):
        runtime.verify_licence()
        import System.IO
        from Eriksson.Core.Project.Beam import BeamProject

        path = os.path.abspath(path)
        stream = System.IO.File.OpenRead(path)
        try:
            project = BeamProject.OpenBeamStream(stream)
        finally:
            stream.Dispose()
        if project is None:
            raise ValueError(f"{path}: Eriksson Beam could not open this file.")
        return cls(project, path)

    # ---- inputs (inches internally; plf for loads, as stored in the file)

    @property
    def span_ft(self):
        return self.project.ConcreteExtents.Length / 12.0

    @span_ft.setter
    def span_ft(self, value):
        self.project.ConcreteExtents.Length = float(value) * 12.0

    def _uniform_load(self):
        loads = self.project.StructuralModel.DistributedLoads
        if loads.Count != 1:
            raise ValueError(f"project has {loads.Count} distributed loads; live_plf / sdl_plf need exactly one")
        return loads[0]

    @property
    def live_plf(self):
        return self._uniform_load().StartLoad.Live

    @live_plf.setter
    def live_plf(self, value):
        load = self._uniform_load()
        load.StartLoad.Live = load.EndLoad.Live = float(value)

    @property
    def sdl_plf(self):
        """Superimposed (composite) dead load of the single uniform load."""
        return self._uniform_load().StartLoad.DeadComposite

    @sdl_plf.setter
    def sdl_plf(self, value):
        load = self._uniform_load()
        load.StartLoad.DeadComposite = load.EndLoad.DeadComposite = float(value)

    # ---- actions

    def save(self, path):
        """Write with Eriksson's own BeamProject.Save. Also points the project's FileName at it."""
        from Eriksson.Core.Project.Beam import BeamProject

        path = os.path.abspath(path)
        self.project.FileName = path
        if not BeamProject.Save(self.project, path):
            raise IOError(f"BeamProject.Save returned false for {path}")
        self.path = path
        return path

    def analyse(self):
        """Run the full in-place analysis, as Beam's load tables do, and return Results."""
        import System.ComponentModel
        from Eriksson.Core.Project import Stages

        self.project.InitializeAnalysisWorker(None)
        self.project.AnalysisWorker_DoWork(self.project, System.ComponentModel.DoWorkEventArgs(Stages.Inplace))
        return Results.from_project(self.project)

    analyze = analyse
