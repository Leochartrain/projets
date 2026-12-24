namespace SousBois.Sim;

/// <summary>Allures des mammifères de la forêt.</summary>
public static class Species4
{
    public static readonly Gait Roe = new(), Fawn = Roe with { NeckIdle = .05f, Lift = .16f };
    public static readonly Gait Hind = Roe with { NeckIdle = .22f, NeckWalk = .46f, NeckAlert = -.02f, Lift = .11f }, Stag = Roe with { NeckIdle = .46f, NeckWalk = .62f, NeckAlert = .06f, Lift = .09f };
    public static readonly Gait Fox = new() { Lift = .09f, Fold = 1.0f, Spine = .26f, NeckIdle = .55f, NeckWalk = .85f, NeckAlert = .15f, HeadLevel = .25f, Trot = .62f, Bound = .6f, TailRest = -.55f, TailRun = .15f, TailSwing = .08f };
    public static readonly Gait Cub = Fox with { Lift = .13f, NeckIdle = .35f, NeckWalk = .5f, TailRest = -.35f, TailSwing = .22f };
    public static readonly Gait Boar = new() { Lift = .09f, Fold = .9f, Spine = .12f, Nod = .06f, NeckIdle = .1f, NeckWalk = .2f, NeckAlert = -.12f, HeadLevel = -1.1f, Bound = .3f, TailRest = 0, TailSwing = .35f };
    public static readonly Gait Piglet = Boar with { Lift = .12f, TailSwing = .5f };
}
