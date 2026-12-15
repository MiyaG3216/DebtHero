using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using System.Linq;

[System.Serializable]
public class PassiveSlotUI
{
    public GameObject RootObject;   // 親オブジェクト
    public Image ItemImage;         // アイテム画像
    public Image FrameImage;        // フレーム画像
}

[System.Serializable]
public class ResultDiceSlotUI
{
    public GameObject Root;
    public TextMeshProUGUI ValueText;
    public Image DiceIcon;
    public Image SealIcon;
    public GameObject EffectAcchor;
}

[System.Serializable]
public class ScoreColorTier
{
    public float Threshold;       // この数値以上で適応
    public Color SingleColor = Color.white;
    public bool UseGradient = false;    // グラデーションするかどうか
    public VertexGradient Gradient;     // グラデーション
}

public class BattleUIManager : MonoBehaviour
{
    public static BattleUIManager Instance { get; private set; }

    private enum CheatMode
    {
        None,
        Flip,
        DirectSet
    }

    public enum ResultAnimType
    {
        Score,
        Coin,
        Multiplier
    }

    // ===== フィールド =====
    [Header("参照")]
    [SerializeField] private DiceManager _diceManager;
    [SerializeField] private BattleManager _battleManager;
    [SerializeField] private CheatingManager _cheatingManager;

    [Header("画面上部")]
    [SerializeField] private TextMeshProUGUI _stageNameText;    // ステージ名
    [SerializeField] private TextMeshProUGUI _bossTraitText;    // ボス特性
    [SerializeField] private Slider _quotaSlider;               // 返済メーター(スライダー)
    [SerializeField] private TextMeshProUGUI _quotaText;        // 目標スコア
    [SerializeField] private TextMeshProUGUI _turnsText;        // 残りターン
    [SerializeField] private List<PassiveSlotUI> _passiveSlots = new List<PassiveSlotUI>();  // 所持パッシブ表示アイコン

    [Header("画面下部")]
    [SerializeField] private Button _rerollButton;              // リロールボタン
    [SerializeField] private TextMeshProUGUI _rerollButtonText; // リロールボタン文字
    [SerializeField] private Button _submitButton;              // 役確定ボタン
    [SerializeField] private Button _throwButton;               // 投げるボタン

    [Header("画面中央")]
    [SerializeField] private TextMeshProUGUI _coinsText;        // 所持コイン
    [SerializeField] private Button _cheatRerollButton;         // 追加リロールボタン
    [SerializeField] private Button _cheatFlipButton;           // フリップボタン
    [SerializeField] private Button _cheatSetButton;            // 目押しボタン

    [Header("スコア詳細パネル")]
    [SerializeField] private GameObject _scoreDetailPanel;
    // 【ダイスピックアップ＆役名】
    [SerializeField] private ResultDiceSlotUI[] _diceSlots = new ResultDiceSlotUI[5];   // ダイスピックアップ表示枠
    [SerializeField] private TextMeshProUGUI _detailHandNameText;   // 役名
    // 【スコア＆コイン】
    [SerializeField] private TextMeshProUGUI _resultScoreText;      // 役の基礎点
    [SerializeField] private TextMeshProUGUI _resultCoinsText;      // 獲得コイン
    // 【倍率＆ボス補正】
    [SerializeField] private TextMeshProUGUI _resultMultiplierText; // シール倍率
    [SerializeField] private TextMeshProUGUI _bossBlockNoticeText;  // ボス特性補正
    [SerializeField] private Image[] _passiveItemSlots = new Image[2];
    // 【最終金額＆決定ボタン】
    [SerializeField] private TextMeshProUGUI _detailFinalScoreText; // 最終スコア
    [SerializeField] private Button _detailConfirmButton;           // 次へボタン
    [SerializeField] private Button _screenSkipButton;              // 演出スキップ用ボタン（画面全体）
    private bool _requestSkipPhase = false;

    [Header("文字色設定")]
    [SerializeField] private List<ScoreColorTier> _scoreValueTiers = new List<ScoreColorTier>();
    [SerializeField] private List<ScoreColorTier> _multiplierValueTiers = new List<ScoreColorTier>();
    [Header("拍動中文字色設定")]
    [SerializeField] private List<ScoreColorTier> _scoreDeltaTiers = new List<ScoreColorTier>();
    [SerializeField] private List<ScoreColorTier> _multiplierDeltaTiers = new List<ScoreColorTier>();

    [Header("イカサマ操作UI")]
    [SerializeField] private TextMeshProUGUI _cheatRemainingText;
    [SerializeField] private GameObject _cheatBunnerPanel;
    [SerializeField] private TextMeshProUGUI _cheatGuideText;
    [SerializeField] private Button _cancelCheatButton;
    [SerializeField] private GameObject _cheatFaceSelectGroup;
    [SerializeField] private List<Button> _cheatFaceButtons;

    [Header("クリア画面")]
    [SerializeField] private GameObject _battleResultPanel;                 // リザルトパネル
    [SerializeField] private TextMeshProUGUI _resultBaseCoinText;           // クリア報酬コイン
    [SerializeField] private TextMeshProUGUI _resultBonusCoinText;          // ミッション獲得コイン
    [SerializeField] private TextMeshProUGUI _resultPassiveCoinText;        // パッシブアイテム獲得コイン
    [SerializeField] private TextMeshProUGUI _resultTotalCoinText;          // 合計獲得コイン
    [SerializeField] private Button _resultNextButton;      // 次へボタン
    [SerializeField] private Button _resultScreenSkipButton;
    [SerializeField] private Image[] _missionStarImages = new Image[3];
    [SerializeField] private Sprite _starClearedSprite;
    [SerializeField] private Sprite _starEmptySprite;
    private bool _requestResultSkip = false;

    [Header("ゲームオーバー")]
    [SerializeField] private GameObject _gameOverPanel;
    [SerializeField] private Button _gameOverRetryButton;   // リスタートボタン
    [SerializeField] private Button _gameOverTitleButton;   // タイトルへ戻るボタン

    [Header("ミッションパネル")]
    [SerializeField] private GameObject _missionPanel;          // ミッションパネル
    [SerializeField] private TextMeshProUGUI _turnMissionText;  // ターン数ミッション
    [SerializeField] private TextMeshProUGUI _handMissionText;  // 役ミッション
    [SerializeField] private TextMeshProUGUI _numberMissionText;// 数字ミッション
    [SerializeField] private Button _closeMissionPanelButton;   // 閉じるボタン
    [SerializeField] private Button _openMissionPanelButton;    // 表示ボタン

    [Header("敵キャラ画像")]
    [SerializeField] private Image _enemyPortraitImage;
    [SerializeField] private List<Sprite> _enemySpriteList;

    [Header("パネル振動")]
    [SerializeField] private RectTransform _panelShakeTarget;
    private Vector3 _originalPanelPos;

    private CheatMode _currentCheatMode = CheatMode.None;
    private int _targetDiceIndex = -1;

