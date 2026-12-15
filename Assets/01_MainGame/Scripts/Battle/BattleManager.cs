using UnityEngine;
using System.Collections.Generic;
using UnityEditor;

public class BattleManager : MonoBehaviour
{
    // ===== フィールド =====
    [Header("参照")]
    [SerializeField] private DiceManager _diceManager;
    [SerializeField] private BattleUIManager _battleUIManager;
    [SerializeField] private CheatingManager _cheatingManager;

    [Header("ステージ設定")]
    [SerializeField] private int _targetQuota = 300;    // 目標スコア
    [SerializeField] private int _maxTurn = 3;          // 制限ターン
    [SerializeField] private BossTraitType _currentBossTrait = BossTraitType.None;  // 現在の敵の特性

    [Header("モニター用")]
    public int CurrentScore = 0;        // 現在の合計スコア
    public int RemainingTurns = 0;      // 残りターン数
    public bool IsBattleActive = false; // バトル中かどうか

    private int _stageStartCoins = 0;   // ステージ開始時の状態保存用

    private ScoreBreakdown _lastBreakdown;  // 最後に提出された内訳

    // ===== プロパティ =====
    public int TargetQuota => _targetQuota;
    public int MaxTurn => _maxTurn;
    public int StageStartCoins => _stageStartCoins;

    // ===== Unityメッセージ =====
    private void Start()
    {
        // 現在のステージデータ取得しバトル開始
        if (GameDataManager.Instance != null)
        {
            StageData stage = GameDataManager.Instance.GetCurrentStageData();
            if (stage != null)
            {
                bool isFinalBoss = (GameDataManager.Instance.CurrentStageIndex == GameDataManager.Instance.StageRoute.Count - 1);
                if (!isFinalBoss)
                {
                    // ミッションの生成
                    if (MissionManager.Instance != null)
                    {
                        MissionManager.Instance.GenerateMissions(stage.MaxTurns);
                    }

                    // バトルデータのセットアップ
                    _targetQuota = stage.TargetQuota;
                    _maxTurn = stage.MaxTurns;
                    _currentBossTrait = stage.BossTrait;
                    CurrentScore = 0;
                    RemainingTurns = _maxTurn;

                    // UIの更新
                    if (_battleUIManager != null)
                    {
                        _battleUIManager.OpenMissionPanel(() => { StartBattle(stage.TargetQuota, stage.MaxTurns, stage.BossTrait, stage.StageName); });
                        return;
                    }
                }
                StartBattle(stage.TargetQuota, stage.MaxTurns, stage.BossTrait, stage.StageName);
                return;
            }
        }
        // 単体テスト用のフォールバック
        StartBattle(_targetQuota, _maxTurn, _currentBossTrait, "取り立て屋");
    }

    // ===== メソッド =====
    public void StartBattle(int quota, int turns, BossTraitType bossTrait = BossTraitType.None, string stageName = "取り立て屋")
    {
        _targetQuota = quota;
        _maxTurn = turns;
        _currentBossTrait = bossTrait;
        CurrentScore = 0;
        RemainingTurns = _maxTurn;
        IsBattleActive = true;

        // ステージ開始時の所持コインを記録
        if (GameDataManager.Instance != null) _stageStartCoins = GameDataManager.Instance.Coins;

        if (_cheatingManager != null) _cheatingManager.ResetCheating();

        PlayStageBattleBGM();

        // UIに適名と特性を反映
        if (_battleUIManager != null)
        {
            _battleUIManager.SetupStageInfo(stageName, _currentBossTrait);
        }

        _diceManager.StartNewTurn();
    }

