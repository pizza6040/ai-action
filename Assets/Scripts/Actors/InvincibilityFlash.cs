using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Makes the player sprite flash and glow while invincible.
    /// Modulates alpha and brightens color during invincibility duration.
    /// </summary>
    public class InvincibilityFlash : MonoBehaviour
    {
        SpriteRenderer _sprite;
        PlayerStats _stats;
        readonly float _flashSpeed = 8f;
        Color _normalColor;

        void Awake()
        {
            _sprite = GetComponent<SpriteRenderer>();
            _stats = GetComponent<PlayerStats>();
            if (_sprite != null)
                _normalColor = _sprite.color;
        }

        void Update()
        {
            if (_sprite == null || _stats == null) return;

            if (_stats.IsInvincible)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * _flashSpeed * Mathf.PI);
                var color = Color.Lerp(_normalColor, Color.white, wave * 0.6f);
                color.a = Mathf.Lerp(0.6f, 1f, wave);
                _sprite.color = color;
            }
            else
            {
                _sprite.color = _normalColor;
            }
        }
    }
}