    private Action _onMissionPanelClosedCallback;   // 閉じた後のコールバック

    private Coroutine _countUpCoroutine;    // スコアカウントアップ用
    private Coroutine _sliderAnimeCroutine; // スライダーモーション用

    private ScoreBreakdown _currentBreakDown;

    // ===== プロパティ =====
    public bool IsTutorialButtonOverride = false;

    // 何らかのポップアップパネルが開いているかを取得
    public bool IsAnyPanelOpen
    {
        get
        {
            if (_missionPanel != null && _missionPanel.activeSelf) return true;
            if (_scoreDetailPanel != null && _scoreDetailPanel.activeSelf) return true;
            if (_battleResultPanel != null && _battleResultPanel.activeSelf) return true;
            if (_gameOverPanel != null && _gameOverPanel.activeSelf) return true;

            var rewardUI = FindAnyObjectByType<RewardUIManager>();
            if (rewardUI != null && rewardUI.IsAnyPanelOpen) return true;

            return false;
        }
    }

    // ===== Unityメッセージ =====
    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (_throwButton != null) _throwButton.onClick.AddListener(OnThrowClicked);

        // 各ボタンにクリックイベントを登録
        _rerollButton.onClick.AddListener(OnRerollClicked);
        _submitButton.onClick.AddListener(OnSubmitClicked);

        // 詳細パネルの次へボタン
        if (_detailConfirmButton != null) _detailConfirmButton.onClick.AddListener(OnDetailConfirmClicked);

        // スコア演出スキップボタン
        if (_screenSkipButton != null) _screenSkipButton.onClick.AddListener(OnScreenSkipClicked);

        // イカサマボタンのイベント登録（フリップと目押しはとりあえず1番ダイスを対象に発動）
        if (_cheatingManager != null)
        {
            _cheatRerollButton.onClick.AddListener(OnCheatRerollClicked);
            _cheatFlipButton.onClick.AddListener(OnStartFlipCheat);
            _cheatSetButton.onClick.AddListener(OnStartDirectSetCheat);
        }

        // 目押しの出目選択ボタン
        for (int i = 0; i < _cheatFaceButtons.Count; i++)
        {
            int faceVal = i + 1;
            _cheatFaceButtons[i].onClick.AddListener(() => OnCheatFaceSelected(faceVal));
        }

        if (_cancelCheatButton != null)
        {
            _cancelCheatButton.onClick.AddListener(CancelCheat);
        }

        // リザルトパネルのボタン登録
        if (_resultNextButton != null) _resultNextButton.onClick.AddListener(OnResultNextClicked);
        if (_resultScreenSkipButton != null) _resultScreenSkipButton.onClick.AddListener(() => _requestResultSkip = true);
        if (_gameOverRetryButton != null) _gameOverRetryButton.onClick.AddListener(OnResultRetryClicked);
        if (_gameOverTitleButton != null) _gameOverTitleButton.onClick.AddListener(OnGameOverTitleClicked);

        // ミッションパネル用ボタン
        if (_openMissionPanelButton != null) _openMissionPanelButton.onClick.AddListener(() => OpenMissionPanel());
        if (_closeMissionPanelButton != null) _closeMissionPanelButton.onClick.AddListener(OnCloseMissionPanel);

        // 初期UIの更新
        if (_scoreDetailPanel != null) _scoreDetailPanel.SetActive(false);
        if (_cheatBunnerPanel != null) _cheatBunnerPanel.SetActive(false);
        if (_cheatFaceSelectGroup != null) _cheatFaceSelectGroup.SetActive(false);
        if (_battleResultPanel != null) _battleResultPanel.SetActive(false);
        if (_gameOverPanel != null) _gameOverPanel.SetActive(false);

        // パネルの初期位置
        if (_panelShakeTarget == null && _scoreDetailPanel != null)
            _panelShakeTarget = _scoreDetailPanel.GetComponent<RectTransform>();
        if (_panelShakeTarget != null)
            _originalPanelPos = _panelShakeTarget.localPosition;

        UpdateUI();


