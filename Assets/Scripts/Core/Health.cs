using System;
using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Pure health component for any damageable actor (player, enemies).
    /// Implements <see cref="IDamageable"/>. Holds no rendering, input, or physics —
    /// callers (PlayerController / EnemyAI) subscribe to the events to react.
    /// Initial values come from <see cref="GameConfig"/> via the caller passing them into <see cref="Init"/>.
    /// </summary>
    public class Health : MonoBehaviour, IDamageable
    {
        /// <summary>Maximum health, set by <see cref="Init"/>.</summary>
        public float Max { get; private set; }

        /// <summary>Current health, always within [0, Max].</summary>
        public float Current { get; private set; }

        /// <summary>True while there is health remaining.</summary>
        public bool IsAlive => Current > 0f;

        /// <summary>Fired on Init, on damage, and on heal. Carries (current, max).</summary>
        public event Action<float, float> OnHealthChanged;

        /// <summary>Fired when damage is applied while alive. Carries the hit direction (for fx / knockback).</summary>
        public event Action<Vector2> OnDamaged;

        /// <summary>Fired exactly once, the moment Current reaches 0.</summary>
        public event Action OnDied;

        // Guards OnDied so it can only ever fire a single time, even if TakeDamage
        // is somehow re-entered or called again on the same frame as death.
        private bool _diedFired;

        /// <summary>
        /// Initializes max and current to <paramref name="max"/> and notifies listeners.
        /// Safe to call again to reset/respawn (clears the death latch).
        /// </summary>
        public void Init(float max)
        {
            Max = Mathf.Max(0f, max);
            Current = Max;
            _diedFired = false;
            OnHealthChanged?.Invoke(Current, Max);
        }

        /// <summary>
        /// Applies positive damage. Ignored once dead. Current is clamped to [0, Max].
        /// Fires OnHealthChanged and OnDamaged when alive; fires OnDied once if this hit drops to 0.
        /// </summary>
        /// <param name="amount">Positive damage amount. Non-positive values are ignored.</param>
        /// <param name="hitDirection">Direction from attacker toward this target. May be Vector2.zero.</param>
        public void TakeDamage(float amount, Vector2 hitDirection)
        {
            // Dead actors absorb nothing — ensures OnDied / scoring fire only once.
            if (!IsAlive)
            {
                return;
            }

            // Ignore non-damaging "hits" so we never spuriously fire damage events.
            if (amount <= 0f)
            {
                return;
            }

            Current = Mathf.Clamp(Current - amount, 0f, Max);

            OnHealthChanged?.Invoke(Current, Max);
            OnDamaged?.Invoke(hitDirection);

            if (Current <= 0f && !_diedFired)
            {
                _diedFired = true;
                OnDied?.Invoke();
            }
        }

        /// <summary>
        /// Restores health by <paramref name="amount"/>, clamped to Max.
        /// Ignored once dead and for non-positive amounts. Fires OnHealthChanged when applied.
        /// </summary>
        public void Heal(float amount)
        {
            // No reviving via Heal — death is permanent until Init resets it.
            if (!IsAlive)
            {
                return;
            }

            if (amount <= 0f)
            {
                return;
            }

            Current = Mathf.Clamp(Current + amount, 0f, Max);
            OnHealthChanged?.Invoke(Current, Max);
        }
    }
}
