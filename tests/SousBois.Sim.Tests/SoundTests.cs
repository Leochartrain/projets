using System.Numerics;
using SousBois.Sim;
using Xunit;

public class SoundTests
{
    static float[] Tone(float f = 900, float s = 1) => [.. Enumerable.Range(0, (int)(Mixer.Rate * s)).Select(i => .5f * MathF.Sin(MathF.Tau * f * i / Mixer.Rate))];
    static (float L, float R, float Top) Level(Vector3 from, int n = 1)
    {
        var m = new Mixer(); m.Listen(Vector3.Zero, Vector3.UnitX, -Vector3.UnitZ); for (int i = 0; i < n; i++) m.Play(new Emitter { P = from + new Vector3(i * .1f, 0, 0), D = Tone(500 + i * 37), Count = Mixer.Rate, Loop = true }); var o = new float[Mixer.Block * 2]; double l = 0, r = 0; float top = 0;
        for (int b = 0; b < 240; b++) { m.Render(o); foreach (var x in o) { Assert.True(float.IsFinite(x)); top = MathF.Max(top, MathF.Abs(x)); } if (b > 100) for (int i = 0; i < o.Length; i += 2) { l += o[i] * o[i]; r += o[i + 1] * o[i + 1]; } } return ((float)Math.Sqrt(l), (float)Math.Sqrt(r), top);
    }
    [Fact] public void Plus_loin_plus_faible() { var a = Level(new(0, 0, -4)); var b = Level(new(0, 0, -30)); Assert.True(a.L > b.L * 3); }
    [Fact] public void A_droite_on_entend_a_droite() { var a = Level(new(8, 0, 0)); Assert.True(a.R > a.L * 1.2f); }
    [Fact] public void Jamais_de_saturation() => Assert.True(Level(new(0, 0, -1.2f), 24).Top <= 1);
}
