namespace SousBois.Sim;

/// <summary>Bruits de matière calculés (vent, eau, pas, ailes), en attendant de vrais enregistrements dans references/. Jamais de voix d'animal ici.</summary>
public static class Synth
{
    const int R = Mixer.Rate;
    /// <summary>Filtre passe-bande à deux pôles.</summary>
    struct Band { float _a1, _a2, _g, _y1, _y2, _x1, _x2; public Band(float f, float q) { float w = MathF.Tau * MathF.Min(f, R * .47f) / R, r = MathF.Exp(-w / (2 * q)); _a1 = 2 * r * MathF.Cos(w); _a2 = -r * r; _g = (1 - r * r) * .5f; _y1 = _y2 = _x1 = _x2 = 0; } public float Next(float x) { float y = _g * (x - _x2) + _a1 * _y1 + _a2 * _y2; _x2 = _x1; _x1 = x; _y2 = _y1; _y1 = y; return y; } }
    static float N(Random r) => r.NextSingle() * 2 - 1; static float U(Random r, float a, float b) => a + (b - a) * r.NextSingle(); static float Expo(Random r) => -MathF.Log(1 - r.NextSingle() * .9999f);
    static float[] Peak(float[] d, float to = .9f) { float m = 1e-6f; foreach (var v in d) m = MathF.Max(m, MathF.Abs(v)); for (int i = 0; i < d.Length; i++) d[i] *= to / m; return d; }
    /// <summary>Raccord invisible entre la fin et le début.</summary>
    static float[] Ring(float[] d, int x) { int n = d.Length - x; var o = new float[n]; Array.Copy(d, o, n); for (int i = 0; i < x; i++) { float t = i / (float)x; o[i] = d[i] * MathF.Sqrt(t) + d[n + i] * MathF.Sqrt(1 - t); } return o; }
    /// <summary>Petit choc : sinusoïde amortie, plus un souffle très bref.</summary>
    static void Hit(float[] d, float at, float f, float tau, float a, Random r) { int o = (int)(at * R), n = Math.Min((int)(tau * 7 * R), d.Length - o); if (o < 0) return; float ph = r.NextSingle() * 6.28f, w = MathF.Tau * f / R, k = MathF.Exp(-1 / (tau * R)), e = a; for (int i = 0; i < n; i++) { d[o + i] += e * MathF.Sin(ph + w * i) * MathF.Min(1, i / 6f); e *= k; } }

    /// <summary>Feuillage dans le vent : un souffle coloré et des milliers de feuilles qui se touchent.</summary>
    public static float[] Leaves(int seed, float dry)
    {
        var r = new Random(seed); int n = R * 7; var d = new float[n]; var a = new Band(1500 + 900 * dry, .45f); var b = new Band(4200 + 1200 * dry, .5f); float lp = 0, e = 0, to = .5f; for (int i = 0; i < n; i++) { if (i % 1600 == 0) to = U(r, .25f, 1); e += (to - e) * .0006f; float x = N(r); lp += (x - lp) * .5f; d[i] = (a.Next(x) * 1.0f + b.Next(lp) * .8f) * (.35f + .65f * e) * (1 - .35f * dry); }
        int g = (int)(7 * (700 + 700 * dry)); for (int i = 0; i < g; i++) Hit(d, U(r, 0, 6.95f), U(r, 1500, 5200 + 2600 * dry), U(r, .0004f, .0018f), .05f * Expo(r) * (.6f + dry), r); return Peak(Ring(d, R));
    }
    /// <summary>Vent d'hiver dans les branches nues : souffle grave et lent.</summary>
    public static float[] Bare(int seed) { var r = new Random(seed); int n = R * 8; var d = new float[n]; var a = new Band(210, .6f); var b = new Band(620, 1.4f); var c = new Band(1500, .7f); float e = 0, to = .5f; for (int i = 0; i < n; i++) { if (i % 6400 == 0) to = U(r, .1f, 1); e += (to - e) * .00012f; float x = N(r); d[i] = a.Next(x) * (.7f + .3f * e) + b.Next(x) * .45f * e * e + c.Next(x) * .12f * e; } return Peak(Ring(d, R)); }

    /// <summary>Ruisseau : des bulles, chacune une note brève dont la hauteur dépend de sa taille, par bouffées.</summary>
    public static float[] Brook(int seed)
    {
        var r = new Random(seed); int n = R * 9; var d = new float[n]; float t = 0, pulse = 1, next = 0; while (t < 8.95f)
        {
            if (t > next) { pulse = .25f + 1.6f * MathF.Pow(r.NextSingle(), 1.6f); next = t + U(r, .06f, .32f); } t += Expo(r) / (230 * pulse); float mm = .55f * MathF.Pow(1 - r.NextSingle() * .985f, -.62f); if (mm > 7) continue; float m = mm / 1000, f = 3 / m, del = .13f / m + .0072f * MathF.Pow(m, -1.5f), sig = r.NextSingle() < .35f ? U(r, .02f, .14f) * del : 0, a = MathF.Pow(mm, 1.35f) * .02f * (.3f + Expo(r)); int o = (int)(t * R), c = Math.Min((int)(6 / del * R), n - o); double ph = 0; float k = MathF.Exp(-del / R), e = a; for (int i = 0; i < c; i++) { ph += Math.Tau * f * (1 + sig * i / R) / R; d[o + i] += e * (float)Math.Sin(ph) * MathF.Min(1, i / 10f); e *= k; }
        }
        var lo = new Band(520, .5f); var hi = new Band(2600, .5f); for (int i = 0; i < n; i++) { float x = N(r); d[i] += lo.Next(x) * .020f + hi.Next(x) * .012f; } return Peak(Ring(d, R));
    }

