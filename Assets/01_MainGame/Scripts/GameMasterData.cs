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
            case SealType.Asymmetry: return "1,3,5の面に貼ると\n倍率 1.3 倍";
            case SealType.Blaze: return "倍率 1.2 倍";
            case SealType.Frost: return "ボスの特性を無効\n倍率 1.1 倍";
            case SealType.Gamble: return "役完成で倍率 1.4 倍\nブタで倍率 0.5 倍";
            case SealType.Legion: return "レギオンの数 × 50 スコアアップ";
            case SealType.Maverick: return "同じダイスに他にシールがなければ\n倍率 5.0 倍";
            case SealType.Spark: return "100 スコアアップ\n倍率 1.1 倍";
            case SealType.Symmetry: return "2,4,6の面に貼ると\n倍率 1.3 倍";
            case SealType.Treasure: return "2 コイン獲得\n倍率 1.1 倍";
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
            case BossTraitType.ScoreMinus50:
                return "マッスルボディ";
            case BossTraitType.Fee75Percent:
                return "巧みな話術";
            case BossTraitType.DisableEven:
                return "昼の支配者";
            case BossTraitType.DisableOdd:
                return "夜の支配者";
            case BossTraitType.DisableHighHand:
                return "鋭い眼光";
            case BossTraitType.HalfPair:
                return "タイマン上等";
            default:
                return "なし";
        }

    }

    public static string GetBossTraitDescription(BossTraitType type)
    {
        switch (type)
        {
            case BossTraitType.ScoreMinus50:
                return "スコア -50 G";
            case BossTraitType.Fee75Percent:
                return "倍率 × 0.75 倍";
            case BossTraitType.DisableEven:
                return "役に偶数を含むと倍率 × 0.5 倍";
            case BossTraitType.DisableOdd:
                return "役に奇数を含むと倍率 × 0.5 倍";
            case BossTraitType.DisableHighHand:
                return "フルハウス・ストレート・ファイブダイスで倍率 × 0.5 倍";
            case BossTraitType.HalfPair:
                return "ペア系の役で倍率 × 0.65 倍";
            default:
                return "なし";
        }
    }

    public static string GetBossTraitRumor(BossTraitType type)
    {
        switch (type)
        {
            case BossTraitType.DisableEven:
                return "本社のボスは『昼の支配者』と呼ばれていて、【偶数】が含まれる役を【半減】させるらしい...";

            case BossTraitType.DisableOdd:
                return "本社のボスは『夜の支配者』と呼ばれていて、【奇数】が含まれる役を【半減】させるらしい...";

            case BossTraitType.DisableHighHand:
                return "本社のボスはその『鋭い眼光』で大技を繰り出そうとする者の気力を【半減】してくるらしい...";

            case BossTraitType.HalfPair:
                return "本社のボスは『タイマン上等』の精神で【ペア系】の役を弱体化させるらしい...";

            default:
                return "ボスに関する情報はまだない...";
        }
    }
}
