using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using TMPro;

public class ShopUIManager : MonoBehaviour
{
    private enum ShopModalMode
    {
        None,
        BuyDice,
        ApplyPackSeal
    }

    // ===== フィールド =====
    [Header("参照")]
    [SerializeField] private ShopManager _shopManager;

    [Header("背景画像")]
    [SerializeField] private Image _shopBackgroundImage;
    [SerializeField] private Sprite _shopBg1;
    [SerializeField] private Sprite _shopBg2;

    [Header("ショップパネル")]
    [SerializeField] private GameObject _shopPanel;         // ショップパネル
    [SerializeField] private TextMeshProUGUI _shopTitleText;// ショップ名
    [SerializeField] private TextMeshProUGUI _coinsText;    //  所持コイン
    [SerializeField] private TextMeshProUGUI _bossHintText; // ボス特性のヒント
    [SerializeField] private Button _leaveShopButton;       // 店を出るボタン

    [Header("商品（ダイス）")]
    [SerializeField] private Button _buyEvenDiceButton;         // 偶数ダイス
    [SerializeField] private TextMeshProUGUI _evenDiceText;
    [SerializeField] private Image _evenDiceIcon;
    [SerializeField] private Button _buyHighRollerDiceButton;   // 高目ダイス
    [SerializeField] private TextMeshProUGUI _highrollerDiceText;
    [SerializeField] private Image _hirollerDiceIcon;
    [SerializeField] private Button _buyLowRollerDiceButton;    // 低目ダイス
    [SerializeField] private TextMeshProUGUI _lowRollerDiceText;
    [SerializeField] private Image _lowrollerDiceIcon;
    [SerializeField] private Button _buyOddDiceButton;          // 奇数ダイス
    [SerializeField] private TextMeshProUGUI _oddDiceText;
    [SerializeField] private Image _oddDiceIcon;
    [SerializeField] private Button _buyStraightDiceButton;     // 連番ダイス
    [SerializeField] private TextMeshProUGUI _straightDiceText;
    [SerializeField] private Image _straightDiceIcon;

    [Header("商品（シールパック）")]
    [SerializeField] private List<Button> _packButtons;             // シールパック
    [SerializeField] private List<TextMeshProUGUI> _packTexts;      // パック説明

    [Header("ダイスカスタマイズパネル")]
    [SerializeField] private GameObject _customizeModalPanel;   // ダイスカスタマイズパネル
    [SerializeField] private TextMeshProUGUI _modalTitleText;
    [SerializeField] private List<Button> _diceTabButtons;          // ダイス切り替えタブ
    [SerializeField] private List<TextMeshProUGUI> _diceTabTexts;   // タブテキスト
    [SerializeField] private List<Image> _modalDiceTabIcons;        // ダイスイメージ
    [SerializeField] private List<Button> _faceButtons;             // ダイス面
    [SerializeField] private List<TextMeshProUGUI> _faceTexts;      // ダイス面テキスト
    [SerializeField] private List<Image> _modalFaceSealIcons;       // シール画像
    [SerializeField] private Button _confirmButton;             // 決定ボタン
    [SerializeField] private TextMeshProUGUI _confirmButtonText;// 決定ボタンテキスト
    [SerializeField] private Button _cancelModalButton;         // 戻るボタン


    private ShopModalMode _currentMode = ShopModalMode.None;
    private DiceType _pendingDiceType;  // 購入予定ダイスタイプ
    private int _selectedDiceIndex = 0;
    private int _selectedFaceValue = -1;

    private SealPackData _currentPack;  // 購入予定シールパック
    private int _packSealStepIndex = 0; // パック購入時貼り付け済みシール数

    // ===== プロパティ =====

