using UnityEngine;
using UnityEngine.InputSystem;

namespace AIAction
{
    [RequireComponent(typeof(Health))]
    public class PlayerController : MonoBehaviour
    {
        Health _health;
        PlayerStats _stats;
        float _fireTimer;
        Vector2 _lastMoveDir = Vector2.right;

        static float ClampX => GameConfig.ArenaHalfWidth  - GameConfig.PlayerSize * 0.5f;
        static float ClampY => GameConfig.ArenaHalfHeight - GameConfig.PlayerSize * 0.5f;

        void Awake()
        {
            _health = GetComponent<Health>();
            _stats  = GetComponent<PlayerStats>();
        }

        void OnEnable()  { if (_health != null) _health.OnDied += HandleDied; }
        void OnDisable() { if (_health != null) _health.OnDied -= HandleDied; }

        void HandleDied() { GameManager.Instance?.TriggerGameOver(); }

        void Update()
        {
            // Freeze all input while paused for level-up selection.
            if (Time.timeScale < 0.01f) return;

            var gm = GameManager.Instance;
            if (gm == null) return;

            if (gm.State == GameState.GameOver) { HandleRestartInput(); return; }

            HandleMovement();
            HandleFiring();
            HandleAbilityInput();
        }

        void HandleRestartInput()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame)
                GameManager.Instance.Restart();
        }

        void HandleMovement()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            Vector2 move = Vector2.zero;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  move.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    move.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  move.y -= 1f;

            if (move.sqrMagnitude > 1f) move.Normalize();
            if (move.sqrMagnitude > 1e-6f) _lastMoveDir = move.normalized;

            float speed = _stats != null ? _stats.MoveSpeed : GameConfig.PlayerMoveSpeed;
            Vector3 pos = transform.position;
            pos += (Vector3)(move * speed * Time.deltaTime);
            pos.x = Mathf.Clamp(pos.x, -ClampX, ClampX);
            pos.y = Mathf.Clamp(pos.y, -ClampY, ClampY);
            pos.z = 0f;
            transform.position = pos;

            // Feed last move direction to Dash ability.
            if (_stats != null && _stats.DashAbility is AbilityDash dash)
                dash.LastMoveDir = _lastMoveDir;
        }

        void HandleFiring()
        {
            _fireTimer -= Time.deltaTime;

            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.isPressed) return;
            if (_stats != null && _stats.IsChargingShot) return;
            if (_fireTimer > 0f) return;

            Vector2 baseDir = AimDirection(mouse);
            if (baseDir.sqrMagnitude < 1e-6f) return;

            float cd = _stats != null ? _stats.FireCooldown : GameConfig.FireCooldown;
            _fireTimer = cd;

            int extra = _stats != null ? _stats.ExtraProjectiles : 0;
            float[] angles = extra == 0 ? new[] { 0f }
                           : extra == 1 ? new[] { -10f, 10f }
                           : extra == 2 ? new[] { -15f, 0f, 15f }
                                        : new[] { -20f, -10f, 0f, 10f, 20f };

            foreach (float ang in angles)
                Projectile.Spawn(transform.position, Quaternion.Euler(0f, 0f, ang) * baseDir);
        }

        void HandleAbilityInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.spaceKey.wasPressedThisFrame) _stats?.DashAbility?.Activate();
            if (kb.qKey.wasPressedThisFrame)     _stats?.ExplosionAbility?.Activate();
        }

        Vector2 AimDirection(Mouse mouse)
        {
            var cam = Camera.main;
            if (cam == null) return Vector2.zero;
            Vector3 screen = mouse.position.ReadValue();
            screen.z = Mathf.Abs(cam.transform.position.z);
            return ((Vector2)cam.ScreenToWorldPoint(screen) - (Vector2)transform.position).normalized;
        }
    }
}
