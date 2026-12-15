using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class RewardUIManager : MonoBehaviour
{
    // ===== フィールド =====
    [Header("参照")]
    [SerializeField] private RewardManager _rewardManager;

    [Header("パネル")]
    [SerializeField] private GameObject _rewardPanel;       // パネル
    [SerializeField] private TextMeshProUGUI _headerText;   // ヘッダーテキスト（残りピック数）
    [SerializeField] private Button _nextStageButton;       // 次へ進む

    [Header("提示シール")]
    [SerializeField] private List<Button> _sealCardButtons;
    [SerializeField] private List<TextMeshProUGUI> _sealCardText;
    [SerializeField] private List<Image> _sealCardIcons;

    [Header("ダイス選択タブ 5個")]
    [SerializeField] private List<Button> _diceTabButtons;
    [SerializeField] private List<TextMeshProUGUI> _diceTabTexts;
    [SerializeField] private List<Image> _diceTabIcons;

    [Header("ダイス面ボタン 6面")]
    [SerializeField] private List<Button> _faceButtons;
    [SerializeField] private List<TextMeshProUGUI> _faceTexts;
    [SerializeField] private List<Image> _faceSealIcons;

    [Header("パッシブ選択パネル")]
    [SerializeField] private GameObject _passiveSelectPanel;
    [SerializeField] private List<Button> _passiveCardButtons;
    [SerializeField] private List<Image> _passiveCardIcons;
    [SerializeField] private List<Image> _passiveCardFrames;
    [SerializeField] private List<TextMeshProUGUI> _passiveCardTexts;
    [SerializeField] private List<TextMeshProUGUI> _passiveCardDescs;
    [SerializeField] private Button _passiveConfirmButton;

    [Header("ドラッグ＆ドロップ設定")]
    [SerializeField] private Canvas _mainCanvas;

    [Header("警告")]
    [SerializeField] private GameObject _warningDialogPanel;
    [SerializeField] private TextMeshProUGUI _warningDialogText;
    [SerializeField] private Button _warningConfirmButton;
    [SerializeField] private Button _warningCancelButton;

    [Header("チュートリアル")]
    [SerializeField] private TutorialGuideUI _tutorialGuide;
    private int _tutorialStep = 0;

    private SealType[] _offeredSlotSeals = new SealType[5] { SealType.None, SealType.None, SealType.None, SealType.None, SealType.None };
    private int _selectedDiceIndex = 0;             // 選択中のダイス

    private List<PassiveType> _currentOfferedPassives = new List<PassiveType>();
    private int _selectedPassiveCardIndex = -1;

    private bool _initialSealSetup = false;     // 初期シール貼り付けフラグ
    private float _tutorialStartTime = 0f;

    // ===== プロパティ =====
    public bool IsAnyPanelOpen
    {
        get
        {
            if (_rewardPanel != null && _rewardPanel.activeSelf) return true;
            if (_passiveSelectPanel != null && _passiveSelectPanel.activeSelf) return true;
            if (_warningDialogPanel != null && _warningDialogPanel.activeSelf) return true;
            return false;
        }
    }

    public int RemainingPicks => (_rewardManager != null) ? _rewardManager.RemainingPicks : 0;

    // ===== Unityメッセージ =====
    private void Start()
    {
        if (_mainCanvas == null) _mainCanvas = GetComponentInParent<Canvas>();

        // ダイスタブのクリックイベント登録
        for (int i = 0; i < _diceTabButtons.Count; i++)
        {
            int index = i;
            _diceTabButtons[i].onClick.AddListener(() => OnDiceTabClicked(index));
        }

        // 「次へ」ボタン
        if (_nextStageButton != null)
            _nextStageButton.onClick.AddListener(OnNextStageClicked);

        if (_warningDialogPanel != null) _warningDialogPanel.SetActive(false);
        if (_warningConfirmButton != null) _warningConfirmButton.onClick.AddListener(ExecuteNextStage);
        if (_warningCancelButton != null) _warningCancelButton.onClick.AddListener(() => _warningDialogPanel.SetActive(false));

        // パッシブカードのクリックイベント
        for (int i = 0; i < _passiveCardButtons.Count; i++)
        {
            int index = i;
            _passiveCardButtons[i].onClick.AddListener(() => OnPassiveCardClicked(index));
        }

        // パッシブパネルの次へボタン
        if (_passiveConfirmButton != null)
            _passiveConfirmButton.onClick.AddListener(OnPassiveConfirmClicked);

        if (_passiveSelectPanel != null) _passiveSelectPanel.SetActive(false);

        ////////////////////
        /// デバッグ
        ////////////////////
        if (_sealSkipButton != null) _sealSkipButton.onClick.AddListener(OnSealSkipCliced);
    }

    // ===== メソッド =====
    public void OpenRewardUI()
    {
        // パッシブ獲得パネルを非表示
        if(_passiveSelectPanel!=null)_passiveSelectPanel.SetActive(false);

        _selectedDiceIndex = 0;

        // 提示されたシールを5枠のスロットに固定表示（左詰め防止）
        if (_rewardManager != null && _rewardManager.CurrentOfferSeals != null)
        {
            for (int i = 0; i < 5; i++)
            {
                _offeredSlotSeals[i] = (i < _rewardManager.CurrentOfferSeals.Count) ? _rewardManager.CurrentOfferSeals[i] : SealType.None;
            }
        }

        _rewardPanel.SetActive(true);
        UpdateRewardUI();
    }

    public void UpdateRewardUI()
    {
        if (_rewardManager == null) return;

        var diceList = (GameDataManager.Instance != null) ? GameDataManager.Instance.PlayerDiceList : null;
        if (diceList == null) return;

        // ヘッダーテキスト
        int remaining = _rewardManager.RemainingPicks;

        if (_initialSealSetup)
        {
            _headerText.text = (remaining > 0) ?
                $"シールを選んでダイスに貼ってください。（残り：{remaining} 枚）" :
                "『次へ進む』ボタンを押してください。";
        }
        else
        {
            _headerText.text = (remaining > 0) ?
                $"【勝利報酬】シールを選んでダイスに貼ってください。(残り：<b>{remaining} 枚</b>)" :
                "【貼り付け完了】『次へ進む』ボタンを押してください。";
        }

        // 提示シールカード
        for (int i = 0; i < _sealCardButtons.Count; i++)
        {
            SealType seal = _offeredSlotSeals[i];

            if (seal != SealType.None)
            {
                _sealCardButtons[i].gameObject.SetActive(true);

                string sealName = GameMasterData.GetSealName(seal);
                string sealDesc = GameMasterData.GetSealDescription(seal);
                _sealCardText[i].text = $"{sealName}\n{sealDesc}";

                if (_sealCardIcons != null && i < _sealCardIcons.Count && _sealCardIcons[i] != null)
                {
                    Sprite icon = (GameDataManager.Instance != null) ? GameDataManager.Instance.GetSealIcon(seal) : null;
                    _sealCardIcons[i].sprite = icon;
                    _sealCardIcons[i].gameObject.SetActive(icon != null);
                }

                var drag = _sealCardButtons[i].GetComponent<DraggableSealCard>();
                if (drag == null) drag = _sealCardButtons[i].gameObject.AddComponent<DraggableSealCard>();
                drag.Setup(seal, i, this, _mainCanvas);

                _sealCardButtons[i].interactable = remaining > 0;
            }
            else
            {
                // 使用済みの枠は非表示
                _sealCardButtons[i].gameObject.SetActive(false);
            }
        }

        // ダイスタブの表示
        for (int i = 0; i < _diceTabButtons.Count; i++)
        {
            if (i < diceList.Count)
            {
                var dice = diceList[i];
                bool isSelected = (i == _selectedDiceIndex);
                _diceTabTexts[i].text = $"ダイス {i + 1}";

                // ダイスアイコンを表示
                if (_diceTabIcons != null && i < _diceTabIcons.Count && _diceTabIcons[i] != null)
                    _diceTabIcons[i].sprite = GameDataManager.Instance.GetDiceIcon(dice.Type);

                // 選択中はボタンを黄色に
                _diceTabButtons[i].image.color = isSelected ? Color.yellow : Color.white;
            }
        }

        // 選択中ダイスの1-6の面表示
        var currentDice = diceList[_selectedDiceIndex];

        for (int i = 0; i < _faceButtons.Count; i++)
        {
            int faceVal = i + 1;

            SealType sealOnFace = currentDice.GetSealOnFace(faceVal);

            // 面の数字を表示
            _faceTexts[i].text = $"{faceVal}";

            // 貼られているシールを表示
            if (_faceSealIcons != null && i < _faceSealIcons.Count && _faceSealIcons[i] != null)
            {
                if (sealOnFace != SealType.None)
                {
                    _faceSealIcons[i].sprite = GameDataManager.Instance.GetSealIcon(sealOnFace);
                    _faceSealIcons[i].gameObject.SetActive(true);
                }
                else
                {
                    _faceSealIcons[i].gameObject.SetActive(false);
                }
            }
            // シールが選択されていて、ピック数が残っていれば貼れる
            _faceButtons[i].interactable = true;
            _faceButtons[i].image.color = Color.white;
        }

        // 『次へ進む』ボタン
        if (_nextStageButton != null)
        {
            _nextStageButton.interactable = true;
        }
    }

    // シールが特定のダイス面にドロップされたときの処理
    public bool OnSealDroppedOnFace(SealType seal, int slotIndex, int faceValue)
    {
        if (_rewardManager == null || _rewardManager.RemainingPicks <= 0) return false;

        bool success = _rewardManager.ApplySealToDice(seal, _selectedDiceIndex, faceValue);
        if (success)
        {
            if (slotIndex >= 0 && slotIndex < _offeredSlotSeals.Length)
                _offeredSlotSeals[slotIndex] = SealType.None;

            // 効果音の再生
            if (SoundManager.Instance != null) SoundManager.Instance.PlaySE(SeType.SealAttach);

            // チュートリアル進行
            bool isTutorial = (GameDataManager.Instance != null &&
                               GameDataManager.Instance.IsTutorialEnabled &&
                               _initialSealSetup);

            if (isTutorial)
            {
                if (_tutorialStep == 0 && seal == SealType.Blaze)
                {
                    _tutorialStep = 1;
                    if (_tutorialGuide != null)
                        _tutorialGuide.HideAll();

                    GameObject blazeButton = (_sealCardButtons.Count > 0) ? _sealCardButtons[0].gameObject : null;
                    GameObject face1Btn = (_faceButtons.Count > 0) ? _faceButtons[0].gameObject : null;
                    _tutorialGuide.HighLightTargets(blazeButton, face1Btn);

                    _tutorialGuide.ShowMessage(
                        "残りは好きなように貼ってみよう",
                        Vector2.zero,
                        true,
                        () => { _tutorialGuide.HideAll(); });

                }
            }

            // 3枚貼り終えた時
            if (_rewardManager.RemainingPicks <= 0)
            {
                if (isTutorial)
                {
                    // 次へボタン以外を暗転し誘導
                    _tutorialStep = 2;
                    if (_tutorialGuide != null)
                    {
                        _tutorialGuide.HighLightTargets(_nextStageButton.gameObject);
                        _tutorialGuide.ShowMessage(
                            "準備完了！『次へ進む』を押して、次へ進もう",
                            Vector2.zero,
                            false);

                        _tutorialGuide.PlayTapAnimation(_nextStageButton.GetComponent<RectTransform>());
                    }
                }
            }

            UpdateRewardUI();
            return true;
        }
        return false;
    }

    // ドロップされたオブジェクトから1～6の面番号を取得する
    public int GetFaceValueFromObject(GameObject obj)
    {
        for (int i = 0; i < _faceButtons.Count; i++)
        {
            // ボタン自身またはその子の上で話されたか判定
            if (_faceButtons[i].gameObject == obj || obj.transform.IsChildOf(_faceButtons[i].transform))
            {
                return i + 1;
            }
        }
        return -1;
    }

    // ダイスタブがクリックされたときのイベント
    private void OnDiceTabClicked(int diceIndex)
    {
        _selectedDiceIndex = diceIndex;
        UpdateRewardUI();
    }

    // 次へボタンがクリックされたとき
    private void OnNextStageClicked()
    {
        int remaining = RemainingPicks;

        if (remaining > 0)
        {
            // 残り枚数がある場合は警告ダイアログを表示
            if (_warningDialogPanel != null)
            {
                if (_warningDialogText != null)
                {
                    _warningDialogText.text = $"まだシールを貼ることができます。\n（残り {remaining} 枚）\n本当に進みますか？";
                }
                _warningDialogPanel.SetActive(true);
            }
            else
            {
                ExecuteNextStage();
            }
        }
        else
        {
            // 残り0枚ならそのまま次へ
            ExecuteNextStage();
        }
    }

    // 次のシーンへの遷移処理
    private void ExecuteNextStage()
    {
        if (_tutorialGuide != null) _tutorialGuide.HideAll();

        if (_warningDialogPanel != null) _warningDialogPanel.SetActive(false);
        _nextStageButton.interactable = false;

        // 初期シール貼り付け完了後はバトルへ
        if (_initialSealSetup)
        {
            _initialSealSetup = false;
            if (GameDataManager.Instance != null)
                GameDataManager.Instance.HasSetupInitialSeals = true;

            SceneManager.LoadScene("Scene_Battle");

            return;
        }

        // 通常報酬時はMapへ移動
        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.CurrentStageIndex++;
        }
        SceneManager.LoadScene("Scene_Map");
    }

    // パッシブアイテム選択パネルを開く
    public void OpenPassiveRewardUI(int bossTier)
    {
        // シールパネルを非表示にする
        if(_rewardPanel!=null)_rewardPanel.SetActive(false);

        _currentOfferedPassives.Clear();

        if (bossTier == 1)
        {
            _currentOfferedPassives.Add(PassiveType.VipCard);
            _currentOfferedPassives.Add(PassiveType.PlatinumBank);
            _currentOfferedPassives.Add(PassiveType.MetalDerector);
        }
        else
        {
            _currentOfferedPassives.Add(PassiveType.GoldCard);
            _currentOfferedPassives.Add(PassiveType.MagicianSet);
            _currentOfferedPassives.Add(PassiveType.ShowdownMedal);
            _currentOfferedPassives.Add(PassiveType.DiceCup);
        }

        _selectedPassiveCardIndex = -1;

        // アイテムを選択するまで次へボタンは不活性に
        if (_passiveConfirmButton != null) _passiveConfirmButton.interactable = false;

        UpdatePassiveCardsUI();
        _passiveSelectPanel.SetActive(true);
    }

    private void UpdatePassiveCardsUI()
    {
        // カードボタンの表示を更新
        for (int i = 0; i < _passiveCardButtons.Count; i++)
        {
            if (i < _currentOfferedPassives.Count)
            {
                PassiveType type = _currentOfferedPassives[i];
                bool isSelected = (i == _selectedPassiveCardIndex);

                _passiveCardTexts[i].text = GameMasterData.GetPassiveName(type);
                _passiveCardDescs[i].text = GameMasterData.GetPassiveDescription(type);

                // アイコン画像を切り替え
                if (_passiveCardIcons != null && i < _passiveCardIcons.Count && _passiveCardIcons[i] != null)
                {
                    if (GameDataManager.Instance != null)
                    {
                        _passiveCardIcons[i].sprite = GameDataManager.Instance.GetPassiveIcon(type);
                        _passiveCardIcons[i].gameObject.SetActive(true);
                    }
                }

                // 選択中のフレームの色を切り替える
                if (_passiveCardFrames != null && i < _passiveCardFrames.Count && _passiveCardFrames[i] != null)
                    _passiveCardFrames[i].color = isSelected ? Color.yellow : Color.white;

                _passiveCardButtons[i].gameObject.SetActive(true);
            }
            else
            {
                _passiveCardButtons[i].gameObject.SetActive(false);
            }
        }
    }

    // パッシブアイテムが選択されたとき
    private void OnPassiveCardClicked(int cardIndex)
    {
        _selectedPassiveCardIndex = cardIndex;
        if (_passiveConfirmButton != null)
        {
            // 決定ボタンを活性化
            _passiveConfirmButton.interactable = true;
        }

        UpdatePassiveCardsUI();
    }

    // パッシブパネルの決定ボタンが押されたとき
    private void OnPassiveConfirmClicked()
    {
        if (_selectedPassiveCardIndex < 0 || _selectedPassiveCardIndex >= _currentOfferedPassives.Count) return;

        PassiveType selectedPassive = _currentOfferedPassives[_selectedPassiveCardIndex];

        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.AcquiredPassive.Add(selectedPassive);
        }

        _passiveSelectPanel.SetActive(false);

        OpenRewardUI();
    }

    // ゲーム開始時の初期シール選択画面を開く
    public void OpenInitialSealUI()
    {
        _initialSealSetup = true;
        OpenRewardUI();

        // チュートリアル時は誘導開始
        if (GameDataManager.Instance != null && GameDataManager.Instance.IsTutorialEnabled)
        {
            StartCoroutine(StartRewardTutorialRoutine());
        }
    }

    // 初期シールチュートリアル
    private IEnumerator StartRewardTutorialRoutine()
    {
        _tutorialStep = 0;
        _tutorialStartTime = Time.time;

        // UIの配置が完了するまで待つ
        yield return new WaitForSeconds(0.35f);

        // シール貼り付け
        GameObject blazeButton = (_sealCardButtons.Count > 0) ? _sealCardButtons[0].gameObject : null;
        GameObject dice1Tab = (_diceTabButtons.Count > 0) ? _diceTabButtons[0].gameObject : null;
        GameObject face1Btn = (_faceButtons.Count > 0) ? _faceButtons[0].gameObject : null;

        if (_tutorialGuide != null)
        {
            _tutorialGuide.HighLightTargets(blazeButton, dice1Tab, face1Btn);
            _tutorialGuide.ShowMessage("【ブレイズ】をドラッグして貼り付けよう。");

            // アニメーション
            if (blazeButton != null && face1Btn != null)
                _tutorialGuide.PlayDragAnimetion(
                    blazeButton.GetComponent<RectTransform>(),
                    face1Btn.GetComponent<RectTransform>());
        }
    }

    ////////////////////
    /// デバッグ
    ////////////////////

    [Header("デバッグ用")]
    [SerializeField] private Button _sealSkipButton;

    // シール貼り付けをスキップ
    private void OnSealSkipCliced()
    {
        ExecuteNextStage();
    }
}