        ////////////////////
        /// デバッグ
        ////////////////////
        if (_battleSkipButton != null) _battleSkipButton.onClick.AddListener(
            () => { if (_battleManager != null) _battleManager.DebugInstantWin(); });
    }

    private void Update()
    {
        UpdateUI();
    }

    // ===== メソッド =====
    /// <summary>
    /// ボタンクリック時処理
    /// </summary>

    // リロールボタン
    private void OnRerollClicked()
    {
        _diceManager.PrepareReroll();

        UpdateUI();
    }

    // 役確定ボタン
    private void OnSubmitClicked()
    {
        _diceManager.SubmitHand();
    }

    // 投げるボタン
    private void OnThrowClicked()
    {
        _diceManager.ThrowDice();

        UpdateUI();
    }

    // リトライボタン
    private void OnResultRetryClicked()
    {
        if (_battleManager == null || !_battleManager.TryConsumeRetryCoins()) return;

        if (_gameOverPanel != null) _gameOverPanel.gameObject.SetActive(false);

        // ミッションの進捗状況をリセット
        if (MissionManager.Instance != null) MissionManager.Instance.ResetMissionProgress();

        // リトライ時効果音
        //if (SoundManager.Instance != null) SoundManager.InstancePlaySE();

        // 現在のステージをリトライする
        if (GameDataManager.Instance != null)
        {
            StageData stage = GameDataManager.Instance.GetCurrentStageData();

            if (stage != null)
            {
                BossTraitType trait = stage.BossTrait;

                if (GameDataManager.Instance.CurrentStageIndex == GameDataManager.Instance.StageRoute.Count - 1)
                {
                    trait = GameDataManager.Instance.CurrentFinalBossTrait;
                }

                _battleManager.StartBattle(stage.TargetQuota, stage.MaxTurns, trait, stage.StageName);
                UpdateUI();
                return;
            }
        }

        UpdateUI();
    }

    // タイトルへ戻るボタン
    private void OnGameOverTitleClicked()
    {
        if (_gameOverPanel != null) _gameOverPanel.gameObject.SetActive(false);
        SceneManager.LoadScene("Scene_Title");
    }

    // リザルトパネルで「次へ」
    private void OnResultNextClicked()
    {
        if (_battleResultPanel != null) _battleResultPanel.SetActive(false);

        DialogController.CurrentTiming = DialogTiming.AfterBattle;
        SceneManager.LoadScene("Scene_Dialog");
    }

    // スコア詳細の「次へ」ボタン
    private void OnDetailConfirmClicked()
    {
        _scoreDetailPanel.SetActive(false);

        // スライダーを徐々に増加させる演出
        int startVal = _battleManager.CurrentScore;
        _battleManager.ConfirmScoreAndAdvanceTurn();
        int targetVal = _battleManager.CurrentScore;

        if (_sliderAnimeCroutine != null) StopCoroutine(_sliderAnimeCroutine);
        _sliderAnimeCroutine = StartCoroutine(AnimateQuotaSliderRoutine(startVal, targetVal));

        UpdateUI();
    }

    // 追加リロールボタン
    private void OnCheatRerollClicked()
    {
        if (_cheatingManager.TryUseExtraReroll()) UpdateUI();
    }

    // フリップボタン
    private void OnStartFlipCheat()
    {
        _currentCheatMode = CheatMode.Flip;
        _targetDiceIndex = -1;

        _cheatGuideText.text = "裏返したいダイスを選んでください。";

        _cheatBunnerPanel.SetActive(true);

        if (_cheatFaceSelectGroup != null) _cheatFaceSelectGroup.SetActive(false);

        UpdateUI();
    }

    // 目押しボタン
    private void OnStartDirectSetCheat()
    {
        _currentCheatMode = CheatMode.DirectSet;
        _targetDiceIndex = -1;

        _cheatGuideText.text = "目を変更したいダイスを選んでください。";

        _cheatBunnerPanel.SetActive(true);

        if (_cheatFaceSelectGroup != null) _cheatFaceSelectGroup.SetActive(false);

        UpdateUI();
    }

    // 3Dダイス
    public void Handle3DDiceClicked(int diceIndex)
    {
        // イカサマ中でなければキープの切り替え
        if (_currentCheatMode == CheatMode.None)
        {
            _diceManager.ToggleKeepDice(diceIndex);
            return;
        }

        // フリップ中
        if (_currentCheatMode == CheatMode.Flip)
        {
            _cheatingManager.TryUseDiceFlip(diceIndex);
            EndCheat();
        }

        if (_currentCheatMode == CheatMode.DirectSet)
        {
            _targetDiceIndex = diceIndex;

            _cheatGuideText.text = $"ダイス {diceIndex + 1} をどの目に変更しますか？";

            if (_cheatFaceSelectGroup != null) _cheatFaceSelectGroup.SetActive(true);
        }
    }

    // スコア詳細スキップボタン
    private void OnScreenSkipClicked()
    {
        _requestSkipPhase = true;
    }


    /// <summary>
    /// UI表示更新
    /// </summary>

    public void UpdateUI()
    {
        if (_battleManager == null || _diceManager == null) return;

        // 所持パッシブの表示
        UpdatePassiveDisplay();

        // 返済メーターの更新
        if (_quotaSlider != null)
        {
            _quotaSlider.maxValue = _battleManager.TargetQuota;
            _quotaSlider.value = _battleManager.CurrentScore;
        }

        if (_quotaText != null)
        {
            _quotaText.text = $"返済額：{_battleManager.CurrentScore} / {_battleManager.TargetQuota} G";
        }

        // 残りターン数
        if (_turnsText != null)
        {
            _turnsText.text = $"残りターン：{_battleManager.RemainingTurns}";
        }

        // 所持コイン
        if (_coinsText != null && PlayerManager.Instance != null)
        {
            _coinsText.text = $"所持コイン：{PlayerManager.Instance.Coins} C";
        }

        // チュートリアル１ターン目はボタン表示をスキップ
        if (IsTutorialButtonOverride) return;

        // リロール・役確定ボタン(ダイスロール中、詳細パネルOP中、イカサマ中は非表示にする)
        bool isRolling = _diceManager.IsAnyDiceRolling;
        bool isWaitingThrow = _diceManager.IsWaitingForThrow;
        bool isDetailOpen = _scoreDetailPanel != null && _scoreDetailPanel.activeSelf;
        bool isCheating = _currentCheatMode != CheatMode.None;
        bool isMissionOpen = _missionPanel != null && _missionPanel.activeSelf;

        if (_throwButton != null)
        {
            _throwButton.gameObject.SetActive(_battleManager.IsBattleActive && isWaitingThrow && !isDetailOpen && !isCheating && !isMissionOpen);
        }

        bool showControls = _battleManager.IsBattleActive && !isRolling && !isWaitingThrow && !isDetailOpen && !isCheating && !isMissionOpen;

        if (_rerollButton != null) _rerollButton.gameObject.SetActive(showControls);
        if (_submitButton != null) _submitButton.gameObject.SetActive(showControls);
        if (_openMissionPanelButton)
        {
            bool isFinalBoss = false;
            if (GameDataManager.Instance != null)
            {
                isFinalBoss = (GameDataManager.Instance.CurrentStageIndex == GameDataManager.Instance.StageRoute.Count - 1);
            }
            _openMissionPanelButton.gameObject.SetActive(showControls && !isFinalBoss);
        }

        if (showControls)
        {
            _rerollButtonText.text = $"リロール\n(あと{_diceManager.RemainingRerolls}回)";
            _rerollButton.interactable = _diceManager.RemainingRerolls > 0;
            _submitButton.interactable = true;
        }

        // イカサマボタンの活性・非活性
        UpdateCheatButtons(showControls);
    }

    // ステージリザルト
    public void ShowBattleResultPanel(bool isWin, int baseCoins, int missionBonus, int passiveCoins, bool isFinalBoss = false)
    {
        // ラスボス撃破時
        if (isWin && isFinalBoss)
        {
            DialogController.CurrentTiming = DialogTiming.Ending;
            SceneManager.LoadScene("Scene_Dialog");
            return;
        }

        // ゲームオーバー時
        if (!isWin)
        {
            if (_battleResultPanel != null) _battleResultPanel.SetActive(false);
            if (_gameOverPanel != null) _gameOverPanel.SetActive(true);

            // １コイン以上所持でリトライ可
            int startCoins = (_battleManager != null) ? _battleManager.StageStartCoins : 0;
            bool canRetry = startCoins >= 1;

            if (_gameOverRetryButton != null)
                _gameOverRetryButton.interactable = canRetry;

            UpdateUI();
            return;
        }

        // ステージクリア時
        if (_battleResultPanel != null) _battleResultPanel.SetActive(true);
        if (_gameOverPanel != null) _gameOverPanel.SetActive(false);

        //_resultTitleText.text = "返済完了！";
        _resultNextButton.GetComponentInChildren<TextMeshProUGUI>().text = "次へ";

        StartCoroutine(PlayBattleResultSequenceRoutine(baseCoins, missionBonus, passiveCoins));
        UpdateUI();
    }

    // スコア詳細パネル
    public void ShowScoreDetailPanel(ScoreBreakdown breakdown)
    {
        if (_scoreDetailPanel == null) return;
        _currentBreakDown = breakdown;
        _requestSkipPhase = false;

        if (_countUpCoroutine != null) StopCoroutine(_countUpCoroutine);
        _countUpCoroutine = StartCoroutine(PlayScoreSequenceRoutine(breakdown));

        _scoreDetailPanel.SetActive(true);
        UpdateUI();
    }

    // ミッションパネルを開く
    public void OpenMissionPanel(Action onCloseCallback = null)
    {
        _onMissionPanelClosedCallback = onCloseCallback;
        UpdateMissionPanelTexts();
        _missionPanel.SetActive(true);
    }

    // ミッションパネルの閉じるボタン
    private void OnCloseMissionPanel()
    {
        _missionPanel.SetActive(false);

        // コールバックがあれば実行(初期シール画面やバトル開始へつなぐ)
        _onMissionPanelClosedCallback?.Invoke();
        _onMissionPanelClosedCallback = null;
    }

    // ミッション進捗を反映
    public void UpdateMissionPanelTexts()
    {
        var mm = MissionManager.Instance;
        if (mm == null) return;

        // ターンミッション
        int turnsLeftForBonus = (_battleManager.IsBattleActive) ? (_battleManager.RemainingTurns - 1) : (mm.StageMaxTurns - 1);
        string color = (turnsLeftForBonus > 0) ? "white" : "#555555";
        string numColor = (turnsLeftForBonus > 0) ? "red" : "#555555";
        string turnStatus = mm.IsTurnMissionCleared ? "<color=yellow>★</color>" : "☆";
        _turnMissionText.text = $"<color={color}>{turnStatus} : 残り <color={numColor}>{turnsLeftForBonus}</color> ターン以内に返済 ( + {mm.TurnMissionReward} C )</color>";

        // 役ミッション
        string handStatus = mm.IsHandMissionCleared ? "<color=yellow>★</color>" : "☆";
        _handMissionText.text = $"{handStatus} :【{mm.TargetHandName}】を成立 ( + {mm.HandMissionReward} C )";

        // 数字ミッション
        string numberStatus = mm.IsNumberMissionCleared ? "<color=yellow>★</color>" : "☆";
        _numberMissionText.text = $"{numberStatus} :【{mm.TargetNumber}】を <color=red>{mm.CurrentNumberCount}</color> / {mm.RequiredNumberCount} 回出す ( + {mm.NumberMissionReward} C )";
    }

    // イカサマボタン群の制御
    private void UpdateCheatButtons(bool canInteract)
    {
        if (_cheatingManager == null || PlayerManager.Instance == null) return;

        // イカサマチュートリアル未完了の場合は非表示（解説中は表示）
        bool isUnfinished = (GameDataManager.Instance != null && !GameDataManager.Instance.HasCompletedCheatTutorial);
        if (isUnfinished && !BattleTutorialController.IsExplainingCheats)
        {
            if (_cheatRerollButton != null) _cheatRerollButton.gameObject.SetActive(false);
            if (_cheatFlipButton != null) _cheatFlipButton.gameObject.SetActive(false);
            if (_cheatSetButton != null) _cheatSetButton.gameObject.SetActive(false);
            if (_cheatRemainingText != null) _cheatRemainingText.gameObject.SetActive(false);
            return;
        }

        if (_cheatRemainingText != null) _cheatRemainingText.gameObject.SetActive(true);

        int coins = (GameDataManager.Instance != null) ? GameDataManager.Instance.Coins : 0;
        int remaining = _cheatingManager.RemainingCheats;
        bool hasRemaining = _cheatingManager.CanCheatAny;


        // 残り回数テキストの更新
        if (_cheatRemainingText != null)
        {
            string turnPrefix = _cheatingManager.IsBossBattle ? "今ターン" : "残り";
            if (hasRemaining)
            {
                _cheatRemainingText.text = $"イカサマ <color=red>({turnPrefix} {remaining} 回)</color>";
            }
            else
            {
                _cheatRemainingText.text = "イカサマ <color=blue>(使用済み)</color>";
            }
        }

        // ボタンの活性化(残り回数またはコイン不足で不活性)
        bool canCheat = canInteract && hasRemaining;
        _cheatRerollButton.interactable = canCheat && (coins >= 1);
        _cheatFlipButton.interactable = canCheat && (coins >= 2);
        _cheatSetButton.interactable = canCheat && (coins >= 4);
    }

    // ステージ開始時に適情報と特性をセットする(BattleManagerから呼ぶ用)
    public void SetupStageInfo(string stageName, BossTraitType trait)
    {
        if (_stageNameText != null) _stageNameText.text = $"【{stageName}】";

        // ボス特性表示
        if (_bossTraitText != null)
        {
            bool hasTrait = trait != BossTraitType.None;
            _bossTraitText.gameObject.SetActive(hasTrait);
            _bossTraitText.text = $"<color=red>【特性】\n{GameMasterData.GetBossTraitName(trait)}</color>";
        }

        // 立ち絵切り替え
        if (_enemyPortraitImage != null && _enemySpriteList != null && _enemySpriteList.Count > 0)
        {
            int spriteIndex = GetCurrentEnemySpriteIndex();
            bool hasSprite = _enemySpriteList[spriteIndex] != null;

            _enemyPortraitImage.sprite = _enemySpriteList[spriteIndex];
            _enemyPortraitImage.gameObject.SetActive(hasSprite);
        }
    }

    private void UpdatePassiveDisplay()
    {
        var passives = (GameDataManager.Instance != null) ? GameDataManager.Instance.AcquiredPassive : null;

        for (int i = 0; i < _passiveSlots.Count; i++)
        {
            var slot = _passiveSlots[i];
            if (slot == null || slot.RootObject == null) continue;

            // i番目のアイテムを持っているか
            if (passives != null && i < passives.Count)
            {
                PassiveType type = passives[i];

                if (slot.ItemImage != null)
                {
                    slot.ItemImage.sprite =
                        (GameDataManager.Instance != null) ? GameDataManager.Instance.GetPassiveIcon(type) : null;
                }
                slot.RootObject.SetActive(true);
            }
            else
            {
                slot.RootObject.SetActive(false);
            }
        }
    }

    // スコア詳細のダイススロット表示
    private void ShowDiceSlot(int slotIndex, DiceScoreStep step)
    {
        if (slotIndex >= _diceSlots.Length) return;
        var slot = _diceSlots[slotIndex];
        if (slot.Root == null) return;
        if (slot.DiceIcon != null && _diceManager != null && GameDataManager.Instance != null)
        {
            if (step.OriginalIndex < _diceManager.DiceList.Count)
            {
                DiceType type = _diceManager.DiceList[step.OriginalIndex].Type;
                Sprite faceSprite = GameDataManager.Instance.GetDiceFaceSprite(type, step.Value);

                if (faceSprite != null)
                {
                    slot.DiceIcon.sprite = faceSprite;
                    slot.DiceIcon.gameObject.SetActive(true);

                    if (slot.ValueText != null)
                        slot.ValueText.gameObject.SetActive(false);
                }
            }
        }

        if (slot.ValueText != null)
        {
            slot.ValueText.text = $"{step.Value}";
        }

        if (slot.SealIcon != null)
        {
            if (step.Seal != SealType.None && GameDataManager.Instance != null)
            {
                slot.SealIcon.sprite = GameDataManager.Instance.GetSealIcon(step.Seal);
                slot.SealIcon.gameObject.SetActive(true);
            }
            else
            {
                slot.SealIcon.gameObject.SetActive(false);
            }
        }
        slot.Root.gameObject.SetActive(true);
        StartCoroutine(PunchScaleRoutine(slot.Root.transform, 1.25f, 0.15f));
    }

    /// <summary>
    /// イカサマ処理
    /// </summary>

    private void OnCheatFaceSelected(int faceVal)
    {
        if (_targetDiceIndex >= 0)
        {
            _cheatingManager.TryUseDirectSet(_targetDiceIndex, faceVal);
            EndCheat();
        }
    }

    private void CancelCheat()
    {
        EndCheat();
    }

    private void EndCheat()
    {
        _currentCheatMode = CheatMode.None;
        _targetDiceIndex = -1;

        if (_cheatBunnerPanel != null) _cheatBunnerPanel.SetActive(false);
        if (_cheatFaceSelectGroup != null) _cheatFaceSelectGroup.SetActive(false);

        UpdateUI();
    }

    /// <summary>
    /// 演出関係
    /// </summary>

    // ステージクリア演出
    private IEnumerator PlayBattleResultSequenceRoutine(int baseCoins, int missionBonus, int passiveCoins)
    {
        _requestResultSkip = false;
        if (_resultScreenSkipButton != null) _resultScreenSkipButton.gameObject.SetActive(true);
        _resultNextButton.gameObject.SetActive(false);
        _gameOverRetryButton.gameObject.SetActive(false);

        // 初期状態のセット
        for (int i = 0; i < _missionStarImages.Length; i++)
        {
            SetStarState(_missionStarImages[i], false);
        }

        _resultBaseCoinText.text = "クリア報酬 : + 0 C";
        _resultBonusCoinText.text = "ボーナス : + 0 C";
        if (_resultPassiveCoinText != null) _resultPassiveCoinText.gameObject.SetActive(false);
        _resultTotalCoinText.text = "獲得総額 : + 0 C";

        // ミッション達成状況の取得
        bool[] missionStatus = new bool[3] { false, false, false };
        if (MissionManager.Instance != null)
        {
            missionStatus[0] = MissionManager.Instance.IsTurnMissionCleared;
            missionStatus[1] = MissionManager.Instance.IsHandMissionCleared;
            missionStatus[2] = MissionManager.Instance.IsNumberMissionCleared;
        }

        // 星表示までの待ち時間
        yield return new WaitForSeconds(0.5f);

        // 星表示
        if (!_requestResultSkip)
        {
            bool anyCleared = false;
            for (int i = 0; i < _missionStarImages.Length; i++)
            {
                if (missionStatus[i])
                {
                    SetStarState(_missionStarImages[i], true);
                    StartCoroutine(PunchScaleRoutine(_missionStarImages[i].transform, 1.35f, 0.25f));
                    anyCleared = true;
                }
            }

            // 効果音
            if (anyCleared && SoundManager.Instance != null)
            {
                //SoundManager.Instance.PlaySE(); 
            }

            float timer = 0.5f;
            while (timer > 0 && !_requestResultSkip)
            {
                timer -= Time.deltaTime;
                yield return null;
            }
        }

        // クリア報酬を表示
        if (!_requestResultSkip)
        {
            _resultBaseCoinText.text = $"クリア報酬 : + {baseCoins} C";
            _resultBaseCoinText.gameObject.SetActive(true);
            if (SoundManager.Instance != null) SoundManager.Instance.PlaySE(SeType.CoinGet, 0.5f);

            float timer = 0.5f;
            while (timer > 0 && !_requestResultSkip)
            {
                timer -= Time.deltaTime;
                yield return null;
            }
        }

        // ボーナスコインを表示
        if (!_requestResultSkip)
        {
            _resultBonusCoinText.text = $"ボーナス : + {missionBonus} C";
            _resultBonusCoinText.gameObject.SetActive(true);
            if (SoundManager.Instance != null) SoundManager.Instance.PlaySE(SeType.CoinGet, 0.5f);

            float timer = 0.5f;
            while (timer > 0 && !_requestResultSkip)
            {
                timer -= Time.deltaTime;
                yield return null;
            }
        }

        // 金属探知機
        bool hasPassive = passiveCoins > 0;
        if (!_requestResultSkip && hasPassive)
        {
            _resultPassiveCoinText.text = $"金属探知機で {missionBonus} C 発見！";
            _resultPassiveCoinText.gameObject.SetActive(true);
            if (SoundManager.Instance != null) SoundManager.Instance.PlaySE(SeType.CoinGet, 0.5f);

            float timer = 0.5f;
            while (timer > 0 && !_requestResultSkip)
            {
                timer -= Time.deltaTime;
                yield return null;
            }
        }

        // スキップボタンが押された場合、ここまでの内容を一括表示
        if (_requestResultSkip)
        {
            for (int i = 0; i < _missionStarImages.Length && i < 3; i++)
            {
                SetStarState(_missionStarImages[i], missionStatus[i]);
            }

            _resultBaseCoinText.text = $"クリア報酬 : + {baseCoins} C";
            _resultBonusCoinText.text = $"ボーナス : + {missionBonus} C";
            if (hasPassive)
            {
                _resultPassiveCoinText.text = $"金属探知機で {passiveCoins} C 発見！";
                _resultPassiveCoinText.gameObject.SetActive(true);
            }
        }

        // 合計のカウントアップ + 拍動
        int totalCoins = baseCoins + missionBonus + passiveCoins;
        yield return StartCoroutine(AnimateValueRoutine(_resultTotalCoinText, 0, totalCoins, ResultAnimType.Coin, "獲得総額 : +", "C"));

        StartCoroutine(PunchScaleRoutine(_resultTotalCoinText.transform, 1.2f, 0.3f));
        if (SoundManager.Instance != null) SoundManager.Instance.PlaySE(SeType.CoinGet);

        yield return new WaitForSeconds(0.4f);

        // 次へボタン表示
        if (_resultScreenSkipButton != null) _resultScreenSkipButton.gameObject.SetActive(false);
        _resultNextButton.gameObject.SetActive(true);
    }

    // スコア詳細表示演出
    private IEnumerator PlayScoreSequenceRoutine(ScoreBreakdown breakdown)
    {
        // 初期表示クリア
        _requestSkipPhase = false;
        _screenSkipButton.gameObject.SetActive(true);
        _detailConfirmButton.gameObject.SetActive(false);
        _detailHandNameText.gameObject.SetActive(false);
        if (_bossBlockNoticeText != null) _bossBlockNoticeText.gameObject.SetActive(false);
        if (_panelShakeTarget != null) _panelShakeTarget.localPosition = _originalPanelPos;
        for (int i = 0; i < _passiveItemSlots.Length; i++)
        {
            if (_passiveItemSlots[i] != null) _passiveItemSlots[i].gameObject.SetActive(false);
        }

        // 前ターンの色スケール変更をリセット
        ResetTextColor(_resultScoreText);
        ResetTextColor(_resultMultiplierText);
        ResetTextColor(_resultCoinsText);
        ResetTextColor(_detailFinalScoreText);

        int runningScore = 0;
        int runningCoins = 0;
        float runningMultiplier = 1.0f;

        _resultScoreText.text = "0 G";
        _resultCoinsText.text = "0 C";
        _resultMultiplierText.text = "×1.00";
        _detailFinalScoreText.text = "返済金額 : 0 G";
        ApplyColorByTier(_resultScoreText, 0, _scoreValueTiers);
        ApplyColorByTier(_resultMultiplierText, 1.0f, _multiplierValueTiers);

        for (int i = 0; i < _diceSlots.Length; i++)
        {
            if (_diceSlots[i].Root != null) _diceSlots[i].Root.SetActive(false);
        }

        // 1. ダイスを1つずつ表示
        var steps = breakdown.SortedDiceSteps;
        for (int i = 0; i < steps.Count; i++)
        {
            // スキップされたらループ脱出
            if (_requestSkipPhase) break;

            var step = steps[i];
            ShowDiceSlot(i, step);

            // シールがある場合
            if (step.Seal != SealType.None)
            {
                PlaySealTriggerEffect(step.Seal, i);

                // スコア加算反映+拍動
                if (step.AddScore > 0)
                {
                    float prev = runningScore;
                    runningScore += step.AddScore;
                    yield return StartCoroutine(AnimateValueRoutine(_resultScoreText, prev, runningScore, ResultAnimType.Score, "", "G"));
                }

                // 倍率変化を反映+拍動
                if (step.MultiplierRate > 1.01f || step.MultiplierRate < 0.99f)
                {
                    float prev = runningMultiplier;
                    runningMultiplier *= step.MultiplierRate;
                    yield return StartCoroutine(AnimateValueRoutine(_resultMultiplierText, prev, runningMultiplier, ResultAnimType.Multiplier, "×", ""));
                }

                // コイン加算
                if (step.Seal == SealType.Treasure)
                {
                    float prev = runningCoins;
                    runningCoins += 1;
                    yield return StartCoroutine(AnimateValueRoutine(_resultCoinsText, prev, runningCoins, ResultAnimType.Coin, "+", "C"));
                }
            }

            // 次のダイス表示まで待機
            float waitTimer = 0.5f;
            while (waitTimer > 0 && !_requestSkipPhase)
            {
                waitTimer -= Time.deltaTime;
                yield return null;
            }
        }

        // スキップされた場合一括表示
        if (_requestSkipPhase)
        {
            for (int i = 0; i < steps.Count; i++)
            {
                ShowDiceSlot(i, steps[i]);
            }

            // スコア
            int totalBase = breakdown.HandBaseScore + breakdown.UnusedDiceScore + breakdown.SealAddScore;
            _resultScoreText.text = $"{totalBase} G";
            ApplyColorByTier(_resultScoreText, totalBase, _scoreValueTiers);

            // コイン
            _resultCoinsText.text = $"+ {breakdown.EarnedCoins} C";

            // 倍率
            _resultMultiplierText.text = $"× {breakdown.Multiplier:F2}";
            ApplyColorByTier(_resultMultiplierText, breakdown.Multiplier, _multiplierValueTiers);

            // パッシブスロットを表示
            for (int i = 0; i < _passiveItemSlots.Length; i++)
            {
                if (_passiveItemSlots[i] == null) continue;
                if (i < breakdown.TriggeredPassives.Count && GameDataManager.Instance != null)
                {
                    _passiveItemSlots[i].sprite = GameDataManager.Instance.GetPassiveIcon(breakdown.TriggeredPassives[i]);
                    _passiveItemSlots[i].gameObject.SetActive(true);
                }
            }

            // 役名を表示
            _detailHandNameText.text = $"{breakdown.HandName}";
            _detailHandNameText.gameObject.SetActive(true);

            _requestSkipPhase = false;
        }
        else
        {
            // Phase1 : ボス特性ブロック演出
            _requestSkipPhase = false;

            if (breakdown.IsBossTraitBlocked)
            {
                if (_bossBlockNoticeText != null)
                {
                    _bossBlockNoticeText.text = "ガード！";

                    // ガード音を再生
                    //if (SoundManager.Instance != null) SoundManager.Instance.PlaySE();
                    yield return StartCoroutine(ShakeAndFadeTextRoutine(_bossBlockNoticeText, 14f, 0.35f, 0.25f));
                }
            }
            else if (breakdown.BossMultiplier < 0.99f)
            {
                if (_bossBlockNoticeText != null) _bossBlockNoticeText.gameObject.SetActive(false);

                // ボス特性で減算
                //if (SoundManager.Instance != null) SoundManager.Instance.PlaySE();
                float prev = runningMultiplier;
                runningMultiplier *= breakdown.BossMultiplier;
                yield return StartCoroutine(AnimateValueRoutine(_resultMultiplierText, prev, runningMultiplier, ResultAnimType.Multiplier, "×", ""));
            }

            // 待ち時間
            float phaseWait = 0.5f;
            while (phaseWait > 0 && !_requestSkipPhase)
            {
                phaseWait -= Time.deltaTime;
                yield return null;
            }

            // Phase2 : パッシブ倍率の加算
            _requestSkipPhase = false;

            if (breakdown.PassiveMultiplier > 1.01f)
            {
                for (int i = 0; i < _passiveItemSlots.Length; i++)
                {
                    if (_passiveItemSlots[i] == null) continue;

                    if (i < breakdown.TriggeredPassives.Count)
                    {
                        PassiveType pType = breakdown.TriggeredPassives[i];
                        if (GameDataManager.Instance != null)
                            _passiveItemSlots[i].sprite = GameDataManager.Instance.GetPassiveIcon(pType);

                        _passiveItemSlots[i].gameObject.SetActive(true);
                    }
                    else
                    {
                        _passiveItemSlots[i].gameObject.SetActive(false);
                    }
                }
                //if (SoundManager.Instance != null) SoundManager.Instance.PlaySE();

                float prev = runningMultiplier;
                runningMultiplier *= breakdown.PassiveMultiplier;
                yield return StartCoroutine(AnimateValueRoutine(_resultMultiplierText, prev, runningMultiplier, ResultAnimType.Multiplier, "×", ""));

                phaseWait = 0.5f;
                while (phaseWait > 0 && !_requestSkipPhase)
                {
                    phaseWait -= Time.deltaTime;
                    yield return null;
                }
            }

            // Phase3 : 役名表示、スコア、倍率加算
            _requestSkipPhase = false;

            _detailHandNameText.text = $"{breakdown.HandName}";
            _detailHandNameText.gameObject.SetActive(true);
            StartCoroutine(PunchScaleRoutine(_detailHandNameText.transform, 1.4f, 0.3f));

            // SEの再生
            PlayHandResultSE(breakdown.HandType);

            // 役のスコア加算
            int prevScore = runningScore;
            runningScore += breakdown.HandBaseScore + breakdown.UnusedDiceScore;
            yield return StartCoroutine(AnimateValueRoutine(_resultScoreText, prevScore, runningScore, ResultAnimType.Score, "", "G"));

            // 役の倍率反映
            if (breakdown.HandType == HandType.Straight || breakdown.HandType == HandType.FullHouse)
            {
                float prevMul = runningMultiplier;
                float prevCoin = runningCoins;
                if (breakdown.HandType == HandType.FullHouse) runningMultiplier *= 1.5f;
                if (breakdown.HandType == HandType.Straight)
                {
                    runningMultiplier *= 2.0f;
                    runningCoins += 3;
                }
                yield return StartCoroutine(AnimateValueRoutine(_resultMultiplierText, prevMul, runningMultiplier, ResultAnimType.Multiplier, "×", ""));
                yield return StartCoroutine(AnimateValueRoutine(_resultCoinsText, prevCoin, runningCoins, ResultAnimType.Coin, "+", "C"));
            }

            // 役表示待ち時間
            float phase1Wait = 0.5f;
            while (phase1Wait > 0 && !_requestSkipPhase)
            {
                phase1Wait -= Time.deltaTime;
                yield return null;
            }
        }

        // Phase4 : 最終金額の強調表示
        _requestSkipPhase = false;

        // 金額を0からカウントアップ
        yield return StartCoroutine(AnimateValueRoutine(_detailFinalScoreText, 0, breakdown.FinalScore, ResultAnimType.Score, "返済金額 : +", "G"));

        // 役に応じてパネルを振動
        var shake = GetHandShakeParams(breakdown.HandType);
        yield return StartCoroutine(ShakePanelRoutine(shake.intensity, shake.duration));

        yield return new WaitForSeconds(0.5f);

        // 次に進むボタンの表示
        _screenSkipButton.gameObject.SetActive(false);
        _detailConfirmButton.gameObject.SetActive(true);
    }

    // 数値カウント+拍動（拡大/縮小）+文字色変化の統合ルーチン
    private IEnumerator AnimateValueRoutine(
       TextMeshProUGUI textMesh,
        float startVal,
        float targetVal,
        ResultAnimType animType,
        string prefix = "",
        string suffix = "")
    {
        if (textMesh == null) yield break;

        float delta = targetVal - startVal;
        bool isMultiplier = (animType == ResultAnimType.Multiplier);

        // 変化がない場合、アニメーションしない
        if (isMultiplier ? Mathf.Abs(targetVal / Mathf.Max(0.001f, startVal) - 1.0f) < 0.005f : Mathf.Abs(delta) < 0.001f)
        {
            textMesh.text = isMultiplier ? $"{prefix} {targetVal:F2} {suffix}" : $"{prefix} {Mathf.RoundToInt(targetVal)} {suffix}";
            yield break;
        }

        // duration と拍動回数の算出
        float duration = 0.5f;
        int pulseCount = 1;
        if (animType == ResultAnimType.Score)
        {
            if (delta >= 5000f)
            {
                duration = 1.5f;
                pulseCount = 3;
            }
            else if (delta >= 1000f)
            {
                duration = 1.0f;
                pulseCount = 2;
            }
            else
            {
                duration = 0.5f;
                pulseCount = 1;
            }
        }

        // 拍動スケールの算出
        bool isIncrease = isMultiplier ? (targetVal >= startVal) : (delta >= 0);
        float peakScale = 1.0f;

        if (isIncrease)
        {
            if (isMultiplier)
            {
                // 1.2倍 ～ 1.6倍
                float ratio = targetVal / Mathf.Max(0.001f, startVal);
                peakScale = 1.2f + Mathf.Clamp01((ratio - 1.0f) / 1.5f) * 0.4f;
            }
            else
            {
                // 1.2倍 ～ 1.6倍
                peakScale = 1.2f + Mathf.Clamp01(delta / 1500f) * 0.4f;
            }
        }
        else
        {
            // 減少は変化量によらず一定縮小
            peakScale = 0.75f;
        }

        // 拍動中の色を変化量に応じて変化
        float colorEvaluationValue = isMultiplier ? (targetVal / Mathf.Max(0.001f, startVal)) : delta;
        var deltaTiers = isMultiplier ? _multiplierDeltaTiers : _scoreDeltaTiers;
        ApplyColorByTier(textMesh, colorEvaluationValue, deltaTiers);

        // カウントと拍動の動機
        float elapsed = 0f;
        int lastSoundInt = Mathf.RoundToInt(startVal);
        Transform targetTr = textMesh.transform;

        while (elapsed < duration)
        {
            if (_requestSkipPhase) break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smootT = Mathf.SmoothStep(0f, 1f, t);

            // 数値カウント補間
            float currentVal = Mathf.Lerp(startVal, targetVal, smootT);
            if (isMultiplier)
            {
                textMesh.text = $"{prefix} {currentVal:F2} {suffix}";
            }
            else
            {
                int currentInt = Mathf.RoundToInt(currentVal);
                textMesh.text = $"{prefix} {currentInt} {suffix}";

                // カウントアップ音
                if (Mathf.Abs(currentInt - lastSoundInt) >= Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(delta)) / 15f))
                {
                    lastSoundInt = currentInt;
                    //if (SoundManager.Instance != null) SoundManager.Instance.PlaySE();
                }
            }
            // 拍動
            float pulseSin = Mathf.Abs(Mathf.Sin(t * Mathf.PI * pulseCount));
            targetTr.localScale = Vector3.Lerp(Vector3.one, Vector3.one * peakScale, pulseSin);

            yield return null;
        }

        // 完了処理
        targetTr.localScale = Vector3.one;
        if (isMultiplier)
        {
            textMesh.text = $"{prefix} {targetVal:F2} {suffix}";
            ApplyColorByTier(textMesh, targetVal, _multiplierDeltaTiers);
        }
        else
        {
            textMesh.text = $"{prefix} {Mathf.RoundToInt(targetVal)} {suffix}";
            ApplyColorByTier(textMesh, targetVal, _scoreDeltaTiers);
        }
    }

    // 色変更なしのオーバーロード
    private IEnumerator PunchScaleRoutine(Transform target, float scaleMultiplier, float duration = 0.2f)
    {
        if (target == null) yield break;

        Vector3 origin = Vector3.one;
        Vector3 peak = origin * scaleMultiplier;
        float half = duration * 0.5f;

        float t = 0f;
        while (t < half)
        {
            t += Time.deltaTime;
            target.localScale = Vector3.Lerp(origin, peak, t / half);
            yield return null;
        }

        t = 0f;
        while (t < half)
        {
            t += Time.deltaTime;
            target.localScale = Vector3.Lerp(peak, origin, t / half);
            yield return null;
        }
        target.localScale = origin;
    }

    // スコアや倍率に応じて色を変化
    private void ApplyColorByTier(TextMeshProUGUI textMesh, float value, List<ScoreColorTier> tiers)
    {
        if (textMesh == null) return;

        // 倍率1.0の時は文字色を白に
        if (Mathf.Abs(value - 1.0f) < 0.01f)
        {
            textMesh.enableVertexGradient = false;
            textMesh.color = Color.white;
            return;
        }

        if (tiers == null || tiers.Count == 0) return;

        // 閾値の高い順にチェック
        var tier = tiers.OrderByDescending(x => x.Threshold).FirstOrDefault(x => value >= x.Threshold);

        if (tier != null)
        {
            if (tier.UseGradient)
            {
                textMesh.color = Color.white;
                textMesh.enableVertexGradient = true;
                textMesh.colorGradient = tier.Gradient;
            }
            else
            {
                textMesh.enableVertexGradient = false;
                textMesh.color = tier.SingleColor;
            }
        }
        else
        {
            textMesh.enableVertexGradient = false;
            textMesh.color = Color.white;
        }
    }

    // 前ターンの色の変化をリセット
    private void ResetTextColor(TextMeshProUGUI textMesh)
    {
        if (textMesh == null) return;
        textMesh.enableVertexGradient = false;
        textMesh.color = Color.white;
        textMesh.transform.localScale = Vector3.one;
    }

    // 役に応じてパネルを振動
    private IEnumerator ShakePanelRoutine(float intensity, float duration)
    {
        if (_panelShakeTarget == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float damper = 1f - Mathf.Clamp01(elapsed / duration);

            float offsetX = UnityEngine.Random.Range(-1f, 1f) * intensity * damper;
            float offsetY = UnityEngine.Random.Range(-1f, 1f) * intensity * damper;

            _panelShakeTarget.localPosition = _originalPanelPos + new Vector3(offsetX, offsetY, 0);
            yield return null;
        }
        _panelShakeTarget.localPosition = _originalPanelPos;
    }

    // スライダー増加アニメーション
    private IEnumerator AnimateQuotaSliderRoutine(int startScore, int targetScore)
    {
        float duration = 0.35f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);

            int currentVal = Mathf.RoundToInt(Mathf.Lerp(startScore, targetScore, t));

            if (_quotaSlider != null) _quotaSlider.value = currentVal;
            if (_quotaText != null) _quotaText.text = $"返済額：{currentVal} / {_battleManager.TargetQuota} G";

            yield return null;
        }
        if (_quotaSlider != null) _quotaSlider.value = targetScore;
        if (_quotaText != null) _quotaText.text = $"返済額：{targetScore} / {_battleManager.TargetQuota} G";
    }

    // テキストを振動させ、フェードアウトさせる
    private IEnumerator ShakeAndFadeTextRoutine(
        TextMeshProUGUI targetText,
        float shakeIntensity = 12f,
        float shakeDuration = 0.35f,
        float fadeDuration = 0.3f)
    {
        if (targetText == null) yield break;

        targetText.gameObject.SetActive(true);
        Vector3 originPos = targetText.transform.localPosition;
        Color originColor = targetText.color;
        targetText.color = new Color(originColor.r, originColor.g, originColor.b, 1f);

        // 振動
        float elapsed = 0f;
        while (elapsed < shakeDuration)
        {
            elapsed += Time.deltaTime;
            float offsetX = UnityEngine.Random.Range(-1f, 1f) * shakeIntensity;
            float offsetY = UnityEngine.Random.Range(-1f, 1f) * shakeIntensity;

            targetText.transform.localPosition = originPos + new Vector3(offsetX, offsetY, 0f);
            yield return null;
        }
        targetText.transform.localPosition = originPos;

        // フェードアウト
        elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            targetText.color = new Color(originColor.r, originColor.g, originColor.b, alpha);
            yield return null;
        }

        targetText.gameObject.SetActive(false);
        targetText.color = originColor;
    }

    // 星の点灯/消灯切り替え
    private void SetStarState(Image starImage, bool isCleared)
    {
        if (starImage == null) return;

        if (_starClearedSprite != null && _starEmptySprite != null)
        {
            starImage.sprite = isCleared ? _starClearedSprite : _starEmptySprite;
            starImage.color = Color.white;
        }
    }

    // シールごとのエフェクトとSEを再生
    private void PlaySealTriggerEffect(SealType seal, int diceIndex)
    {
        // 未実装
    }

    // 役に応じたSEを再生
    private void PlayHandResultSE(HandType hand)
    {
        if (SoundManager.Instance != null) return;

        switch (hand)
        {
            case HandType.NoHand:
                SoundManager.Instance.PlaySE(SeType.HandNone);
                break;
            case HandType.OnePair:
            case HandType.TwoPair:
            case HandType.ThreeDice:
                SoundManager.Instance.PlaySE(SeType.HandCommon);
                break;
            case HandType.FourDice:
            case HandType.FullHouse:
            case HandType.Straight:
                SoundManager.Instance.PlaySE(SeType.HandBig);
                break;
            case HandType.FiveDice:
                SoundManager.Instance.PlaySE(SeType.HandJackpot);
                break;
        }
    }

    /// <summary>
    /// その他
    /// </summary>

    // 現在のStageIndexから_enemySpriteListの対応画像のIndexを返す
    private int GetCurrentEnemySpriteIndex()
    {
        if (GameDataManager.Instance == null) return 0;

        int stageIndex = GameDataManager.Instance.CurrentStageIndex;

        if (stageIndex <= 1) return stageIndex;
        if (stageIndex == 3) return 2;
        if (stageIndex == 4) return 3;
        if (stageIndex == 5) return 4;
        if (stageIndex == 6) return 5;
        if (stageIndex == 8) return 6;

        return 0;
    }

    // 役に応じた振動パラメータを返却
    private (float intensity, float duration) GetHandShakeParams(HandType hand)
    {
        switch (hand)
        {
            case HandType.NoHand:
            case HandType.OnePair:
                return (0f, 0f);
            case HandType.TwoPair:
            case HandType.ThreeDice:
                return (8f, 0.22f);
            case HandType.FourDice:
            case HandType.FullHouse:
            case HandType.Straight:
                return (16f, 0.35f);
            case HandType.FiveDice:
                return (30f, 0.4f);
            default:
                return (0f, 0f);
        }
    }

    // 【チュートリアル用】指定したボタンだけを表示し、それ以外を非表示にする
    public void SetTutorialButtonVisibility(
        bool showThrow,
        bool showReroll,
        bool showSubmit,
        bool showMission)
    {
        if (_throwButton != null) _throwButton.gameObject.SetActive(showThrow);
        if (_rerollButton != null) _rerollButton.gameObject.SetActive(showReroll);
        if (_submitButton != null) _submitButton.gameObject.SetActive(showSubmit);
        if (_openMissionPanelButton != null) _openMissionPanelButton.gameObject.SetActive(showMission);
    }


    ////////////////////
    /// デバッグ
    ////////////////////
    [Header("デバッグ用")]
    [SerializeField] private Button _battleSkipButton;
}
