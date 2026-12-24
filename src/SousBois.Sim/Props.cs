using System.Numerics;
using System.Text;
namespace SousBois.Sim;

/// <summary>Bois mort, souches, pierres et touffes numérisées : où, pourquoi, à quelle taille.</summary>
public sealed class Props
{
    public readonly record struct Item(int Kind, int Variant, float X, float Y, float Z, float Scale, Quaternion Q, float Radius);
    /// <summary>Fichier, variantes, taille mini et maxi, enfoncement, suit la pente, distance du détail, distance d'affichage, ombre, plante.</summary>
    public sealed record Kind(string File, int Variants, float Min, float Max, float Sink, float Lean, float Near, float Far, bool Shadow, bool Plant, float Radius);
    public static readonly Kind[] Kinds =
    [
        new("dead_tree_trunk", 1, .9f, 1.7f, .10f, 1, 14, 90, true, false, 1.6f), new("dead_tree_trunk_02", 1, .9f, 1.5f, .10f, 1, 14, 90, true, false, 2f), new("tree_stump_01", 1, .7f, 1.15f, .06f, .4f, 12, 80, true, false, .7f), new("tree_stump_02", 1, .7f, 1.1f, .06f, .4f, 12, 80, true, false, .7f),
        new("dry_branches_medium_01", 3, .7f, 1.5f, .01f, 1, 8, 34, true, false, .6f), new("root_cluster_01", 1, .35f, .6f, .05f, 1, 10, 45, true, false, 1.1f), new("root_cluster_02", 1, .45f, .8f, .05f, 1, 10, 45, true, false, 1), new("single_root", 1, .5f, 1, .03f, 1, 9, 35, true, false, .8f),
        new("rock_moss_set_01", 6, .12f, .34f, .30f, .7f, 10, 60, true, false, 1.4f), new("rock_moss_set_02", 6, .12f, .34f, .30f, .7f, 10, 60, true, false, 1.4f), new("stone_01", 1, .10f, .5f, .2f, .8f, 6, 30, true, false, .5f), new("bark_debris_01", 6, .8f, 1.4f, 0, 1, 6, 16, false, false, .3f),
        new("moss_01", 3, .8f, 1.7f, .008f, 1, 6, 24, false, true, .3f), new("celandine_01", 3, .8f, 1.25f, .005f, .8f, 6, 26, false, true, .3f), new("nettle_plant", 3, .7f, 1.1f, .01f, .2f, 8, 40, true, true, .4f), new("periwinkle_plant", 3, .8f, 1.3f, .01f, .8f, 6, 30, false, true, .4f), new("shrub_sorrel_01", 3, .5f, .85f, .01f, .4f, 7, 30, false, true, .3f), new("weed_plant_02", 3, .6f, 1f, .01f, .5f, 6, 26, false, true, .3f), new("grass_medium_01", 5, .7f, 1.15f, .01f, .4f, 7, 38, false, true, .3f), new("grass_medium_02", 5, .7f, 1.15f, .01f, .4f, 7, 38, false, true, .3f),
    ];
    public readonly List<Item> Items = []; public readonly List<Item> Solid = [];