    /// <summary>Un pas : talon, déroulé, poussée. Chaque sol a sa matière ; chaque numéro est une variation.</summary>
    public static float[] Step(string ground, int seed, float wet, bool run)
    {
        var r = new Random(seed * 131 + ground.Length * 7 + ground[0]); float len = run ? .34f : .52f, toe = run ? U(r, .09f, .13f) : U(r, .19f, .27f); var d = new float[(int)(len * R)];
        void Crackle(float at, float dur, int n, float lo, float hi, float a, float tau) { for (int i = 0; i < n; i++) { float t = at + dur * MathF.Pow(r.NextSingle(), 1.7f); Hit(d, t, U(r, lo, hi) * (r.NextSingle() < .5f ? 1 : .6f), tau * U(r, .4f, 1.6f), a * MathF.Pow(r.NextSingle(), 2.2f), r); } }
        void Hush(float at, float dur, float f, float q, float a) { var b = new Band(f, q); int o = (int)(at * R), n = Math.Min((int)(dur * 4 * R), d.Length - o); for (int i = 0; i < n; i++) { float u = i / (dur * R); d[o + i] += b.Next(N(r)) * a * MathF.Min(1, u * 14) * MathF.Exp(-u * 2.2f); } }
        void Thud(float at, float f, float tau, float a) { int o = (int)(at * R), n = Math.Min((int)(tau * 7 * R), d.Length - o); double ph = 0; for (int i = 0; i < n; i++) { float u = i / (float)R; ph += Math.Tau * f * (1 + .7f * MathF.Exp(-u / .012f)) / R; d[o + i] += a * (float)Math.Sin(ph) * MathF.Exp(-u / tau) * MathF.Min(1, i / 40f); } }
        float w = run ? 1.35f : 1; switch (ground)
        {
            case "feuilles": Thud(0, U(r, 70, 95), .028f, .30f * w); Crackle(0, .085f, (int)(170 * w), 900, 7200 - 2600 * wet, .60f, .0011f); Hush(.002f, .055f, 2300 - 900 * wet, .5f, .85f); Crackle(.05f, .14f, 45, 1200, 6000, .22f, .0009f); Crackle(toe, .11f, (int)(120 * w), 1000, 7600 - 2600 * wet, .48f, .0010f); Hush(toe, .05f, 2900 - 1000 * wet, .5f, .55f); break;
            case "terre": Thud(0, U(r, 82, 110), .032f, .62f * w); Hush(0, .022f, 620, .6f, .55f); Crackle(0, .05f, 26, 700, 3200, .16f, .0012f); Hush(toe, .030f, 900, .6f, .22f); Crackle(toe, .06f, 18, 900, 3600, .12f, .001f); break;
            case "mousse": Thud(0, U(r, 62, 84), .038f, .46f * w); Hush(0, .045f, 380, .6f, .46f); Hush(toe, .05f, 700, .5f, .14f); Crackle(.01f, .1f, 10, 900, 2600, .05f, .001f); break;
            case "boue": Thud(0, U(r, 66, 88), .036f, .48f * w); { var b = new Band(420, 1.6f); int n = (int)(.16f * R); for (int i = 0; i < n; i++) { float u = i / (float)n; if (i % 64 == 0) b = new Band(340 + 900 * u * u, 2.2f); d[(int)(.02f * R) + i] += b.Next(N(r)) * 1.5f * MathF.Sin(MathF.PI * MathF.Sqrt(u)) * (.4f + .6f * r.NextSingle()); } } for (int i = 0; i < 7; i++) Hit(d, .03f + toe * r.NextSingle() * 1.3f, U(r, 380, 1300), U(r, .004f, .011f), U(r, .05f, .28f), r); Hush(toe, .06f, 1100, .8f, .40f); break;
            case "racine": Thud(0, U(r, 120, 170), .022f, .55f * w); Hit(d, .001f, U(r, 210, 330), .017f, .55f, r); Hit(d, .002f, U(r, 460, 760), .010f, .30f, r); Hush(0, .018f, 1500, .6f, .32f); Crackle(.02f, .10f, 22, 900, 4200, .12f, .001f); Hush(toe, .035f, 1700, .5f, .16f); break;
            case "pierre": Thud(0, U(r, 95, 130), .014f, .40f * w); for (int i = 0; i < 5; i++) Hit(d, i * .003f, U(r, 1100, 3900), U(r, .0015f, .004f), .32f, r); Crackle(0, .06f, 60, 1800, 8500, .22f, .0007f); Hush(toe, .045f, 3400, .6f, .30f); break;
            case "neige": Thud(0, U(r, 60, 80), .030f, .26f * w); { var b = new Band(1150, .55f); int n = (int)(.21f * R); float g = 0; for (int i = 0; i < n; i++) { float u = i / (float)n; if (i % 90 == 0) g = MathF.Pow(r.NextSingle(), 1.4f); d[i] += b.Next(N(r)) * 1.5f * (.25f + .75f * g) * MathF.Sin(MathF.PI * MathF.Pow(u, .55f)); } } Crackle(0, .20f, 150, 500, 3600, .26f, .0016f); Crackle(toe, .09f, 60, 600, 4200, .20f, .0014f); break;
            default: Hush(0, .09f, 900, .5f, .9f); for (int i = 0; i < 16; i++) Hit(d, .3f * r.NextSingle(), U(r, 500, 2600), U(r, .003f, .009f), U(r, .05f, .35f), r); break; // eau
        }
        int f0 = d.Length - (int)(.05f * R); for (int i = f0; i < d.Length; i++) d[i] *= 1 - (i - f0) / (float)(d.Length - f0); return Peak(d, .8f * U(r, .75f, 1));
    }
    /// <summary>Brindille sèche qui casse.</summary>
    public static float[] Twig(int seed) { var r = new Random(seed); var d = new float[(int)(.16f * R)]; int n = r.Next(1, 4); for (int k = 0; k < n; k++) { float t = k * U(r, .004f, .03f); for (int i = 0; i < 5; i++) Hit(d, t, U(r, 700, 3600), U(r, .001f, .005f), U(r, .2f, 1), r); } return Peak(d); }
    /// <summary>Battements d'ailes : un souffle par battement ; claque pour le ramier.</summary>
    public static float[] Wings(int seed, float hz, float size, int beats, bool clap)
    {
        var r = new Random(seed); var d = new float[(int)((beats / hz + .12f) * R)]; for (int k = 0; k < beats; k++) { float at = k / hz * U(r, .97f, 1.03f), a = MathF.Sin(MathF.PI * (k + 1.2f) / (beats + 1.5f)); var b = new Band(2600 - 1900 * size, .5f); var c = new Band(5200 - 3300 * size, .6f); int o = (int)(at * R), n = Math.Min((int)(.62f / hz * R), d.Length - o); for (int i = 0; i < n; i++) { float u = i / (float)n, e = MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(u, .6f)), 2), x = N(r); d[o + i] += (b.Next(x) + .5f * c.Next(x)) * e * a; } if (clap) for (int i = 0; i < 6; i++) Hit(d, at + U(r, 0, .004f), U(r, 500, 2600), U(r, .0015f, .005f), U(r, .1f, .35f) * a, r); }
        return Peak(d);
    }
    /// <summary>Bec sur l'écorce.</summary>
    public static float[] Tap(int seed) { var r = new Random(seed); var d = new float[(int)(.09f * R)]; Hit(d, 0, U(r, 700, 1100), .006f, .8f, r); Hit(d, 0, U(r, 1700, 2600), .003f, .6f, r); Hit(d, .0005f, U(r, 3200, 4800), .0012f, .5f, r); return Peak(d); }
    /// <summary>Goutte tombée d'une feuille sur la litière.</summary>
    public static float[] Drop(int seed) { var r = new Random(seed); var d = new float[(int)(.10f * R)]; Hit(d, 0, U(r, 1400, 3400), U(r, .0012f, .003f), .8f, r); if (r.NextSingle() < .5f) Hit(d, .001f, U(r, 300, 700), .006f, .5f, r); for (int i = 0; i < 6; i++) Hit(d, U(r, 0, .012f), U(r, 2500, 7000), .0007f, U(r, .05f, .3f), r); return Peak(d); }
    /// <summary>Bourdon : battement grave et ses harmoniques, légèrement instable (bourdonnement d'aile, pas une voix).</summary>
    public static float[] Hum(int seed, float f) { var r = new Random(seed); int n = R * 5; var d = new float[n]; double ph = 0; float w = 0, to = 0; var b = new Band(700, .7f); for (int i = 0; i < n; i++) { if (i % 900 == 0) to = U(r, -1, 1); w += (to - w) * .0012f; ph += f * (1 + .035f * w) / R; float x = 0, p = (float)(ph - Math.Floor(ph)); for (int k = 1; k <= 7; k++) x += MathF.Sin(MathF.Tau * p * k + k * k * .7f) / MathF.Pow(k, 1.05f); d[i] = x * (.85f + .15f * w) + b.Next(N(r)) * .25f; } return Peak(Ring(d, R / 2)); }
}
