namespace SekiroLike.Core
{
    // IPierceCounterResponder lets a defender intercept a pierce attack before normal damage resolution.
    public interface IPierceCounterResponder
    {
        // attacker is the combatant that owns the incoming pierce hit; returning true consumes the hit completely.
        bool TryResolvePierceCounter(Combatant attacker);
    }
}
