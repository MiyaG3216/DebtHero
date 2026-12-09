using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

public enum SealType
{
    None,       // なし
    Blaze,      // ブレイズ（倍率UP）
    Frost,      // フロスト（特性無効+倍率）
    Treasure,   // トレジャー（コイン獲得）
    Legion,     // レギオン（基礎スコア加算）
    Spark,      // スパーク（3ダイス以上のゾロ目強化）
    Maverick,   // マーベリック（ダイスに孤高シールのみで2倍）
    Symmetry,   // シンメトリー（偶数のみ倍率UP）
    Asymmetry,  // アシンメトリー（奇数のみ倍率UP）
    Gamble      // ギャンブル（役アリ1.5倍/役無し0倍）
}

public static class SealCalculator
{
    // ===== フィールド =====
    // 重ね掛けボーナス定義
    private const float BlazeMultiplier = 1.2f;
    private const float FrostMultiplier = 1.1f;
    private const float MarvericMultiplier = 2.0f;
    private const float SymmetryMultipliers = 1.3f;
    private const float AsymmetryMultipliers = 1.3f;
    private const float GambleSuccessMultiplier = 2.5f;
    private const float GambleBurstMultiplier = 0.5f;
    private const int TreasureCoins = 1;
    private const int LegionAddScore = 50;
    private const int SparkAddScores = 100;


    // シール効果を反映した最終スコアと獲得コインを計算するクラス
    public class CalculationResult
    {
        public int HandBaseScore = 0;           // 役の基本スコア
        public int UnusedDiceScore = 0;         // 役に使わなかった目の合計
        public int SealAddScore = 0;            // シールによる基礎点加算
        public int TotalBaseScore = 0;          // 基礎点の小計
        public float SealMultiplier = 1.0f;
        public float HandMultiplier = 1.0f;
        public float PassiveMultiplier = 1.0f;
        public float TotalMultiplier = 1.0f;    // シール倍率総計
        public int FinalScore = 0;              // 最終スコア
        public int EarnedCoins = 0;             // 獲得コイン
        public bool DisableBossPassive = false; // フロストシール判定
        public List<PassiveType> TriggeredPassives = new List<PassiveType>();
        public List<DiceScoreStep> SortedSteps = new List<DiceScoreStep>();
    }

    // ===== メソッド =====
    public static CalculationResult Calculate(HandEvaluationResult handResult, List<Dice> diceList, int remainingTurns = 0)
    {
        var result = new CalculationResult();

        if (handResult == null || diceList == null) return result;

        // 1. ゴールドカードを持っていれば役スコア2倍
        int handScore = handResult.BaseScore;
        if (GameDataManager.Instance != null && GameDataManager.Instance.HasPassive(PassiveType.GoldCard))
        {
            handScore *= 2;
        }
        result.HandBaseScore = handScore;

        // 2. 余りダイスの計算
        result.UnusedDiceScore = (handResult.UnusedDice != null) ? handResult.UnusedDice.Sum() : 0;

        // 3. レギオンの総数を集計
        int totalLegionOnAllDice = 0;
        foreach (var d in diceList)
        {
            for (int f = 1; f < 6; f++)
            {
                if (d.GetSealOnFace(f) == SealType.Legion) totalLegionOnAllDice++;
            }
        }
        int legionAddAmount = totalLegionOnAllDice * LegionAddScore;

        // フルハウスの3ダイスを特定
        int tripleValue = -1;
        if (handResult.HandType == HandType.FullHouse)
            tripleValue = handResult.UsedDice.GroupBy(x => x).First(g => g.Count() == 3).Key;

        var usedPool = new List<int>(handResult.UsedDice);
        var rawSteps = new List<DiceScoreStep>();

        float runningSealMultiplier = 1.0f;
        int runningSealAddScore = 0;
        int runningEarnedCoins = 0;

        // 4. ダイス5個の判定
        for (int i = 0; i < diceList.Count; i++)
        {
            var d = diceList[i];
            SealType seal = d.GetSealOnFace(d.Value);

            bool isUsed = usedPool.Remove(d.Value);
            bool isTriple = (handResult.HandType == HandType.FullHouse && d.Value == tripleValue);

            int add = 0;
            float mul = 1.0f;

            switch (seal)
            {
                case SealType.Blaze:
                    mul = BlazeMultiplier;
                    break;
                case SealType.Frost:
                    mul = FrostMultiplier;
                    result.DisableBossPassive = true;
                    break;
                case SealType.Asymmetry:
                    if (d.Value % 2 != 0) mul = AsymmetryMultipliers;
                    break;
                case SealType.Symmetry:
                    if (d.Value % 2 == 0) mul = SymmetryMultipliers;
                    break;
                case SealType.Gamble:
                    mul = (isUsed && handResult.HandType != HandType.NoHand) ?
                        GambleSuccessMultiplier : GambleBurstMultiplier;
                    break;
                case SealType.Spark:
                    if (isUsed &&
                        handResult.HandType != HandType.NoHand &&
                        handResult.HandType != HandType.Straight)
                        add = SparkAddScores;
                    break;
                case SealType.Legion:
                    add = legionAddAmount;
                    break;
                case SealType.Treasure:
                    runningEarnedCoins += TreasureCoins;
                    break;
                case SealType.Maverick:
                    bool isPure = true;
                    int count = 0;
                    for (int f = 1; f <= 6; f++)
                    {
                        SealType s = d.GetSealOnFace(f);
                        if (s == SealType.Maverick) count++;
                        else if (s != SealType.None) isPure = false;
                    }
                    if (isPure && count > 0) mul = MarvericMultiplier;
                    break;
            }

            runningSealAddScore += add;
            runningSealMultiplier *= mul;

            rawSteps.Add(new DiceScoreStep
            {
                OriginalIndex = i,
                Value = d.Value,
                Seal = seal,
                AddScore = add,
                MultiplierRate = mul,
                IsUsedInHand = isUsed,
                IsTripleInFullHouse = isTriple
            });

        }

        result.SealAddScore = runningSealAddScore;
        result.SealMultiplier = runningSealMultiplier;
        result.EarnedCoins = runningEarnedCoins;

        // ストレート成立時のコイン獲得
        if (handResult.HandType == HandType.Straight) result.EarnedCoins += 3;

        // 5. 役倍率
        float handMul = 1.0f;
        if (handResult.HandType == HandType.FullHouse) handMul *= 1.5f;
        if (handResult.HandType == HandType.Straight) handMul *= 2.0f;
        result.HandMultiplier = handMul;

        // 6. パッシブ倍率
        float passiveMul = 1.0f;
        if (GameDataManager.Instance != null && GameDataManager.Instance.HasPassive(PassiveType.PlatinumBank))
        {
            float bonus = 1.0f + (GameDataManager.Instance.Coins / 2) * 0.1f;
            if (bonus > 1.01f)
            {
                passiveMul *= bonus;
                result.TriggeredPassives.Add(PassiveType.PlatinumBank);
            }
        }

        if (GameDataManager.Instance != null && GameDataManager.Instance.HasPassive(PassiveType.ShowdownMedal))
        {
            if (remainingTurns == 1)
            {
                passiveMul *= 3.0f;
                result.TriggeredPassives.Add(PassiveType.ShowdownMedal);
            }
        }
        result.PassiveMultiplier = passiveMul;

        // 7. 小計と総合倍率
        result.TotalBaseScore = result.HandBaseScore + result.UnusedDiceScore + result.SealAddScore;
        result.TotalMultiplier = result.SealMultiplier * result.HandMultiplier * result.PassiveMultiplier;
        result.FinalScore = Mathf.RoundToInt(result.TotalBaseScore * result.TotalMultiplier);

        // 8. ソート
        result.SortedSteps = rawSteps
            .OrderByDescending(x => x.IsUsedInHand)
            .ThenByDescending(x => x.IsTripleInFullHouse)
            .ThenBy(x => x.Value)
            .ThenBy(x => x.OriginalIndex)
            .ToList();

        return result;
    }

