using SousBois.Sim;
namespace SousBois;

/// <summary>Ce que chaque saison change à l'image.</summary>
public static class Seasons
{
    public readonly record struct Look(float Leaf, float Autumn, float Snow, float Wet, float Sun, float Cloud, float Mist, float Wind, float Exposure, float Contrast);
    public static Look Of(Season s) => s switch
    {
        Season.Spring => new(.74f, 0, 0, .35f, 1, .30f, .0015f, .34f, 1.38f, 1.75f), Season.Summer => new(1, 0, 0, .05f, 1.05f, .22f, .0011f, .28f, 1.52f, 1.72f), Season.Autumn => new(.66f, 1, 0, .55f, .95f, .45f, .0030f, .42f, 1.40f, 1.62f), _ => new(.0f, 1, 1, .1f, 1.0f, .30f, .0022f, .22f, .98f, 1.56f),
    };
    public static (float Day, float Hour) Moment(Season s) => s switch { Season.Spring => (125, 8.35f), Season.Summer => (185, 8.1f), Season.Autumn => (298, 9.9f), _ => (15, 10.4f) };
}
