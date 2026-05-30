using UnityEngine;

namespace AIAction
{
    public enum UpgradeCategory { Upgrade, Immediate, Ability }

    public enum UpgradeId
    {
        MoveSpeed, AttackSpeed, Damage, MaxHealth, Multishot, Pierce,
        ImmFullHeal, ImmHalfHeal, ImmTempSpeed, ImmInvincibility, ImmEnemyBurst,
        AbilityDash, AbilityExplosion, AbilityOrbital, AbilityBeam,
        SlowerEnemies, HarderEnemies,
        HPNaturalRecovery, Shrink, AbilityChargeShot
    }

    public class UpgradeEntry
    {
        public UpgradeId Id;
        public UpgradeCategory Category;
        public string Name;
        public int MaxLevel;
        public int CurrentLevel;
        public bool IsAvailable => CurrentLevel < MaxLevel;

        public string GetDescription(int nextLevel)
        {
            switch (Id)
            {
                case UpgradeId.MoveSpeed:      return "移動速度 +8%";
                case UpgradeId.AttackSpeed:    return "攻撃速度 +10%（クールダウン短縮）";
                case UpgradeId.Damage:         return "ダメージ +20%";
                case UpgradeId.MaxHealth:      return "最大HP +20（その場で増加）";
                case UpgradeId.Multishot:      return "弾を1発追加（拡散ショット）";
                case UpgradeId.Pierce:         return "弾が敵を1体多く貫通";
                case UpgradeId.ImmFullHeal:    return "HPを全回復";
                case UpgradeId.ImmHalfHeal:    return "最大HPの50%を回復";
                case UpgradeId.ImmTempSpeed:   return "15秒間 移動速度+80%";
                case UpgradeId.ImmInvincibility: return "8秒間 無敵";
                case UpgradeId.ImmEnemyBurst:  return "画面上の敵全員に大ダメージ";
                case UpgradeId.AbilityDash:    return DescribeDash(nextLevel);
                case UpgradeId.AbilityExplosion: return DescribeExplosion(nextLevel);
                case UpgradeId.AbilityOrbital: return DescribeOrbital(nextLevel);
                case UpgradeId.AbilityBeam: return DescribeBeam(nextLevel);
                case UpgradeId.SlowerEnemies: return "敵の登場頻度が30%低下";
                case UpgradeId.HarderEnemies: return "敵2倍出現・ダメージ+40%・攻撃速度+20%・移動速度+16%・最大HP+40";
                case UpgradeId.HPNaturalRecovery: return $"敵撃破時にHP+{nextLevel}回復（最大5）";
                case UpgradeId.Shrink: return $"自身の大きさが0.9倍に（{Mathf.RoundToInt(Mathf.Pow(0.9f, nextLevel) * 100)}%）";
                case UpgradeId.AbilityChargeShot: return DescribeChargeShot(nextLevel);
                default: return string.Empty;
            }
        }

        static string DescribeDash(int lv)
        {
            switch (lv)
            {
                case 1: return "【新規】ダッシュ習得（Space）\n3m移動・0.2秒無敵・CD4秒";
                case 2: return "ダッシュ強化\n5m移動・経路上の敵にダメージ・CD3秒";
                case 3: return "ダッシュ強化\n7m移動・通過跡に弾3発・CD2.5秒";
                default: return "ダッシュ";
            }
        }

        static string DescribeExplosion(int lv)
        {
            switch (lv)
            {
                case 1: return "【新規】爆発習得（Q/自動）\n半径2・ダメージ30・CD6秒";
                case 2: return "爆発強化\n半径3・ダメージ55・CD5秒";
                case 3: return "爆発強化\n半径4・ダメージ90・CD4秒・敵を吹き飛ばす";
                default: return "爆発";
            }
        }

        static string DescribeOrbital(int lv)
        {
            switch (lv)
            {
                case 1: return "【新規】周回弾を習得（常時発動）\n弾1個・ダメージ10";
                case 2: return "周回弾強化\n弾2個・回転速度UP・ダメージ15";
                case 3: return "周回弾強化\n弾3個・回転速度UP・ダメージ25";
                default: return "周回弾";
            }
        }

        static string DescribeBeam(int lv)
        {
            switch (lv)
            {
                case 1: return "【新規】ビーム習得（自動）\n8秒ごと・太さ0.3・ダメージ8";
                case 2: return "ビーム強化\n7秒ごと・太さ0.4・ダメージ12";
                case 3: return "ビーム強化\n6秒ごと・太さ0.5・ダメージ16";
                case 4: return "ビーム強化\n5秒ごと・太さ0.6・ダメージ20";
                case 5: return "ビーム強化\n4秒ごと・太さ0.7・ダメージ24";
                default: return "ビーム";
            }
        }

        static string DescribeChargeShot(int lv)
        {
            switch (lv)
            {
                case 1: return "【新規】チャージショット習得（左クリック長押し）\nチャージ0.5秒・火力2倍";
                case 2: return "チャージ強化\nチャージ0.4秒・火力3倍";
                case 3: return "チャージ強化\nチャージ0.3秒・火力4倍";
                case 4: return "チャージ強化\nチャージ0.2秒・火力5倍";
                case 5: return "チャージ強化\nチャージ0.1秒・火力6倍・完了時に音声表示";
                default: return "チャージショット";
            }
        }
    }
}
