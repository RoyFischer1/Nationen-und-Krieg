using Godot;
using System;
using System.Linq;

namespace NationenUndKrieg;

/// <summary>Selbsttest: alle Modelle und Haltungen auf einer Ebene fotografieren (--galerie=Ordner)</summary>
public partial class Gallery : Node3D
{
    public string Dir = "";
    public override async void _Ready()
    {
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(200, 200) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.17f, 0.17f, 0.09f), Roughness = 1 } }); var cam = new Camera3D { Fov = 40 }; AddChild(cam); cam.MakeCurrent();
        async System.Threading.Tasks.Task Snap(string n, Vector3 at, Vector3 from) { cam.LookAtFromPosition(from, at); for (int i = 0; i < 3; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{Dir}/{n}.png"); GD.Print("Bild ", n); }
        string[] tanks = { "de_pz1", "de_pz2", "de_pz38t", "de_pz4", "pl_7tp", "pl_tks", "pl_tks20", "de_sdkfz222", "pl_wz34", "de_lkw", "pl_lkw", "de_krad" };
        for (int i = 0; i < tanks.Length; i++) { var v = new VehicleModel(tanks[i]) { Position = new Vector3(i % 6 * 6.5f, 0, i / 6 * 9), Rotation = new Vector3(0, -0.9f, 0) }; AddChild(v); }
        await Snap("panzer", new Vector3(5.5f, 0.8f, 0), new Vector3(5.5f, 5, 17)); await Snap("panzer2", new Vector3(26, 0.8f, 0), new Vector3(26, 4, 14)); await Snap("raeder", new Vector3(6, 0.8f, 9), new Vector3(6, 4.5f, 23)); await Snap("raeder2", new Vector3(23, 1.1f, 9), new Vector3(24, 3.0f, 19)); await Snap("raeder3", new Vector3(21, 1.1f, 9), new Vector3(13, 2.6f, 14));
        string[] guns = { "de_pak36", "pl_bofors", "de_lefh18", "pl_75", "pl_100", "de_grw34", "pl_mozdz", "de_smg", "pl_ckm" }; float gx = 0; foreach (var id in guns) { var m = new GunModel(id) { Position = new Vector3(gx, 0, 40), Rotation = new Vector3(0, -0.8f, 0) }; m.Set(0, m.Mortar ? 1.05f : 0.1f, 0, 1, 0); AddChild(m); gx += id.Contains("fh") || id.Contains("pl_1") || id.Contains("75") ? 4.5f : 2.8f; } await Snap("geschuetze", new Vector3(6.5f, 0.6f, 40), new Vector3(6.5f, 3.5f, 52)); await Snap("geschuetze2", new Vector3(20f, 0.4f, 40), new Vector3(20f, 2.5f, 47));
        var rig = new ManRig(); int k = 0; (bool, bool, string)[] kinds = { (true, false, "Kar98k"), (true, false, "MG34"), (false, false, "Kb"), (false, false, "rkm"), (true, true, ""), (false, false, "Ur") };
        foreach (var name in rig.Clips.Keys) { var c = rig.Clips[name]; var kd = kinds[k % 4 == 3 ? 3 : k % 2 == 0 ? 0 : 2]; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = rig.Figure(kd.Item1, kd.Item2, kd.Item3, false), InstanceCount = 1 }; float f = c.Start + c.Count * 0.3f; mm.SetInstanceTransform(0, new Transform3D(new Basis(Vector3.Up, -0.7f), new Vector3(k % 9 * 1.9f, name is "seat" or "steer" or "ride" ? 0.6f : 0, 70 + k / 9 * 3f))); mm.SetInstanceCustomData(0, new Color((int)f, (int)f, 0, 0.5f)); AddChild(new MultiMeshInstance3D { Multimesh = mm }); k++; }
        await Snap("maenner", new Vector3(7.5f, 0.7f, 70), new Vector3(7.5f, 2.2f, 81)); await Snap("maenner2", new Vector3(7.5f, 0.7f, 73), new Vector3(7.5f, 2.2f, 82)); await Snap("maenner3", new Vector3(7.5f, 0.7f, 76), new Vector3(7.5f, 2.2f, 85));
        for (int i = 0; i < 6; i++) { var kd = kinds[i]; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = rig.Figure(kd.Item1, kd.Item2, kd.Item3, i == 5), InstanceCount = 1 }; int f = rig.Clips[i % 2 == 0 ? "stand" : "aim"].Start; mm.SetInstanceTransform(0, new Transform3D(new Basis(Vector3.Up, -0.8f), new Vector3(i * 1.1f, 0, 90))); mm.SetInstanceCustomData(0, new Color(f, f, 0, 0.5f)); AddChild(new MultiMeshInstance3D { Multimesh = mm }); } await Snap("maenner_nah", new Vector3(2.2f, 1.0f, 90), new Vector3(2.6f, 1.45f, 93.9f));
        var hr = new HorseRig(); int j = 0; foreach (var name in hr.Clips.Keys) { var c = hr.Clips[name]; int f = c.Start + c.Count / 3; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = hr.Horse(j != 1, false), InstanceCount = 1 }; mm.SetInstanceTransform(0, new Transform3D(new Basis(Vector3.Up, -0.4f), new Vector3(j * 3.4f, 0, 110))); mm.SetInstanceCustomData(0, new Color(f, f, 0, 0.5f)); AddChild(new MultiMeshInstance3D { Multimesh = mm }); j++; } await Snap("pferde", new Vector3(5.6f, 0.95f, 110), new Vector3(5.6f, 2.2f, 119));
        GetTree().Quit();
    }
}
