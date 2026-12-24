namespace SousBois.Sim;

/// <summary>Manière de vivre d'une espèce d'oiseau. Hauteurs et distances en mètres, durées en secondes.</summary>
public sealed record BirdKind(string Name, string Male, string Female, string? Young = null)
{
    /// <summary>Hauteur des postes de chant, et des perchoirs ordinaires.</summary>
    public float PostLow = 3, PostHigh = 8, Low = 1, High = 6; public float Territory = 32;
    /// <summary>Part du temps passée au sol, sur les troncs ; le reste dans le feuillage.</summary>
    public float Ground = .3f, Trunk = 0; /* longueur d'un saut, et part de course (merle, grive) */ public float Hop = .11f, Run = 0;
    /// <summary>Distance de fuite devant un marcheur calme, et portée de l'ouïe.</summary>
    public float Flight = 8, Hearing = 26;
    /// <summary>Vol : vitesse, battements par seconde, ondulation (amplitude), amplitude de l'aile, part de plané.</summary>
    public float Speed = 8, Flap = 14, Bounce = .22f, Stroke = 1.05f, Glide = 0;
    /// <summary>Tenue : inclinaison du corps par rapport au modèle, queue relevée, révérences, battements de queue.</summary>
    public float Pitch = 0, TailUp = 0, Bob = 0, Flick = 0; public float Toe = .02f;
    /// <summary>Envie de chanter selon la saison (printemps, été, automne, hiver), silence entre deux phrases.</summary>
    public float[] Song = [1, .4f, .1f, .1f]; public float GapLow = 3, GapHigh = 7; /* présence : 0 absent */ public float[] Here = [1, 1, 1, 1];
    /// <summary>Rôle dans les alarmes : donne l'alerte au promeneur, vient houspiller la chouette.</summary>
    public float Alarmist = .3f; public bool Mobs = true;
    /// <summary>Signal de territoire du mâle et de la femelle : chant, ou tambourinage. Vide : se tait. Portée de la voix.</summary>
    public string Cock = "chant", Hen = ""; public float Carry = 170;
    /// <summary>Pic : chante et fuit sur l'écorce, passe derrière le tronc quand on le regarde. Cadence des coups de bec (radians par seconde). Voyageur : va de gros tronc en gros tronc dans toute la forêt. Sonde : durée d'une fouille au sol.</summary>
    public bool Pic, Roams; public float Peck = 34, Probe = 0;