    // 各ダイスの内訳を計算
    public static List<DiceScoreStep> BuildDiceSteps(HandEvaluationResult handResult, List<Dice> diceList)
    {
        var steps = new List<DiceScoreStep>();
        if (diceList == null || handResult == null) return steps;

        // フルハウスで3個ある出目を検出
        int tripleValue = -1;
        if (handResult.HandType == HandType.FullHouse)
            tripleValue = handResult.UsedDice.GroupBy(x => x).First(g => g.Count() == 3).Key;

        // レギオンの枚数をカウント
        int totalLegionCount = 0;
        foreach (var d in diceList)
        {
            for (int f = 1; f <= 6; f++)
            {
                if (d.GetSealOnFace(f) == SealType.Legion) totalLegionCount++;
            }
        }
        int legionAddperDice = totalLegionCount * 50;

        var usedPool = new List<int>(handResult.UsedDice);

        for (int i = 0; i < diceList.Count; i++)
        {
            var d = diceList[i];
            SealType seal = d.GetSealOnFace(d.Value);

            int add = 0;
            float mul = 1.0f;
            bool isUsed = usedPool.Remove(d.Value);
            bool isTriple = (handResult.HandType == HandType.FullHouse && d.Value == tripleValue);

            switch (seal)
            {
                case SealType.Blaze:
                    mul = 1.2f;
                    break;
                case SealType.Frost:
                    mul = 1.1f;
                    break;
                case SealType.Asymmetry:
                    if (d.Value % 2 != 0) mul = 1.3f;
                    break;
                case SealType.Symmetry:
                    if (d.Value % 2 == 0) mul = 1.3f;
                    break;
                case SealType.Gamble:
                    mul = (handResult.UsedDice.Contains(d.Value)) ? 2.5f : 0.5f;
                    break;
                case SealType.Spark:
                    if (handResult.HandType != HandType.NoHand &&
                        handResult.HandType != HandType.Straight &&
                        handResult.UsedDice.Contains(d.Value)) add = 100;
                    break;
                case SealType.Legion:
                    add = legionAddperDice;
                    break;
                case SealType.Maverick:
                    bool isPureMarveric = true;
                    int marvericCount = 0;
                    for (int f = 1; f <= 6; f++)
                    {
                        SealType s = d.GetSealOnFace(f);
                        if (s == SealType.Maverick) marvericCount++;
                        else if (s != SealType.None) isPureMarveric = false;
                    }

                    if (isPureMarveric && marvericCount > 0) mul = 2.0f;
                    break;
            }

            steps.Add(new DiceScoreStep
            {
                OriginalIndex = i,
                Value = d.Value,
                Seal = seal,
                AddScore = add,
                MultiplierRate = mul,
                IsUsedInHand = isUsed,
                IsTripleInFullHouse = isTriple
            });
        }

        /// <summry>
        /// 表示順をソート
        /// 優先度
        /// 1. 役に使われたダイス
        /// 2. フルハウスの3個ダイス
        /// 3. 出目昇順
        /// 4. 元のインデックス順
        /// </summry>
        return steps
            .OrderByDescending(x => x.IsUsedInHand)
            .ThenByDescending(x => x.IsTripleInFullHouse)
            .ThenBy(x => x.Value)
            .ThenBy(x => x.OriginalIndex)
            .ToList();
    }
}
