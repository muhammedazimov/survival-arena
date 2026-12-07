namespace SurvivalArena.Combat
{
    public interface IDamageable
    {
        bool IsAlive { get; }
        bool TakeDamage(float amount);
    }
}