    public Props(Relief r, Ground g, Cover c, Forest f)
    {
        var rnd = new Random(77); float R(float a = 0, float b = 1) => a + (b - a) * (float)rnd.NextDouble(); int K(string n) => Array.FindIndex(Kinds, k => k.File == n);
        bool Clear(float x, float z, float d) { foreach (var t in f.TreesNear(x, z)) if (MathF.Pow(t.X - x, 2) + MathF.Pow(t.Z - z, 2) < (t.R + d) * (t.R + d)) return false; foreach (var s in Solid) if (MathF.Pow(s.X - x, 2) + MathF.Pow(s.Z - z, 2) < MathF.Pow(s.Radius * .8f + d, 2)) return false; return true; }
        void Put(string n, float x, float z, float yaw, float sc, bool solid = false)
        {
            int k = K(n); var q = Kinds[k]; var nrm = Vector3.Normalize(Vector3.Lerp(Vector3.UnitY, r.Normal(x, z, MathF.Max(.3f, q.Radius * sc * .7f)), q.Lean)); var ax = Vector3.Cross(Vector3.UnitY, nrm); var tilt = ax.LengthSquared() < 1e-8f ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(Vector3.Normalize(ax), MathF.Acos(Math.Clamp(nrm.Y, -1, 1)));
            float y = r.Height(x, z); if (q.Radius * sc > .5f) { float m = 0; for (int a = 0; a < 4; a++) m += r.Height(x + MathF.Cos(a * 1.57f) * q.Radius * sc * .6f, z + MathF.Sin(a * 1.57f) * q.Radius * sc * .6f) / 4; y = MathF.Min(y, m); }
            var it = new Item(k, rnd.Next(q.Variants), x, y - q.Sink * sc, z, sc, tilt * Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw), q.Radius * sc); Items.Add(it); if (solid) Solid.Add(it);
        }
        (float x, float z) Near(float a, float b) { var (p, d) = r.OnTrail(R(0, r.TrailLength)); float s = R(a, b) * (rnd.Next(2) * 2 - 1); return (p.X - d.Y * s, p.Y + d.X * s); }
        for (int k = 0, n = 0; k < 900 && n < 24; k++) { var (x, z) = Near(3.2f, 34); if (r.StreamAt(x, z) < 1.5f || !Clear(x, z, 1.5f)) continue; var nr = r.Normal(x, z, 1.5f); float yaw = MathF.Atan2(nr.X, nr.Z) + R(-.7f, .7f); Put(rnd.Next(2) == 0 ? "dead_tree_trunk" : "dead_tree_trunk_02", x, z, yaw, R(.9f, 1.6f), true); n++; }   // en travers de la pente
        for (int k = 0, n = 0; k < 900 && n < 34; k++) { var (x, z) = Near(2.4f, 36); if (r.StreamAt(x, z) < 1.8f || r.Canopy(x, z) > 30 && R() < .7f || !Clear(x, z, 1.1f)) continue; Put(rnd.Next(2) == 0 ? "tree_stump_01" : "tree_stump_02", x, z, R(0, 6.28f), R(.7f, 1.15f), true); n++; }
        for (int k = 0; k < 620; k++) { var (x, z) = Near(.7f, 30); if (r.StreamAt(x, z) < .6f || !Clear(x, z, .15f)) continue; Put("dry_branches_medium_01", x, z, R(0, 6.28f), R(.6f, 1.5f)); }
        foreach (var t in f.Trees) if (r.TrailAt(t.X, t.Z) < 30 && t.R > .2f) { if (R() < .22f) { float a = R(0, 6.28f); Put(R() < .5f ? "single_root" : R() < .5f ? "root_cluster_01" : "root_cluster_02", t.X + MathF.Cos(a) * t.R * 1.7f, t.Z + MathF.Sin(a) * t.R * 1.7f, R(0, 6.28f), R(.4f, .8f)); } for (int q = rnd.Next(4); q > 0; q--) { float a = R(0, 6.28f), d = t.R * 1.3f + R(.1f, 1.3f); Put("bark_debris_01", t.X + MathF.Cos(a) * d, t.Z + MathF.Sin(a) * d, R(0, 6.28f), R(.7f, 1.4f)); } for (int q = rnd.Next(3); q > 0; q--) { float a = R(0, 6.28f), d = t.R * 1.25f + R(.05f, .5f); float x = t.X + MathF.Cos(a) * d, z = t.Z + MathF.Sin(a) * d; if (g.Moss(x, z) > .3f) Put("moss_01", x, z, R(0, 6.28f), R(.7f, 1.5f)); } }
        for (int k = 0; k < 1500; k++) { var p = r.StreamLine[rnd.Next(r.StreamLine.Length)]; float a = R(0, 6.28f), d = MathF.Pow(R(), 1.6f) * 3.4f; float x = p.X + MathF.Cos(a) * d, z = p.Y + MathF.Sin(a) * d; if (r.TrailAt(x, z) > 60 || r.TrailAt(x, z) < .8f || !Clear(x, z, .1f)) continue; if (k % 7 < 2) Put(k % 2 == 0 ? "rock_moss_set_01" : "rock_moss_set_02", x, z, R(0, 6.28f), .10f + .24f * MathF.Pow(R(), 2)); else Put("stone_01", x, z, R(0, 6.28f), .10f + .4f * MathF.Pow(R(), 2)); }
        for (int k = 0; k < 60; k++) { var (x, z) = Near(2, 30); if (!Clear(x, z, .5f) || r.Slope(x, z) < .2f) continue; Put("rock_moss_set_01", x, z, R(0, 6.28f), R(.12f, .30f)); }
        void Plants(string n, int tries, float near, float far, Func<float, float, float> want) { for (int k = 0; k < tries; k++) { var (x, z) = Near(near, far); if (r.StreamAt(x, z) < .9f || g.Path(x, z) > .3f || R() > want(x, z) || !Clear(x, z, .05f)) continue; var q = Kinds[K(n)]; Put(n, x, z, R(0, 6.28f), R(q.Min, q.Max)); } }
        float Sky(float x, float z) => c.SkyAt(new(x, r.Height(x, z) + 1, z)); static float S(float a, float b, float v) => Relief.Smoothstep(a, b, v);
        Plants("celandine_01", 9000, .6f, 24, (x, z) => S(.45f, .85f, g.Wet(x, z)) * S(.48f, .6f, Noise.Fbm(x * .2f, z * .2f, 2, 3))); Plants("nettle_plant", 5000, 2.2f, 30, (x, z) => S(.35f, .7f, g.Wet(x, z)) * S(.12f, .25f, Sky(x, z)) * S(.52f, .62f, Noise.Fbm(x * .12f, z * .12f, 2, 8))); Plants("periwinkle_plant", 5000, 1.2f, 24, (x, z) => S(.60f, .67f, Noise.Fbm(x * .07f, z * .07f, 2, 15)));
        Plants("shrub_sorrel_01", 2500, 1, 20, (x, z) => .25f * S(.1f, .25f, Sky(x, z))); Plants("weed_plant_02", 2500, .7f, 12, (x, z) => .35f * S(.08f, .2f, Sky(x, z))); foreach (var n in new[] { "grass_medium_01", "grass_medium_02" }) Plants(n, 6000, .55f, 22, (x, z) => S(.09f, .24f, Sky(x, z)) * S(.46f, .6f, Noise.Fbm(x * .25f, z * .25f, 2, 6)) * .8f);
        Plants("moss_01", 4000, .8f, 14, (x, z) => .5f * S(.55f, .9f, g.Moss(x, z)));
    }

    /// <summary>La fourmilière s'installe : rien sur le dôme ni en travers des pistes, et la vieille souche contre laquelle il est bâti.</summary>
    public void Yield(Colony a, Relief r)
    {
        Items.RemoveAll(i => { var p = new Vector2(i.X, i.Z); if (Vector2.Distance(p, Colony.Site) < Colony.R * 1.12f + MathF.Min(.5f, i.Radius * .6f)) return true; float w = MathF.Min(.30f, .05f + i.Radius * .55f); return a.Roads.Any(q => q.From(p, w) < w); });
        int k = Array.FindIndex(Kinds, q => q.File == "tree_stump_01"); var it = new Item(k, 0, a.Stump.X, r.Height(a.Stump.X, a.Stump.Y) - .04f, a.Stump.Y, Colony.StumpSize, Quaternion.CreateFromAxisAngle(Vector3.UnitY, 2.1f), .40f); Items.Add(it); Solid.Add(it);
    }

    /// <summary>Lit un maillage préparé par tools/blender/objets.py : nom -> maillage.</summary>
    public static Dictionary<string, MeshData> Read(byte[] b)
    {
        var d = new Dictionary<string, MeshData>(); if (Encoding.ASCII.GetString(b, 0, 4) != "SBM1") throw new InvalidDataException("maillage inconnu"); int o = 4; int I() { int v = BitConverter.ToInt32(b, o); o += 4; return v; } float F() { float v = BitConverter.ToSingle(b, o); o += 4; return v; }
        int n = I(); for (int k = 0; k < n; k++) { int l = I(); var name = Encoding.UTF8.GetString(b, o, l); o += l; int nv = I(), ni = I(); var m = new MeshData(); for (int i = 0; i < nv; i++) m.Add(new(F(), F(), F()), new(F(), F(), F()), new(F(), F(), F(), F()), new(F(), F()), new(0, 0, 1, 1)); for (int i = 0; i < ni; i++) m.I.Add(I()); d[name] = m; }
        return d;
    }
}