    // ===== Unityメッセージ =====
    private void Start()
    {
        // ダイス購入イベント
        _buyOddDiceButton.onClick.AddListener(() => OpenModalForDice(DiceType.Odd));
        _buyEvenDiceButton.onClick.AddListener(() => OpenModalForDice(DiceType.Even));
        _buyStraightDiceButton.onClick.AddListener(() => OpenModalForDice(DiceType.Straight));
        _buyHighRollerDiceButton.onClick.AddListener(() => OpenModalForDice(DiceType.HighRoller));
        _buyLowRollerDiceButton.onClick.AddListener(() => OpenModalForDice(DiceType.LowRoller));

        // シール購入イベント
        for (int i = 0; i < _packButtons.Count; i++)
        {
            int index = i;
            _packButtons[i].onClick.AddListener(() => StartPackPurchase(index));
        }

        // ダイスタブ選択
        for (int i = 0; i < _diceTabButtons.Count; i++)
        {
            int index = i;
            _diceTabButtons[i].onClick.AddListener(() => OnDiceTabSelected(index));
        }

        // 面選択
        for (int i = 0; i < _faceButtons.Count; i++)
        {
            int faceVal = i + 1;
            _faceButtons[i].onClick.AddListener(() => OnFaceSelected(faceVal));
        }

        _confirmButton.onClick.AddListener(OnConfirmClicked);
        _cancelModalButton.onClick.AddListener(CloseModal);
        _leaveShopButton.onClick.AddListener(OnLeaveShopClicked);

        if (_shopPanel != null) _shopPanel.SetActive(true);
        if (_customizeModalPanel != null) _customizeModalPanel.SetActive(false);
    }

    // ===== メソッド =====
    public void OpenShopUI(string hint, int visitCount)
    {
        // 訪問回数に応じて背景を変更
        if (_shopBackgroundImage != null) _shopBackgroundImage.sprite = (visitCount == 0) ? _shopBg1 : _shopBg2;

        _shopPanel.SetActive(true);
        if (_customizeModalPanel != null) _customizeModalPanel.SetActive(false);

        _shopTitleText.text = (visitCount == 1) ? "【よろずや】" : "【裏カジノショップ】";
        _bossHintText.text = $"<size=40>情報屋の噂話：</size>\n『<b>{hint}</b>』";

        UpdateShopUI();
    }

    public void UpdateShopUI()
    {
        int coins = (GameDataManager.Instance != null) ? GameDataManager.Instance.Coins : 0;
        _coinsText.text = $"所持金：<color=yellow><b>{coins} C</b></color>";

        if (_shopManager != null)
        {
            // 価格テキストの更新
            UpdateDiceButtonDisplay(_buyEvenDiceButton, _evenDiceText, _evenDiceIcon, DiceType.Even, coins);
            UpdateDiceButtonDisplay(_buyHighRollerDiceButton, _highrollerDiceText, _hirollerDiceIcon, DiceType.HighRoller, coins);
            UpdateDiceButtonDisplay(_buyLowRollerDiceButton, _lowRollerDiceText, _lowrollerDiceIcon, DiceType.LowRoller, coins);
            UpdateDiceButtonDisplay(_buyOddDiceButton, _oddDiceText, _oddDiceIcon, DiceType.Odd, coins);
            UpdateDiceButtonDisplay(_buyStraightDiceButton, _straightDiceText, _straightDiceIcon, DiceType.Straight, coins);

            // シールパック購入ボタン
            for (int i = 0; i < _packButtons.Count; i++)
            {
                if (i < _shopManager.SealPacks.Count)
                {
                    _packButtons[i].gameObject.SetActive(true);

                    var pack = _shopManager.SealPacks[i];
                    int price = _shopManager.GetPackPrice(pack);
                    _packTexts[i].text = $"{pack.PackName}( {price} C )\n{pack.Description}";
                    _packButtons[i].interactable = (coins >= price);
                }
                else
                {
                    _packButtons[i].gameObject.SetActive(false);
                }
            }
        }

    }

