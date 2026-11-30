using UnityEngine;
using System.Collections.Generic;
using Unity.Collections;

public static class GameMasterData
{
    // ========================
    // エンチャントデータ
    // ========================
    public static string GetSealName(SealType type)
    {
        switch (type)
        {
            case SealType.Blaze: return "ブレイズ";
            case SealType.Frost: return "フロスト";
            case SealType.Treasure: return "トレジャー";
            case SealType.Legion: return "レギオン";
            case SealType.Maverick: return "マーベリック";
            case SealType.Gamble: return "ギャンブル";
            case SealType.Spark: return "スパーク";
            case SealType.Asymmetry: return "アシンメトリー";
            case SealType.Symmetry: return "シンメトリー";
            default: return "なし";
        }
    }

    public static string GetSealDescription(SealType type)
    {
        switch (type)
        {
            case SealType.Blaze: return "返済額に倍率\n(1.2 ～ 6.0)倍";
            case SealType.Frost: return "ボスの特性を無効化\n返済額に倍率\n( 1.1 ～ 1.61 )倍";
            case SealType.Treasure: return "コインを獲得\n( 1 ～ 10 )C";
            case SealType.Legion: return "レギオンの数 × 50G 加算";
            case SealType.Maverick: return "同じダイスにマーベリックのみで返済額を2倍";
            case SealType.Gamble: return "役に使えば返済額を 2.5 倍、不使用で返済額を半減";
            case SealType.Spark: return "ゾロ目系役に使用で返済額を加算\n( 100 ～ 700 )G";
            case SealType.Symmetry: return "1,3,5に貼ると\n返済額に倍率\n( 1.3 ～ 4.1 )倍";
            case SealType.Asymmetry: return "2,4,6に貼ると\n返済額に倍率\n( 1.3 ～ 4.1 )倍";
            default: return "";
        }
    }

    // ========================
    // ダイスデータ
    // ========================
    public static string GetDiceName(DiceType type)
    {
        switch (type)
        {
            case DiceType.Odd: return "奇数ダイス";
            case DiceType.Even: return "偶数ダイス";
            case DiceType.HighRoller: return "高目ダイス";
            case DiceType.LowRoller: return "低目ダイス";
            case DiceType.Straight: return "連番ダイス";
            default: return "通常ダイス";
        }
    }

    public static string GetDiceDescription(DiceType type)
    {
        switch (type)
        {
            case DiceType.Odd: return "1,3,5 が出やすい";
            case DiceType.Even: return "2,4,6 が出やすい";
            case DiceType.Straight: return "2,3,4,5 がすこし出やすい";
            case DiceType.HighRoller: return "4,5,6 が出やすい";
            case DiceType.LowRoller: return "1,2,3 が出やすい";
            default: return "";
        }
    }

    // ========================
    // パッシブアイテムデータ
    // ========================
    public static string GetPassiveName(PassiveType type)
    {
        switch (type)
        {
            case PassiveType.GoldCard: return "ゴールドカード";
            case PassiveType.VipCard: return "VIP会員証";
            case PassiveType.MagicianSet: return "マジシャンセット";
            case PassiveType.PlatinumBank: return "プラチナ貯金箱";
            case PassiveType.ShowdownMedal: return "決戦メダル";
            case PassiveType.DiceCup: return "高級ダイスカップ";
            case PassiveType.MetalDerector: return "金属探知機";
            default: return "";
        }
    }

    public static string GetPassiveDescription(PassiveType type)
    {
        switch (type)
        {
            case PassiveType.GoldCard: return "役の金額が【2倍】になる";
            case PassiveType.VipCard: return "ショップの全商品が【半額】になる";
            case PassiveType.MagicianSet: return "イカサマが【2回】まで使用できる";
            case PassiveType.ShowdownMedal: return "残り1ターンの時、返済金額が【3倍】になる";
            case PassiveType.PlatinumBank: return "返済金額が【所持コイン × 0.05倍】増加する";
            case PassiveType.DiceCup: return "リロール回数が【4回】になる";
            case PassiveType.MetalDerector: return "勝利時の獲得コイン【+3枚】増加";
            default: return "";
        }
    }

    // ========================
    // ボス特性データ
    // ========================
    public static string GetBossTraitName(BossTraitType type)
    {
        switch (type)
        {
            case BossTraitType.Fee75Percent:
                return "みかじめ料";
            case BossTraitType.DisableEven:
                return "偶数半減";
            case BossTraitType.DisableOdd:
                return "奇数半減";
            case BossTraitType.DisableHighHand:
                return "強役半減";
            case BossTraitType.HalfPair:
                return "ペア軽減";
            default:
                return "なし";
        }

    }

    public static string GetBossTraitDescription(BossTraitType type)
    {
        switch (type)
        {
            case BossTraitType.Fee75Percent:
                return "返済額 75%";
            case BossTraitType.DisableEven:
                return "役に偶数が含まれると返済額 50%";
            case BossTraitType.DisableOdd:
                return "役に奇数が含まれると返済額 50%";
            case BossTraitType.DisableHighHand:
                return "フルハウス、ストレート、ファイブダイスでの返済額 50%";
            case BossTraitType.HalfPair:
                return "ストレート以外での返済額 65%";
            default:
                return "なし";
        }
    }

    public static string GetBossTraitRumor(BossTraitType type)
    {
        switch (type)
        {
            case BossTraitType.DisableEven:
                return "本社のボスは【偶数】が含まれる役を【半減】らしい...";

            case BossTraitType.DisableOdd:
                return "本社のボスは【奇数】が含まれる役を【半減】らしい...";

            case BossTraitType.DisableHighHand:
                return "本社のボスは【大技】を【半減】してくるらしい...";

            case BossTraitType.HalfPair:
                return "本社のボスは【ペア系】の役を【65%】に押さえこんでしまうそうだ...";

            default:
                return "ボスに関する情報はまだない...";
        }
    }
}
