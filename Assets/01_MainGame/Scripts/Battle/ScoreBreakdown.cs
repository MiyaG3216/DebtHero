using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public class ScoreBreakdown
{
    // ===== フィールド =====
    public string HandName;         // 役名
    public HandType HandType;       // 役
    public int HandBaseScore;       // 役の基礎点
    public int UnusedDiceScore;     // 不使用ダイス合計
    public int SealAddScore;        // シール加算点（鉄・雷）
    public float Multiplier;        // シールによる総合倍率
    public float BossMultiplier = 1.0f;
    public string BossTraitText;    // ボス特性による補正
    public int FinalScore;          // 最終スコア
    public int EarnedCoins;         // 獲得コイン
    public bool IsBossTraitBlocked;

    public float PassiveMultiplier = 1.0f;
    public List<PassiveType> TriggeredPassives = new List<PassiveType>();

    public List<DiceScoreStep> SortedDiceSteps = new List<DiceScoreStep>();
}

public class DiceScoreStep
{
    public int OriginalIndex;           // 元のダイス番号
    public int Value;                   // 出目
    public SealType Seal;               // シール
    public int AddScore;                // 加算
    public float MultiplierRate;        // 倍率
    public bool IsUsedInHand;           // 役に使われたか
    public bool IsTripleInFullHouse;    // フルハウスの3個側か
}