    // 役確定ボタンが押されたとき：詳細内訳を計算してパネルを開く
    public void OnHandSubmitted(HandEvaluationResult handResult)
    {
        if (!IsBattleActive || handResult == null) return;

        // 役に応じてSEを再生
        PlayHandSE(handResult.HandType);

        // ミッションの進捗チェック
        if (MissionManager.Instance != null) MissionManager.Instance.OnHandSubmitted(handResult, _diceManager.DiceList);

        // 1. スコアの計算
        var calc = SealCalculator.Calculate(handResult, _diceManager.DiceList, RemainingTurns);

        // 2. ボスの倍率取得
        bool willApplyBossTrait = BossManager.Instance.WillBossTraitApply(_currentBossTrait, handResult);
        bool isTraitBlocked = willApplyBossTrait && calc.DisableBossPassive;

        float bossMultiplier = BossManager.Instance.GetBossTraitMultplier(
            _currentBossTrait,
            handResult,
            calc.DisableBossPassive);

        // 3. ボス倍率を乗算して最終スコアを確定
        int bossScorePenalty = BossManager.Instance.GetBossScorePenalty(_currentBossTrait, calc.DisableBossPassive);
        int totalBaseScore = Mathf.Max(0,calc.TotalBaseScore - bossScorePenalty);

        float totalMultiplier = calc.TotalMultiplier * bossMultiplier;
        int finalScore = Mathf.RoundToInt(totalBaseScore * totalMultiplier);

        _lastBreakdown = new ScoreBreakdown
        {
            HandName = handResult.HandName,
            HandType = handResult.HandType,
            HandBaseScore = calc.HandBaseScore,
            UnusedDiceScore = calc.UnusedDiceScore,
            SealAddScore = calc.SealAddScore - bossScorePenalty,
            Multiplier = totalMultiplier,
            BossMultiplier = bossMultiplier,
            PassiveMultiplier = calc.PassiveMultiplier,
            TriggeredPassives = calc.TriggeredPassives,
            BossTraitText = GetBossModifierText(_currentBossTrait, handResult, calc.DisableBossPassive),
            FinalScore = finalScore,
            EarnedCoins = calc.EarnedCoins,
            IsBossTraitBlocked = isTraitBlocked,
            SortedDiceSteps = calc.SortedSteps
        };

        if (_battleUIManager != null)
        {
            _battleUIManager.ShowScoreDetailPanel(_lastBreakdown);
            if (_lastBreakdown.EarnedCoins > 0 && SoundManager.Instance != null)
                SoundManager.Instance.PlaySE(SeType.CoinGet);
        }
    }

    // プレイヤーがリザルトパネルの「次へ進む」ボタンを押したときに呼ばれる
    public void ConfirmScoreAndAdvanceTurn()
    {
        if (_lastBreakdown == null) return;

        // コイン付与
        if (_lastBreakdown.EarnedCoins > 0)
        {
            if (GameDataManager.Instance != null) GameDataManager.Instance.Coins += _lastBreakdown.EarnedCoins;
        }

        // スコア加算とターン消費
        CurrentScore += _lastBreakdown.FinalScore;
        RemainingTurns--;

        // 勝敗判定
        if (CurrentScore >= _targetQuota)
        {
            // ノルマ達成
            IsBattleActive = false;

            // ステージクリア音
            if (SoundManager.Instance != null) SoundManager.Instance.PlaySE(SeType.StageClear);

            bool isFinalBoss = GameDataManager.Instance != null &&
                               GameDataManager.Instance.CurrentStageIndex == GameDataManager.Instance.StageRoute.Count - 1;

            int baseCoins = 0;
            int missionBobus = 0;
            int passiveCoins = 0;

            // ラスボス戦以外でコイン獲得
            if (!isFinalBoss)
            {
                baseCoins = 5;

                // ミッションボーナス判定
                if (MissionManager.Instance != null)
                {
                    MissionManager.Instance.CheckTrunMission(RemainingTurns);
                    missionBobus = MissionManager.Instance.GetTotalBonusCoins();
                }

                // パッシブ【金属探知機】
                if (GameDataManager.Instance != null &&
                    GameDataManager.Instance.HasPassive(PassiveType.MetalDerector))
                {
                    passiveCoins = 3;
                }

                // コイン付与
                if (GameDataManager.Instance != null) GameDataManager.Instance.Coins += (baseCoins + missionBobus + passiveCoins);

                // コイン獲得音
                if (SoundManager.Instance != null) SoundManager.Instance.PlaySE(SeType.CoinGet);
            }

            // リザルトパネルを表示
            if (_battleUIManager != null) _battleUIManager.ShowBattleResultPanel(true, baseCoins, missionBobus, passiveCoins, isFinalBoss);
        }
        else if (RemainingTurns <= 0)
        {
            // 残りターン無し
            IsBattleActive = false;

            // ゲームオーバー音
            if (SoundManager.Instance != null) SoundManager.Instance.PlaySE(SeType.GameOver);

            if (_battleUIManager != null) _battleUIManager.ShowBattleResultPanel(false, 0, 0, 0, false);
        }
        else
        {
            _diceManager.StartNewTurn();
        }

        _lastBreakdown = null;
    }

