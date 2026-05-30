using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Base class for active/passive player abilities. Tracks level (1-3), cooldown, and exposes
    /// a common interface for PlayerController input and AbilityHUD display.
    /// Subclasses override Update to add their own logic; they must call base.Update() first
    /// so the cooldown decrement runs exactly once per frame.
    /// </summary>
    public abstract class AbilityBase : MonoBehaviour
    {
        public int Level { get; protected set; } = 1;
        public float Cooldown { get; protected set; }
        public float CooldownRemaining { get; protected set; }
        public bool IsReady => CooldownRemaining <= 0f;

        public abstract string AbilityName { get; }
        public abstract string AbilityKey { get; }
        public abstract void Activate();

        public void LevelUpAbility() { Level++; OnLevelUp(Level); }
        protected abstract void OnLevelUp(int newLevel);
        protected void StartCooldown() { CooldownRemaining = Cooldown; }

        protected virtual void Update()
        {
            if (CooldownRemaining > 0f)
                CooldownRemaining -= Time.deltaTime;
        }
    }
}
