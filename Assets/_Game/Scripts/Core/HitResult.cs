namespace SekiroLike.Core
{
    // HitResult lets attackers react to parries, blocks, normal hits, or invalid targets.
    public enum HitResult
    {
        None,
        Hit,
        Blocked,
        Deflected,
        Parried,
        Killed
    }
}