    public static readonly BirdKind Robin = new("rougegorge", "rougegorge", "rougegorge", "rougegorge_jeune") { PostLow = 2.2f, PostHigh = 9, Low = .5f, High = 2.6f, Ground = .45f, Territory = 26, Flight = 5.5f, Bob = .8f, Flick = .5f, Pitch = .10f, Song = [1, .15f, .9f, .6f], GapLow = 3, GapHigh = 6.5f, Alarmist = .4f };
    public static readonly BirdKind Blackbird = new("merle", "merle", "merlette", "merle_jeune") { PostLow = 6, PostHigh = 16, Low = .6f, High = 4, Ground = .7f, Hop = .22f, Run = .65f, Territory = 38, Flight = 12, Hearing = 34, Speed = 10, Flap = 10, Bounce = .10f, TailUp = .3f, Flick = .6f, Toe = .03f, Song = [.9f, .7f, 0, 0], GapLow = 2.5f, GapHigh = 6, Alarmist = 1 };
    public static readonly BirdKind Thrush = new("grive", "grive", "grive") { PostLow = 10, PostHigh = 24, Low = 1, High = 6, Ground = .6f, Hop = .20f, Run = .6f, Territory = 44, Flight = 14, Hearing = 34, Speed = 10.5f, Flap = 10, Bounce = .06f, Toe = .03f, Song = [1, .5f, 0, .1f], GapLow = 1, GapHigh = 2.5f, Alarmist = .5f, Here = [1, 1, 1, .6f] };
    public static readonly BirdKind Wren = new("troglodyte", "troglodyte", "troglodyte") { PostLow = .8f, PostHigh = 4, Low = .15f, High = 1.4f, Ground = .4f, Hop = .07f, Territory = 28, Flight = 4.5f, Speed = 7, Flap = 19, Bounce = .02f, TailUp = .2f, Bob = .6f, Flick = .5f, Pitch = .05f, Toe = .015f, Song = [1, .7f, .4f, .3f], GapLow = 4, GapHigh = 10, Alarmist = .7f };
    public static readonly BirdKind Chaffinch = new("pinson", "pinson", "pinsonne") { PostLow = 6, PostHigh = 16, Low = 3, High = 12, Ground = .25f, Territory = 32, Flight = 9, Speed = 9.5f, Flap = 15, Bounce = .38f, Song = [1, .5f, 0, 0], GapLow = 5, GapHigh = 11 };
    public static readonly BirdKind Blackcap = new("fauvette", "fauvette", "fauvette") { PostLow = 4, PostHigh = 11, Low = 2, High = 8, Ground = 0, Territory = 34, Flight = 7, Song = [1, .5f, 0, 0], GapLow = 4, GapHigh = 9, Here = [1, 1, 0, 0] };
    public static readonly BirdKind Chiffchaff = new("pouillot", "pouillot", "pouillot") { PostLow = 9, PostHigh = 20, Low = 4, High = 16, Ground = 0, Territory = 38, Flight = 6, Speed = 7.5f, Flap = 18, Flick = 1, Toe = .012f, Song = [1, .7f, .1f, 0], GapLow = 3, GapHigh = 7, Here = [1, 1, .4f, 0] };
    public static readonly BirdKind GreatTit = new("charbonniere", "charbonniere", "charbonniere", "charbonniere_jeune") { PostLow = 4, PostHigh = 13, Low = 1.5f, High = 10, Ground = .12f, Territory = 34, Flight = 6, Bounce = .28f, Song = [.7f, .15f, .15f, .5f], GapLow = 3, GapHigh = 8, Alarmist = .8f };
    public static readonly BirdKind BlueTit = new("bleue", "bleue", "bleue") { PostLow = 5, PostHigh = 15, Low = 3, High = 14, Ground = .03f, Territory = 30, Flight = 5.5f, Speed = 7.5f, Flap = 17, Bounce = .25f, Toe = .012f, Song = [.6f, .1f, .15f, .4f], GapLow = 4, GapHigh = 9, Alarmist = .7f };
    public static readonly BirdKind MarshTit = new("nonnette", "nonnette", "nonnette") { PostLow = 3, PostHigh = 10, Low = .8f, High = 7, Ground = .1f, Territory = 40, Flight = 5, Speed = 7.5f, Flap = 17, Bounce = .25f, Toe = .012f, Song = [.5f, .1f, .1f, .3f], GapLow = 4, GapHigh = 10, Alarmist = .6f };
    public static readonly BirdKind Nuthatch = new("sittelle", "sittelle", "sittelle") { PostLow = 7, PostHigh = 18, Low = 4, High = 16, Ground = .05f, Trunk = .75f, Hop = .09f, Territory = 45, Flight = 7, Speed = 9, Flap = 14, Bounce = .20f, Song = [.7f, .2f, .3f, .5f], GapLow = 3, GapHigh = 8, Alarmist = .6f };
    public static readonly BirdKind Woodpecker = new("epeiche", "epeiche", "epeiche") { PostLow = 10, PostHigh = 22, Low = 5, High = 18, Ground = 0, Trunk = .9f, Hop = .14f, Territory = 70, Flight = 16, Hearing = 40, Speed = 11, Flap = 9, Bounce = .75f, Toe = .04f, Song = [.6f, .15f, .1f, .5f], GapLow = 8, GapHigh = 25, Alarmist = .5f, Mobs = false, Cock = "tambour", Pic = true };
    public static readonly BirdKind Black = new("picnoir", "picnoir", "picnoire") { PostLow = 10, PostHigh = 19, Low = .8f, High = 14, Ground = 0, Trunk = 1, Hop = .17f, Territory = 150, Flight = 30, Hearing = 45, Speed = 11.5f, Flap = 4.6f, Bounce = .05f, Stroke = 1.15f, Toe = .07f, Song = [.42f, .10f, .10f, .34f], GapLow = 18, GapHigh = 75, Alarmist = .6f, Mobs = false, Hen = "tambour", Carry = 420, Pic = true, Roams = true, Peck = 12 };
    public static readonly BirdKind Green = new("picvert", "picvert", "picverte") { PostLow = 9, PostHigh = 19, Low = 2, High = 12, Ground = .64f, Trunk = .3f, Hop = .17f, Territory = 90, Flight = 25, Hearing = 40, Speed = 10.5f, Flap = 8, Bounce = .60f, Stroke = 1.1f, Toe = .05f, Song = [.42f, .14f, .14f, .20f], GapLow = 15, GapHigh = 60, Alarmist = .5f, Mobs = false, Carry = 300, Pic = true, Peck = 26, Probe = 26 };
    public static readonly BirdKind Jay = new("geai", "geai", "geai") { PostLow = 6, PostHigh = 16, Low = 4, High = 14, Ground = .16f, Hop = .28f, Territory = 80, Flight = 28, Hearing = 55, Speed = 9, Flap = 5.5f, Bounce = .12f, Stroke = 1.15f, Toe = .045f, Flick = .5f, Song = [.12f, .15f, .6f, .3f], GapLow = 15, GapHigh = 60, Alarmist = 1 };
    public static readonly BirdKind Pigeon = new("ramier", "ramier", "ramier") { PostLow = 12, PostHigh = 24, Low = 10, High = 22, Ground = .1f, Hop = .1f, Run = 1, Territory = 60, Flight = 22, Hearing = 45, Speed = 14, Flap = 6, Bounce = 0, Stroke = 1.3f, Toe = .06f, Song = [.8f, 1, .1f, .05f], GapLow = 12, GapHigh = 40, Alarmist = .2f, Mobs = false };
    public static readonly BirdKind Cuckoo = new("coucou", "coucou", "coucou") { PostLow = 16, PostHigh = 28, Low = 14, High = 26, Ground = 0, Territory = 140, Flight = 45, Hearing = 60, Speed = 12, Flap = 6, Bounce = 0, Stroke = .8f, Toe = .05f, Pitch = -.25f, Song = [1, 0, 0, 0], GapLow = 20, GapHigh = 70, Here = [1, 0, 0, 0], Alarmist = 0, Mobs = false };
    public static readonly BirdKind Hawk = new("epervier", "epervier", "epervier") { PostLow = 8, PostHigh = 16, Low = 7, High = 15, Ground = 0, Territory = 150, Flight = 45, Hearing = 60, Speed = 15, Flap = 5.5f, Bounce = 0, Stroke = .8f, Glide = .55f, Toe = .05f, Song = [0, 0, 0, 0], Alarmist = 0, Mobs = false };
}
