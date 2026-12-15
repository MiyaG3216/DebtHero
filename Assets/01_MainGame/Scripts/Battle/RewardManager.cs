using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class RewardManager : MonoBehaviour
{
    // ===== フィールド =====
    [Header("参照")]
    [SerializeField] private RewardUIManager _rewardUIManager;

    // 報酬でドロップするシール(9種類)
    private readonly List<SealType> _allSealPool = new List<SealType>()
    {
        SealType.Blaze,
        SealType.Frost,
        SealType.Treasure,
        SealType.Legion,
        SealType.Maverick,
        SealType.Gamble,
        SealType.Asymmetry,
        SealType.Symmetry,
        SealType.Spark
    };

    // ===== プロパティ =====
    public List<SealType> CurrentOfferSeals { get; private set; } = new List<SealType>();
    public int RemainingPicks { get; private set; } = 0;

    // ===== Unityメッセージ =====
    private void Start()
    {
        // 初期シール未設定なら初期シール選択画面を開く
        if (GameDataManager.Instance != null && !GameDataManager.Instance.HasSetupInitialSeals)
        {
            PrepareRewardSeals();

            if (_rewardUIManager != null)
                _rewardUIManager.OpenInitialSealUI();

            return;
        }

        // 通常報酬（中ボス判定）
        int midBossTier = 0;
        if (GameDataManager.Instance != null)
        {
            int stageIndex = GameDataManager.Instance.CurrentStageIndex;
            if (stageIndex == 3) midBossTier = 1;
            else if (stageIndex == 6) midBossTier = 2;
        }
        PrepareRewardSeals();

        // 中ボス後ならパッシブ選択を先に開く
        if (midBossTier > 0 && _rewardUIManager != null)
            _rewardUIManager.OpenPassiveRewardUI(midBossTier);
        else
            OpenRewardPhaseUI();

    }

    // ===== メソッド =====
    // 報酬シールを決定する
    public void PrepareRewardSeals()
    {
        bool isTutorial = (GameDataManager.Instance != null && GameDataManager.Instance.IsTutorialEnabled);
        
        // チュートリアル処理
        if (isTutorial)
        {
            // 1枚目をブレイズに固定
            CurrentOfferSeals.Clear();
            CurrentOfferSeals.Add(SealType.Blaze);

            var remainingPool = _allSealPool.Where(x => x != SealType.Blaze).OrderBy(x => Random.value).Take(4);
            CurrentOfferSeals.AddRange(remainingPool);
        }
        else
        {
            // チュートリアル以外はランダムに5枚抽選
            CurrentOfferSeals = _allSealPool.OrderBy(x => Random.value).Take(5).ToList();
        }

        RemainingPicks = 3;
    }

    // 報酬フェーズの開始
    public void OpenRewardPhaseUI()
    {
        if (CurrentOfferSeals == null || CurrentOfferSeals.Count == 0 || RemainingPicks <= 0)
        {
            PrepareRewardSeals();
        }

        if (_rewardUIManager != null)
        {
            _rewardUIManager.OpenRewardUI();
        }
    }

    // 報酬シールをダイスに貼り付ける
    public bool ApplySealToDice(SealType seal, int diceIndex, int faceValue)
    {
        if (RemainingPicks <= 0) return false;

        var diceList = (GameDataManager.Instance != null) ? GameDataManager.Instance.PlayerDiceList : null;

        if (diceList == null || diceIndex < 0 || diceIndex >= diceList.Count) return false;
        if (faceValue < 1 || faceValue > 6) return false;

        // ダイスにシールを張り付ける
        diceList[diceIndex].AttachSeal(faceValue, seal);
        RemainingPicks--;

        CurrentOfferSeals.Remove(seal);

        return true;
    }
}
