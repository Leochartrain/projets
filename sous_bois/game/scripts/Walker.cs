using Godot;
using SousBois.Sim;
using V2 = System.Numerics.Vector2;
namespace SousBois;

/// <summary>Le promeneur : marche, course, accroupi. Hauteur d'œil réelle, pas de réticule.</summary>
public sealed class Walker
{
    readonly Main _m; public Vector2 P; public float Yaw, Pitch, Eye = 1.66f, Speed; Vector2 _v; float _phase; public float Arc; public int Side = 1; public Action<int>? Foot;
    /// <summary>Départ, regard un peu à gauche du sentier.</summary>
    public const float Start = Relief.Gate; public Walker(Main m) { _m = m; var (p, d) = m.Relief.OnTrail(Start); P = new(p.X, p.Y); Yaw = MathF.Atan2(-d.X, -d.Y) + .14f; Pitch = -.09f; Place(0); }
    public bool Sway = true; public float Mouse = 1; /* 0 : normale, 1 : haut et bas inversés, 2 : les deux axes */ public int Invert; /// <summary>Regarder attentivement (clic droit) : un écran montre bien moins de détails que l'œil, on resserre donc le champ.</summary>
    public float Focus; public const float Closer = 2.7f; float Zoom => Mathf.Lerp(1, Closer, Focus * Focus * (3 - 2 * Focus)); public float Field(float fov) => Mathf.RadToDeg(2 * MathF.Atan(MathF.Tan(Mathf.DegToRad(fov) / 2) / Zoom));
    public void Look(Vector2 d) { float k = .0022f * Mouse / Zoom; Yaw -= d.X * (Invert == 2 ? -k : k); Pitch = Math.Clamp(Pitch - d.Y * (Invert > 0 ? -k : k), -1.45f, 1.45f); }
    public void Step(float dt)
    {
        static bool K(Key k) => Input.IsPhysicalKeyPressed(k); var i = new Vector2((K(Key.D) || K(Key.Right) ? 1 : 0) - (K(Key.A) || K(Key.Left) ? 1 : 0), (K(Key.S) || K(Key.Down) ? 1 : 0) - (K(Key.W) || K(Key.Up) ? 1 : 0)); bool low = K(Key.Ctrl) || K(Key.C), run = K(Key.Shift) && !low; Focus = Mathf.MoveToward(Focus, Input.IsMouseButtonPressed(MouseButton.Right) ? 1 : 0, dt * 3.2f); Move(i, low, run, dt); Place(dt);
    }
    public void Move(Vector2 i, bool low, bool run, float dt)
    {
        if (i.LengthSquared() > 1) i = i.Normalized(); float max = (low ? .55f : run ? 3.6f : 1.35f) * (1 - .45f * Focus); float c = MathF.Cos(Yaw), s = MathF.Sin(Yaw); var want = new Vector2(i.X * c + i.Y * s, -i.X * s + i.Y * c) * max;
        float up = 0; if (want.LengthSquared() > .01f) { var d = want.Normalized(); up = (_m.Relief.Height(P.X + d.X * .5f, P.Y + d.Y * .5f) - _m.Relief.Height(P.X, P.Y)) / .5f; } want *= Math.Clamp(1 - up * .75f, .25f, 1.1f); _v = _v.Lerp(want, 1 - MathF.Exp(-dt * 7)); var n = P + _v * dt; n = _m.Relief.Block(n.X, n.Y, _m.Forest) is var q ? new Vector2(q.X, q.Y) : n; Speed = (n - P).Length() / MathF.Max(dt, 1e-4f); Arc += (n - P).Length(); P = n; Eye = Mathf.Lerp(Eye, low ? .72f : 1.66f, 1 - MathF.Exp(-dt * 6));
    }
    public void Place(float dt)
    {
        float b = _phase; _phase += Speed * dt * Mathf.Lerp(4.1f, 2.5f, Relief.Smoothstep(1.6f, 3.3f, Speed)); { float a0 = MathF.Floor((b * 2 - 4.71f) / Mathf.Tau), a1 = MathF.Floor((_phase * 2 - 4.71f) / Mathf.Tau); if (a1 > a0 && Speed > .12f) { Side = -Side; Foot?.Invoke(Side); } } float k = Sway ? MathF.Min(1, Speed / 1.3f) * (1 - .6f * Focus) : 0, y = _m.Relief.Height(P.X, P.Y); var cam = _m.Camera; cam.Position = new(P.X, y + Eye + MathF.Sin(_phase * 2) * .014f * k, P.Y); cam.Rotation = new(Pitch + MathF.Sin(_phase * 2 + .6f) * .0016f * k, Yaw, MathF.Sin(_phase) * .0024f * k);
    }
}