    private void UpdateDiceButtonDisplay(Button btn, TextMeshProUGUI txt, Image iconImg, DiceType type, int coins)
    {
        int price = _shopManager.GetDicePrice(type);
        string name = GameMasterData.GetDiceName(type);
        string desc = GameMasterData.GetDiceDescription(type);

        txt.text = $"{name}( {price} C)\n{desc}";
        btn.interactable = (coins >= price);

        // 商品画像を表示
        if (iconImg != null && GameDataManager.Instance != null)
        {
            Sprite icon = GameDataManager.Instance.GetDiceIcon(type);
            if (icon != null)
            {
                iconImg.sprite = icon;
                iconImg.gameObject.SetActive(true);
            }
        }
    }

    // ダイス購入時開く
    private void OpenModalForDice(DiceType diceType)
    {
        _currentMode = ShopModalMode.BuyDice;
        _pendingDiceType = diceType;
        _selectedDiceIndex = 0;
        _selectedFaceValue = -1;

        _modalTitleText.text = $"<<color=red>{GameMasterData.GetDiceName(diceType)}</color>>をどのダイスと置き替えますか？";
        _confirmButtonText.text = "決定";
        _confirmButton.gameObject.SetActive(true);
        _cancelModalButton.interactable = true;

        _customizeModalPanel.SetActive(true);
        UpdateModalUI();
    }

    // パック購入フロー
    private void StartPackPurchase(int packIndex)
    {
        if (packIndex >= _shopManager.SealPacks.Count) return;

        _currentPack = _shopManager.SealPacks[packIndex];
        _packSealStepIndex = 0;
        _currentMode = ShopModalMode.ApplyPackSeal;

        _selectedDiceIndex = 0;
        _selectedFaceValue = -1;

        _customizeModalPanel.SetActive(true);
        SetupPackSealStep();
    }

    private void SetupPackSealStep()
    {
        SealType currentSeal = _currentPack.Seals[_packSealStepIndex];
        int stepNumber = _packSealStepIndex + 1;

        _modalTitleText.text = $"[{stepNumber}/3枚目]【{GameMasterData.GetSealName(currentSeal)}】を貼る面を選ぼう。";
        _confirmButtonText.text = (stepNumber < 3) ? "貼る" : "完了";

        // 1枚目貼る前のみ戻る可能
        _cancelModalButton.interactable = (_packSealStepIndex == 0);

        _selectedFaceValue = -1;
        UpdateModalUI();
    }

    // ダイスタブ選択時
    private void OnDiceTabSelected(int index)
    {
        _selectedDiceIndex = index;
        _selectedFaceValue = -1;

        UpdateModalUI();
    }

    // 面がクリックされた
    private void OnFaceSelected(int faceValue)
    {
        if (_currentMode == ShopModalMode.ApplyPackSeal)
        {
            _selectedFaceValue = faceValue;
            UpdateModalUI();
        }
    }

