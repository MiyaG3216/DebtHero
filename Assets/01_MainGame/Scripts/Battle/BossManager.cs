using UnityEngine;

public enum BossTraitType
{
    None,
    Fee75Percent,
    DisableEven,
    DisableOdd,
    DisableHighHand,
    HalfPair
}

public class BossManager : MonoBehaviour
{
    // ===== フィールド =====
    public static BossManager Instance { get; private set; }

    [Header("ラスボスの特性（ランダム決定）")]
    public BossTraitType CurrentFinalBossTrait;

    // ===== プロパティ =====

    // ===== Unityメッセージ =====
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        DecideFinalBossTrait();
    }

    // ===== メソッド =====
    public void DecideFinalBossTrait()
    {
        BossTraitType[] traits =
        {
            BossTraitType.DisableEven,
            BossTraitType.DisableOdd,
            BossTraitType.DisableHighHand,
            BossTraitType.HalfPair
        };

        CurrentFinalBossTrait = traits[Random.Range(0, traits.Length)];
    }

    public int ApplyBossTrait(BossTraitType trait,
                              HandEvaluationResult handResult,
                              int calcuratedScore,
                              bool isIceActive)
    {
        // 特性なしの場合、そのままスコアを返す
        if (trait == BossTraitType.None) return calcuratedScore;

        // 氷シールが適応されている場合は、特性を無効（スコアをそのまま返す）
        if (isIceActive)
        {
            return calcuratedScore;
        }

        int finalScore = calcuratedScore;

        switch (trait)
        {
            case BossTraitType.Fee75Percent:
                finalScore = Mathf.RoundToInt(calcuratedScore * 0.75f);
                break;

            case BossTraitType.DisableEven:     // 役に使ったダイスに偶数が含まれている場合、スコア無効
                if (handResult.UsedDice.Exists(x => x % 2 == 0))
                {
                    finalScore = Mathf.RoundToInt(calcuratedScore * 0.5f);
                }
                break;

            case BossTraitType.DisableOdd:      // 役に使ったダイスに奇数が含まれている場合、スコア無効
                if (handResult.UsedDice.Exists(x => x % 2 != 0))
                {
                    finalScore = Mathf.RoundToInt(calcuratedScore * 0.5f);
                }
                break;

            case BossTraitType.HalfPair: // ペア系の役のスコアを半減
                if (handResult.HandType == HandType.OnePair || handResult.HandType == HandType.TwoPair ||
                    handResult.HandType == HandType.ThreeDice || handResult.HandType == HandType.FourDice ||
                    handResult.HandType == HandType.FullHouse || handResult.HandType == HandType.FiveDice)
                {
                    finalScore = Mathf.RoundToInt(calcuratedScore * 0.65f);
                }
                break;

            case BossTraitType.DisableHighHand:
                if (handResult.HandType == HandType.FullHouse || handResult.HandType == HandType.Straight ||
                    handResult.HandType == HandType.FiveDice)
                {
                    finalScore = Mathf.RoundToInt(calcuratedScore * 0.5f);
                }
                break;
        }

        return finalScore;
    }

    // 現在の役がボス特性の減算対象か判定
    public bool WillBossTraitApply(BossTraitType trait, HandEvaluationResult handResult)
    {
        if (trait == BossTraitType.None || handResult == null) return false;

        switch (trait)
        {
            case BossTraitType.Fee75Percent:
                return true;

            case BossTraitType.DisableEven:
                return handResult.UsedDice.Exists(x => x % 2 == 0);

            case BossTraitType.DisableOdd:
                return handResult.UsedDice.Exists(x => x % 2 != 0);

            case BossTraitType.DisableHighHand:
                return (handResult.HandType == HandType.FullHouse ||
                        handResult.HandType == HandType.Straight ||
                        handResult.HandType == HandType.FiveDice);

            case BossTraitType.HalfPair:
                return (handResult.HandType != HandType.Straight &&
                        handResult.HandType != HandType.NoHand);

            default: return false;
        }
    }

    // ボス特性ごとの倍率を取得
    public float GetBossTraitMultplier(BossTraitType trait, HandEvaluationResult handResult, bool isFrostActive)
    {
        if (trait == BossTraitType.None || handResult == null) return 1.0f;

        // フロストで特性無効時
        if (isFrostActive) return 1.0f;

        switch (trait)
        {
            case BossTraitType.Fee75Percent:
                return 0.75f;

            case BossTraitType.DisableEven:
                return handResult.UsedDice.Exists(x => x % 2 == 0) ? 0.5f : 1.0f;

            case BossTraitType.DisableOdd:
                return handResult.UsedDice.Exists(x => x % 2 != 0) ? 0.5f : 1.0f;

            case BossTraitType.DisableHighHand:
                bool isHigh = (handResult.HandType == HandType.FullHouse ||
                               handResult.HandType == HandType.Straight ||
                               handResult.HandType == HandType.FiveDice);
                return isHigh ? 0.5f : 1.0f;
            case BossTraitType.HalfPair:
                bool isPair = (handResult.HandType != HandType.Straight &&
                               handResult.HandType != HandType.FiveDice);
                return isPair ? 0.65f : 1.0f;

            default: return 1.0f;
        }
    }
}
