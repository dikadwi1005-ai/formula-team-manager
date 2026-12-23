namespace Gridforge.Core {
/// <summary>Original mobile safety coupe profiles: station Z, half-width, bottom and top.
/// </summary>
public static class SafetyCarShape {
    public static readonly float[] Body={
        -2.26f,.76f,.38f,.79f,
        -2.12f,.90f,.31f,.91f,
        -1.65f,.98f,.29f,.99f,
        -1.02f,.96f,.29f,.98f,
        -.25f,.91f,.29f,.94f,
        .65f,.92f,.29f,.91f,
        1.46f,.97f,.30f,.92f,
        1.97f,.94f,.32f,.84f,
        2.27f,.78f,.36f,.70f
    };
    public static readonly float[] Cabin={
        -1.38f,.81f,.90f,.98f,
        -1.04f,.76f,.92f,1.22f,
        -.62f,.70f,.92f,1.48f,
        .15f,.68f,.91f,1.49f,
        .49f,.73f,.90f,1.36f,
        .94f,.82f,.87f,.96f
    };
    public static readonly float[] Roof={
        -.83f,.57f,1.36f,1.40f,
        -.61f,.59f,1.45f,1.52f,
        .12f,.58f,1.46f,1.53f,
        .38f,.61f,1.37f,1.43f
    };
}
}
