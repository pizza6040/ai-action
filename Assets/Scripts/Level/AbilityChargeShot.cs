using UnityEngine;
using UnityEngine.InputSystem;

namespace AIAction
{
    /// <summary>
    /// ChargShot ability: left-click-hold to charge for m seconds, then release to fire a projectile
    /// with n times normal damage. At Lv1 (m=0.5s, n=2x) up to Lv5 (m=0.1s, n=6x).
    /// Charge completion is indicated visually.
    /// </summary>
    public class AbilityChargeShot : AbilityBase
    {
        float _currentChargeTime;
        bool _isCharging;
        GameObject _chargeIndicatorGO;
        SpriteRenderer _indicatorSprite;
        Color _indicatorBaseColor;

        float CurrentChargeTime => Level == 1 ? GameConfig.ChargeShotTime1
                                : Level == 2 ? GameConfig.ChargeShotTime2
                                : Level == 3 ? GameConfig.ChargeShotTime3
                                : Level == 4 ? GameConfig.ChargeShotTime4
                                             : GameConfig.ChargeShotTime5;

        float CurrentDamageMultiplier => Level == 1 ? GameConfig.ChargeShotMult1
                                       : Level == 2 ? GameConfig.ChargeShotMult2
                                       : Level == 3 ? GameConfig.ChargeShotMult3
                                       : Level == 4 ? GameConfig.ChargeShotMult4
                                                    : GameConfig.ChargeShotMult5;

        bool IsFullyCharged => _currentChargeTime >= CurrentChargeTime;

        public override string AbilityName => "ChargeShot";
        public override string AbilityKey  => "LClick";

        public override void Activate()
        {
        }

        void Awake()
        {
            Level = 1;
            _currentChargeTime = 0f;
            _isCharging = false;
            CreateChargeIndicator();
        }

        void CreateChargeIndicator()
        {
            _chargeIndicatorGO = new GameObject("ChargeIndicator");
            _chargeIndicatorGO.transform.SetParent(transform, false);
            _chargeIndicatorGO.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            _indicatorSprite = _chargeIndicatorGO.AddComponent<SpriteRenderer>();
            _indicatorSprite.sprite = SpriteFactory.Square;
            _indicatorSprite.color = new Color(1f, 1f, 0f, 0.8f);
            _indicatorSprite.sortingOrder = 10;
            _chargeIndicatorGO.transform.localScale = Vector3.one * 0.3f;
            _chargeIndicatorGO.SetActive(false);
            _indicatorBaseColor = _indicatorSprite.color;
        }

        protected override void Update()
        {
            base.Update();

            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            var mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.leftButton.isPressed)
            {
                if (!_isCharging)
                {
                    _isCharging = true;
                    _currentChargeTime = 0f;
                    if (_chargeIndicatorGO != null)
                        _chargeIndicatorGO.SetActive(true);
                    var stats = PlayerStats.Instance;
                    if (stats != null)
                        stats.SetIsChargingShot(true);
                }

                _currentChargeTime += Time.deltaTime;
                UpdateChargeIndicator();
            }
            else if (_isCharging)
            {
                FireChargedShot();
                _isCharging = false;
                _currentChargeTime = 0f;
                if (_chargeIndicatorGO != null)
                    _chargeIndicatorGO.SetActive(false);
                var stats = PlayerStats.Instance;
                if (stats != null)
                    stats.SetIsChargingShot(false);
            }
        }

        void UpdateChargeIndicator()
        {
            if (_indicatorSprite == null) return;

            float progress = Mathf.Clamp01(_currentChargeTime / CurrentChargeTime);
            var color = _indicatorBaseColor;

            if (IsFullyCharged)
                color = Color.green;
            else
                color.a = 0.5f + 0.5f * progress;

            _indicatorSprite.color = color;
        }

        void FireChargedShot()
        {
            var player = GameManager.Instance?.Player;
            if (player == null) return;

            var stats = PlayerStats.Instance;
            Vector2 aimDir = Vector2.right;

            if (stats != null && stats.DashAbility is AbilityDash dash)
                aimDir = dash.LastMoveDir;

            float mult = IsFullyCharged ? CurrentDamageMultiplier : 1f;
            var proj = Projectile.Spawn(player.position, aimDir);
            proj.SetDamageMultiplier(mult);
        }

        protected override void OnLevelUp(int newLevel)
        {
        }

        void OnDestroy()
        {
            if (_chargeIndicatorGO != null)
                Destroy(_chargeIndicatorGO);
        }
    }
}