    // パネル全体のUI更新
    private void UpdateModalUI()
    {
        var diceList = (GameDataManager.Instance != null) ? GameDataManager.Instance.PlayerDiceList : null;
        if (diceList == null) return;

        // ダイスタブの更新
        for (int i = 0; i < _diceTabButtons.Count; i++)
        {
            if (i < diceList.Count)
            {
                var dice = diceList[i];
                bool isSelected = (i == _selectedDiceIndex);
                //string isCurrent = (i == _selectedDiceIndex) ? "▶" : "";
                //string typeName = GameMasterData.GetDiceName(dice.Type);
                _diceTabTexts[i].text = $"ダイス {i + 1}";

                if (_modalDiceTabIcons != null && i < _modalDiceTabIcons.Count && _modalDiceTabIcons[i] != null)
                    _modalDiceTabIcons[i].sprite = GameDataManager.Instance.GetDiceIcon(dice.Type);

                // 選択中のタブを黄色に
                _diceTabButtons[i].image.color = isSelected ? Color.yellow : Color.white;
            }
        }

        // 6面の表示
        var currentDice = diceList[_selectedDiceIndex];
        for (int i = 0; i < _faceButtons.Count; i++)
        {
            int faceVal = i + 1;
            SealType seal = currentDice.GetSealOnFace(faceVal);
            bool isFaceSelected = (_currentMode == ShopModalMode.ApplyPackSeal && _selectedFaceValue == faceVal);

            //string sealText = (seal != SealType.None) ? $"<size=30><{GameMasterData.GetSealName(seal)}></size>" : "[空き]";
            // シールモードで選択中の面をハイライト
            //string selectedMark = (_currentMode == ShopModalMode.ApplyPackSeal && _selectedFaceValue == faceVal) ?"\n<color=yellow>【選択中】</color>" : "";

            _faceTexts[i].text = $"{faceVal}";

            // シール画像を表示
            if (_modalFaceSealIcons != null && i < _modalFaceSealIcons.Count && _modalFaceSealIcons[i] != null)
            {
                if (seal != SealType.None)
                {
                    _modalFaceSealIcons[i].sprite = GameDataManager.Instance.GetSealIcon(seal);
                    _modalFaceSealIcons[i].gameObject.SetActive(true);
                }
                else
                {
                    _modalFaceSealIcons[i].gameObject.SetActive(false);
                }
            }


            // ダイス購入時は面クリック不可、シール購入時はクリック可、選択時は黄色に
            _faceButtons[i].interactable = (_currentMode == ShopModalMode.ApplyPackSeal);
            _faceButtons[i].image.color = isFaceSelected ? Color.yellow : Color.white;
        }

        // 決定ボタンの活性化
        if (_currentMode == ShopModalMode.BuyDice)
        {
            // ダイス購入時：ダイススロットを選んでいれば活性化
            _confirmButton.interactable = true;
        }
        else if (_currentMode == ShopModalMode.ApplyPackSeal)
        {
            // シール購入時：貼る面を選択すると活性化
            _confirmButton.interactable = (_selectedFaceValue >= 1 && _selectedFaceValue <= 6);
        }

    }

    // 決定ボタンが押されたとき
    private void OnConfirmClicked()
    {
        if (_currentMode == ShopModalMode.BuyDice)
        {
            if (_shopManager.TryBuyDice(_pendingDiceType, _selectedDiceIndex))
            {
                // ショップ購入音
                if (SoundManager.Instance != null) SoundManager.Instance.PlaySE(SeType.ShopBuy);

                CloseModal();
            }
        }
        else if (_currentMode == ShopModalMode.ApplyPackSeal)
        {
            // 現在のシールを張り付け
            SealType seal = _currentPack.Seals[_packSealStepIndex];
            _shopManager.ApplySeal(seal, _selectedDiceIndex, _selectedFaceValue);

            _packSealStepIndex++;

            if (_packSealStepIndex < _currentPack.Seals.Count)
            {
                // シール貼り付け音
                if (SoundManager.Instance != null) SoundManager.Instance.PlaySE(SeType.SealAttach);

                // まだ貼り付けできるシールが残っているなら次のシール貼り付けへ
                SetupPackSealStep();
            }
            else
            {
                // 3枚すべて貼り付けたらコインを消費
                int price = _shopManager.GetPackPrice(_currentPack);
                _shopManager.SpendPackCoins(price);

                // ショップ購入音
                if (SoundManager.Instance != null) SoundManager.Instance.PlaySE(SeType.ShopBuy);

                CloseModal();
            }
        }
    }

    private void CloseModal()
    {
        _currentMode = ShopModalMode.None;
        _currentPack = null;
        _packSealStepIndex = 0;
        _selectedFaceValue = -1;

        if (_customizeModalPanel != null) _customizeModalPanel.SetActive(false);

        UpdateShopUI();
    }

    // 店を出て次のステージへ進む
    private void OnLeaveShopClicked()
    {
        _shopPanel.SetActive(false);

        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.CurrentStageIndex++;
            SceneManager.LoadScene("Scene_Map");
        }
    }
}
