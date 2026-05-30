using System.Collections;
using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Briefly flashes the owning <see cref="SpriteRenderer"/> toward a hit color when its
    /// <see cref="Health"/> reports damage, then restores the original tint. Fully
    /// self-contained: attached at runtime by the bootstrap / enemy spawner, and tolerant
    /// of a missing <see cref="SpriteRenderer"/> or <see cref="Health"/> (it simply no-ops).
    /// Re-triggering while a flash is active safely restarts the effect.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class DamageFlash : MonoBehaviour
    {
        const float FlashDuration = 0.08f;
        static readonly Color FlashColor = Color.white;

        SpriteRenderer _renderer;
        Health _health;
        PlayerStats _stats;

        Color _baseColor;
        bool _hasBaseColor;
        Coroutine _flashRoutine;

        void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _health = GetComponent<Health>();
            _stats = GetComponent<PlayerStats>();

            if (_renderer != null)
            {
                _baseColor = _renderer.color;
                _hasBaseColor = true;
            }

            if (_health != null)
                _health.OnDamaged += HandleDamaged;
        }

        void OnDestroy()
        {
            if (_health != null)
                _health.OnDamaged -= HandleDamaged;
        }

        void HandleDamaged(Vector2 hitDirection)
        {
            if (_renderer == null)
                return;

            if (_stats != null && _stats.IsInvincible)
                return;

            // Capture the resting color lazily in case it was set after Awake.
            if (!_hasBaseColor)
            {
                _baseColor = _renderer.color;
                _hasBaseColor = true;
            }

            // Overwrite any in-flight flash: restore base first, then restart cleanly.
            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
                _renderer.color = _baseColor;
            }

            // Only run the coroutine while active in the hierarchy; otherwise just snap.
            if (isActiveAndEnabled)
                _flashRoutine = StartCoroutine(FlashRoutine());
        }

        IEnumerator FlashRoutine()
        {
            _renderer.color = FlashColor;
            yield return new WaitForSeconds(FlashDuration);
            if (_renderer != null)
                _renderer.color = _baseColor;
            _flashRoutine = null;
        }
    }
}
