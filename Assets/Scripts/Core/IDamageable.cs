using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Anything that can take damage (player, enemies). Implemented by <see cref="Health"/>.
    /// Shared contract authored by the coordinator — do not change the signature.
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }

        /// <param name="amount">Positive damage amount.</param>
        /// <param name="hitDirection">Normalized direction from attacker toward this target (for knockback / fx). May be Vector2.zero.</param>
        void TakeDamage(float amount, Vector2 hitDirection);
    }
}