    // ステージ進行度に応じたBGMを再生
    private void PlayStageBattleBGM()
    {
        if (SoundManager.Instance == null || GameDataManager.Instance == null) return;

        int stageIndex = GameDataManager.Instance.CurrentStageIndex;

        BgmType type = BgmType.None;
        switch (stageIndex)
        {
            case 0:
            case 1:
                type = BgmType.Battle_Downtown_1;
                break;
            case 2:
                type = BgmType.Battle_Downtown_2;
                break;
            case 4:
            case 5:
                type = BgmType.Battle_Casino_1;
                break;
            case 6:
                type = BgmType.Battle_Casino_2;
                break;
            case 8:
                type = BgmType.Battle_FinalBoss;
                break;
        }

        SoundManager.Instance.PlayBGM(type);
    }

    // 役に応じたSEを再生
    private void PlayHandSE(HandType handType)
    {
        if (SoundManager.Instance == null) return;

        SeType type = SeType.HandNone;
        switch (handType)
        {
            case HandType.NoHand:
                type = SeType.HandNone;
                break;

            case HandType.OnePair:
            case HandType.TwoPair:
            case HandType.ThreeDice:
                type = SeType.HandCommon;
                break;

            case HandType.FourDice:
            case HandType.FullHouse:
            case HandType.Straight:
                type = SeType.HandBig;
                break;

            case HandType.FiveDice:
                type = SeType.HandJackpot;
                break;
        }
        SoundManager.Instance.PlaySE(type);
    }

    private string GetBossModifierText(BossTraitType trait, HandEvaluationResult handResult, bool isIceActive)
    {
        if (_currentBossTrait == BossTraitType.None || handResult == null) return "";

        if (isIceActive) return "氷シールで特性無効化！";

        switch (trait)
        {
            case BossTraitType.ScoreMinus50:
                return "<color=red>マッスルボディ ( -50G )</color>";

            case BossTraitType.Fee75Percent:
                return "<color=red>みかじめ料 (×0.75)</color>";

            case BossTraitType.DisableEven:
                if (handResult.UsedDice.Exists(x => x % 2 == 0)) return "<color=red>昼の支配者 (×0.5)</color>";
                break;

            case BossTraitType.DisableOdd:
                if (handResult.UsedDice.Exists(x => x % 2 != 0)) return "<color=red>夜の支配者 (×0.5)</color>";
                break;

            case BossTraitType.DisableHighHand:
                if (handResult.HandType == HandType.FullHouse ||
                    handResult.HandType == HandType.Straight ||
                    handResult.HandType == HandType.FiveDice) return "<color=red>鋭い眼光 (×0.5)</color>";
                break;

            case BossTraitType.HalfPair:
                if (handResult.HandType != HandType.Straight) return "<color=red>タイマン上等 (×0.65)</color>";
                break;
        }

        return "";
    }

    // リトライ時コイン消費処理
    public bool TryConsumeRetryCoins()
    {
        // 1バトル目は消費コイン0でリトライ可能
        int stageIdx = (GameDataManager.Instance != null) ? GameDataManager.Instance.CurrentStageIndex : 0;
        if(stageIdx == 0)
        {
            if(GameDataManager.Instance != null) 
                GameDataManager.Instance.Coins = _stageStartCoins;

            return true;
        }

        // 2バトル目以降は1コイン消費
        if (_stageStartCoins < 1) return false;

        // コイン消費
        _stageStartCoins -= 1;
        if (GameDataManager.Instance != null)
            GameDataManager.Instance.Coins = _stageStartCoins;

        return true;
    }

    ////////////////////
    /// デバッグ
    ////////////////////
    public void DebugInstantWin()
    {
        if (!IsBattleActive) return;
        IsBattleActive = false;
        bool isFinalBoss = GameDataManager.Instance != null &&
                           GameDataManager.Instance.CurrentStageIndex == GameDataManager.Instance.StageRoute.Count - 1;
        int baseCoins = 0;
        int missionBonus = 0;
        int passiveCoins = 0;
        if (!isFinalBoss)
        {
            baseCoins = 5;
            if (MissionManager.Instance != null)
                missionBonus = MissionManager.Instance.GetTotalBonusCoins();
            if (GameDataManager.Instance != null && GameDataManager.Instance.HasPassive(PassiveType.MetalDerector))
                passiveCoins = 3;
            if (GameDataManager.Instance != null)
                GameDataManager.Instance.Coins += (baseCoins + missionBonus + passiveCoins);
        }
        if (_battleUIManager != null)
            _battleUIManager.ShowBattleResultPanel(true, baseCoins, missionBonus, passiveCoins, isFinalBoss);
    }
}
