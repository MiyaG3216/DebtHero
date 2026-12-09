using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using TMPro;
using UnityEngine.Rendering;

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

    private SealType _selectedSeal = SealType.None;
    private int _selectedDiceIndex = 0;             // 選択中のダイス

    private List<PassiveType> _currentOfferedPassives = new List<PassiveType>();
    private int _selectedPassiveCardIndex = -1;

    private bool _initialSealSetup = false;     // 初期シール貼り付けフラグ

    // ===== プロパティ =====
    public bool IsAnyPanelOpen
    {
        get
        {
            if (_rewardPanel != null && _rewardPanel.activeSelf) return true;
            if (_passiveSelectPanel != null && _passiveSelectPanel.activeSelf) return true;

            return false;
        }
    }

    // ===== Unityメッセージ =====
    private void Start()
    {
        // シールカードのクリックイベント登録
        for (int i = 0; i < _sealCardButtons.Count; i++)
        {
            int index = i;
            _sealCardButtons[i].onClick.AddListener(() => OnSealCardClicked(index));
        }

        // ダイスタブのクリックイベント登録
        for (int i = 0; i < _diceTabButtons.Count; i++)
        {
            int index = i;
            _diceTabButtons[i].onClick.AddListener(() => OnDiceTabClicked(index));
        }

        // 面ボタンのクリックイベント
        for (int i = 0; i < _faceButtons.Count; i++)
        {
            int index = i + 1;
            _faceButtons[i].onClick.AddListener(() => OnFaceButtonClicked(index));
        }

        // 「次へ」ボタン
        if (_nextStageButton != null)
            _nextStageButton.onClick.AddListener(OnNextStageClicked);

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
        _selectedSeal = SealType.None;
        _selectedDiceIndex = 0;

        _rewardPanel.SetActive(true);
        UpdateRewardUI();
    }

    // パッシブアイテム選択パネルを開く
    public void OpenPassiveRewardUI(int bossTier)
    {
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
            if (i < _rewardManager.CurrentOfferSeals.Count)
            {
                _sealCardButtons[i].gameObject.SetActive(true);

                SealType seal = _rewardManager.CurrentOfferSeals[i];

                string isSelected = (_selectedSeal == seal) ? "\n<color=green>【選択中】</color>" : "";

                // シール名と説明を取得
                string sealName = GameMasterData.GetSealName(seal);
                string sealDesc = GameMasterData.GetSealDescription(seal);

                _sealCardText[i].text = $"<b>{sealName}</b>\n{sealDesc}{isSelected}";

                // シール画像を設定
                if (_sealCardIcons != null && i < _sealCardIcons.Count && _sealCardIcons[i] != null)
                {
                    Sprite icon = (GameDataManager.Instance != null) ?
                        GameDataManager.Instance.GetSealIcon(seal) : null;

                    if (icon != null)
                    {
                        _sealCardIcons[i].sprite = icon;
                        _sealCardIcons[i].gameObject.SetActive(true);
                    }
                    else
                    {
                        _sealCardIcons[i].gameObject.SetActive(false);
                    }
                }

                _sealCardButtons[i].interactable = remaining > 0;
            }
            else
            {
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

                //string isCurrent = (i == _selectedDiceIndex) ? "<color=green>▶</color>" : " ";
                //_diceTabTexts[i].text = $"{isCurrent}ダイス[{i + 1}]\n({GameMasterData.GetDiceName(dice.Type)})";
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

            //string sealText = (sealOnFace != SealType.None) ? $"<{GameMasterData.GetSealName(sealOnFace)}>" : "[空き]";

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
            _faceButtons[i].interactable = (_selectedSeal != SealType.None) && (remaining > 0);
            _faceButtons[i].image.color = Color.white;
        }

        // 『次へ進む』ボタン
        if (_nextStageButton != null)
        {
            _nextStageButton.interactable = (remaining <= 0);
        }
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
                {
                    _passiveCardFrames[i].color = isSelected ? Color.yellow : Color.white;
                }

                _passiveCardButtons[i].gameObject.SetActive(true);
            }
            else
            {
                _passiveCardButtons[i].gameObject.SetActive(false);
            }
        }
    }

    // シールカードがクリックされた時のイベント
    private void OnSealCardClicked(int cardIndex)
    {
        if (cardIndex < _rewardManager.CurrentOfferSeals.Count)
        {
            _selectedSeal = _rewardManager.CurrentOfferSeals[cardIndex];
            UpdateRewardUI();
        }
    }

    // ダイスタブがクリックされたときのイベント
    private void OnDiceTabClicked(int diceIndex)
    {
        _selectedDiceIndex = diceIndex;
        UpdateRewardUI();
    }

    // 面ボタンがクリックされたときのイベント（シールを貼る）
    private void OnFaceButtonClicked(int faceValue)
    {
        if (_selectedSeal == SealType.None) return;

        // シールを貼り付け
        bool success = _rewardManager.ApplySealToDice(_selectedSeal, _selectedDiceIndex, faceValue);

        if (success)
        {
            // シール貼り付け音
            if (SoundManager.Instance != null) SoundManager.Instance.PlaySE(SeType.SealAttach);

            // 貼れたら選択を解除
            _selectedSeal = SealType.None;

            UpdateRewardUI();
        }
    }

    // 次へボタンがクリックされたとき
    private void OnNextStageClicked()
    {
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
        _selectedSeal = SealType.None;
        _selectedDiceIndex = 0;

        _rewardPanel.SetActive(true);
        UpdateRewardUI();
    }

    ////////////////////
    /// デバッグ
    ////////////////////

    [Header("デバッグ用")]
    [SerializeField] private Button _sealSkipButton;

    // シール貼り付けをスキップ
    private void OnSealSkipCliced()
    {
        if (_rewardManager != null)
        {
            while (_rewardManager.RemainingPicks > 0)
            {
                _rewardManager.ApplySealToDice(SealType.None, 0, 1);
                break;
            }
        }
        OnNextStageClicked();
    }

}
