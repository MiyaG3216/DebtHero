using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class ShopUIManager : MonoBehaviour
{
    private enum ShopCategory { None, Dice, Seal, Inventory }

    // ===== フィールド =====
    [Header("参照")]
    [SerializeField] private ShopManager _shopManager;
    [SerializeField] private Canvas _mainCanvas;

    [Header("背景画像")]
    [SerializeField] private Image _shopBackgroundImage;
    [SerializeField] private Sprite _shopBg1;
    [SerializeField] private Sprite _shopBg2;

    [Header("画面上部")]
    [SerializeField] private TextMeshProUGUI _shopTitleText;
    [SerializeField] private TextMeshProUGUI _coinsText;

    [Header("画面左部")]
    [SerializeField] private Button _tabDiceButton;
    [SerializeField] private Button _tabSealButton;
    [SerializeField] private Button _tabInventoryButton;

    [Header("画面中央")]
    [SerializeField] private NoDragScrollRect _shopScrollRect;
    [SerializeField] private GameObject _goodsScrollGroup;
    [SerializeField] private GameObject _diceListContent;
    [SerializeField] private GameObject _sealPackListContent;

    [Header("ダイス商品")]
    [SerializeField] private List<Button> _diceItemButtons;
    [SerializeField] private List<TextMeshProUGUI> _diceItemtexts;
    [SerializeField] private List<Image> _diceItemIcons;

    [Header("シール商品")]
    [SerializeField] private List<Button> _packItemButtons;
    [SerializeField] private List<TextMeshProUGUI> _packItemtexts;
    [SerializeField] private List<Image> _packItemIcons;

    [Header("ダイス、シール確認")]
    [SerializeField] private GameObject _inventoryGroup;
    [SerializeField] private Button[] _invenDiceTabs = new Button[5];
    [SerializeField] private Image[] _invenDiceTabIcons = new Image[5];
    [SerializeField] private TextMeshProUGUI[] _invenDiceTabTexts = new TextMeshProUGUI[5];
    [SerializeField] private Image[] _invenFaceSealIcons = new Image[5];
    [SerializeField] private TextMeshProUGUI[] _invenFaceTexts = new TextMeshProUGUI[5];

    [Header("画面右部")]
    [SerializeField] private Button _clerkButton;
    [SerializeField] private RectTransform _clerkRect;
    [SerializeField] private Vector2 _clerkRestPos = new Vector2(450f, 0f);
    [SerializeField] private Vector2 _clerkCenterPos = new Vector2(0f, 0f);
    [SerializeField] private GameObject _rumorSpeechBubble;
    [SerializeField] private TextMeshProUGUI _rumorText;
    [SerializeField] private float _moveDuration = 0.4f;
    [SerializeField] private float _typerwiteSpeed = 0.04f;
    [SerializeField] private Button _leaveShopButton;

    [Header("カスタマイズモーダル")]
    [SerializeField] private GameObject _customizeModalPanel;
    [SerializeField] private TextMeshProUGUI _modalHeaderTitle;
    [SerializeField] private TextMeshProUGUI _modalInstructionText;
    [SerializeField] private Button _modalBackButton;

    [Header("モーダル上部")]
    [SerializeField] private List<Button> _modalItemSlots;
    [SerializeField] private List<Image> _modalItemIcons;
    [SerializeField] private List<TextMeshProUGUI> _modalItemTexts;

    [Header("モーダル中央部")]
    [SerializeField] private List<Button> _diceTabButtons;
    [SerializeField] private List<TextMeshProUGUI> _diceTabTexts;
    [SerializeField] private List<Image> _diceTabIcons;

    [Header("モーダル下部")]
    [SerializeField] private List<Button> _faceButtons;
    [SerializeField] private List<TextMeshProUGUI> _faceTexts;
    [SerializeField] private List<Image> _faceSealIcons;

    [Header("警告ダイアログ")]
    [SerializeField] private GameObject _warningDialogPanel;
    [SerializeField] private TextMeshProUGUI _warningDialogText;
    [SerializeField] private Button _warningConfirmButton;
    [SerializeField] private Button _warningCancelButton;

    // 内部状態
    private ShopCategory _currentCategory = ShopCategory.Dice;
    private int _selectDiceIndex = 0;
    private string _currentBossHint = "";

    // モーダル用データ
    private bool _isDiceMode = false;
    private DiceType _buyingDiceType;
    private List<SealType> _currentPackSeals = new List<SealType>();
    private int _remainingPackSeals = 0;
    private int _pendingPackPrice = 0;
    private int _selectedInvenDiceIndex = 0;

    private Coroutine _clerkMoveCoroutine;
    private Coroutine _typewriteCoroutine;

    // ===== Unityメッセージ =====
    private void Start()
    {
        if (_mainCanvas == null) _mainCanvas = GetComponent<Canvas>();

        // カテゴリタブ
        _tabDiceButton.onClick.AddListener(() => SwitchCategory(ShopCategory.Dice));
        _tabSealButton.onClick.AddListener(() => SwitchCategory(ShopCategory.Seal));
        _tabInventoryButton.onClick.AddListener(() => SwitchCategory(ShopCategory.Inventory));

        // 店員ボタンクリック
        if (_clerkButton) _clerkButton.onClick.AddListener(OnClerkClicked);

        // 所持ダイスタブ
        for (int i = 0; i < _invenDiceTabs.Length; i++)
        {
            int index = i;
            _invenDiceTabs[i].onClick.AddListener(() => OnInvenDiceTabClicked(index));
        }

        // 退店ボタン
        _leaveShopButton.onClick.AddListener(OnLeaveShopClicked);

        // ダイス商品クリック
        DiceType[] diceTypes = { DiceType.Odd, DiceType.Even, DiceType.HighRoller, DiceType.LowRoller, DiceType.Straight };
        for (int i = 0; i < _diceItemButtons.Count && i < diceTypes.Length; i++)
        {
            DiceType type = diceTypes[i];
            _diceItemButtons[i].onClick.AddListener(() => OpenDiceBuyModal(type));
        }

        // パック商品クリック
        for (int i = 0; i < _packItemButtons.Count; i++)
        {
            int index = i;
            _packItemButtons[i].onClick.AddListener(() => OpenPackBuyModal(index));
        }

        // モーダル内ダイスタブ
        for (int i = 0; i < _diceTabButtons.Count; i++)
        {
            int index = i;
            _diceTabButtons[i].onClick.AddListener(() => OnModalDiceTabClicked(index));
        }

        // モーダル内戻るボタン
        _modalBackButton.onClick.AddListener(OnModalBackClicked);

        // 警告ダイアログ
        if (_warningDialogPanel != null) _warningDialogPanel.SetActive(false);
        if (_warningConfirmButton != null) _warningConfirmButton.onClick.AddListener(CloseModalDirectly);
        if (_warningCancelButton != null) _warningCancelButton.onClick.AddListener(() => _warningDialogPanel.SetActive(false));

        if (_customizeModalPanel != null) _customizeModalPanel.SetActive(false);
        if (_rumorSpeechBubble != null) _rumorSpeechBubble.SetActive(false);

        SwitchCategory(ShopCategory.Dice);
    }

    // ===== メソッド =====

    // ショップ画面の初期化・オープン
    public void OpenShopUI(string hint, int visitCount)
    {
        _currentBossHint = hint;

        if (_shopTitleText != null)
            _shopTitleText.text = (visitCount == 0) ? "【バー】" : "【高級バー】";

        // 初期はダイスカテゴリを表示
        SwitchCategory(ShopCategory.Dice);
    }

    // 所持コインと商品ラインナップの表示変更
    public void UpdateShopUI()
    {
        int coins = (GameDataManager.Instance != null) ? GameDataManager.Instance.Coins : 0;
        if (_coinsText != null) _coinsText.text = $"所持金 : {coins} C";

        if (_shopManager == null) return;

        // ダイス商品ボタンの更新
        DiceType[] diceTypes = { DiceType.Odd, DiceType.Even, DiceType.HighRoller, DiceType.LowRoller, DiceType.Straight };
        for (int i = 0; i < _diceItemButtons.Count && i < diceTypes.Length; i++)
        {
            DiceType type = diceTypes[i];
            int price = _shopManager.GetDicePrice(type);
            string name = GameMasterData.GetDiceName(type);
            string desc = GameMasterData.GetDiceDescription(type);

            if (_diceItemtexts != null && i < _diceItemtexts.Count && _diceItemtexts[i] != null)
                _diceItemtexts[i].text = $"{name} ({price}C)\n{desc}";

            if (_diceItemIcons != null && i < _diceItemIcons.Count && _diceItemIcons[i] != null)
                _diceItemIcons[i].sprite = GameDataManager.Instance.GetDiceIcon(type);

            _diceItemButtons[i].interactable = (coins >= price);
        }

        for (int i = 0; i < _packItemButtons.Count; i++)
        {
            if (i < _shopManager.SealPacks.Count)
            {
                _packItemButtons[i].gameObject.SetActive(true);
                var pack = _shopManager.SealPacks[i];
                int price = _shopManager.GetPackPrice(pack);

                if (_packItemtexts != null && i < _packItemtexts.Count && _packItemtexts[i] != null)
                    _packItemtexts[i].text = $"{pack.PackName} ({price}C)\n{pack.Description}";

                _packItemButtons[i].interactable = (coins >= price);
            }
            else
            {
                _packItemButtons[i].gameObject.SetActive(false);
            }
        }
    }

    private void OnLeaveShopClicked()
    {
        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.CurrentStageIndex++;
            SceneManager.LoadScene("Scene_Map");
        }
    }

    // カテゴリタブ切り替え
    private void SwitchCategory(ShopCategory category)
    {
        _currentCategory = category;

        // タブボタンのハイライト
        SetTabButtonColor(_tabDiceButton, category == ShopCategory.Dice);
        SetTabButtonColor(_tabSealButton, category == ShopCategory.Seal);
        SetTabButtonColor(_tabInventoryButton, category == ShopCategory.Inventory);

        // うわさ話中は店員を元の位置に戻す
        ResetClerkToRest();

        if (category == ShopCategory.Dice)
        {
            if (_inventoryGroup != null) _inventoryGroup.SetActive(false);
            _goodsScrollGroup.SetActive(true);
            _diceListContent.SetActive(true);
            _sealPackListContent.SetActive(false);

            if (_shopScrollRect != null) _shopScrollRect.vertical = true;
            UpdateShopUI();
        }
        else if (category == ShopCategory.Seal)
        {
            if (_inventoryGroup != null) _inventoryGroup.SetActive(false);
            _goodsScrollGroup.SetActive(true);
            _diceListContent.SetActive(false);
            _sealPackListContent.SetActive(true);

            if (_shopScrollRect != null) _shopScrollRect.vertical = true;
            UpdateShopUI();
        }
        else if (category == ShopCategory.Inventory)
        {
            _goodsScrollGroup.SetActive(false);
            if (_inventoryGroup != null) _inventoryGroup.SetActive(true);

            if (_shopScrollRect != null) _shopScrollRect.vertical = false;
            UpdateInventoryUI();
        }
    }

    // 店員画像クリック時
    private void OnClerkClicked()
    {
        // 左側タブを全て非選択に
        _currentCategory = ShopCategory.None;
        SetTabButtonColor(_tabDiceButton, false);
        SetTabButtonColor(_tabSealButton, false);
        SetTabButtonColor(_tabInventoryButton, false);

        // 商品枠を非表示にして店員ボタンをロック
        _goodsScrollGroup.SetActive(false);
        if (_inventoryGroup != null) _inventoryGroup.SetActive(false);
        if (_shopScrollRect != null) _shopScrollRect.vertical = false;
        if (_clerkButton != null) _clerkButton.interactable = false;

        MoveClerkToCenterAndTellRumor();
    }

    // 店員の移動とうわさ話
    private void MoveClerkToCenterAndTellRumor()
    {
        if (_clerkMoveCoroutine != null) StopCoroutine(_clerkMoveCoroutine);
        if (_typewriteCoroutine != null) StopCoroutine(_typewriteCoroutine);

        _clerkMoveCoroutine = StartCoroutine(MoveClerkAndTypewriteRoutine());
    }

    // 店員を中央に移動し1文字ずつテキスト表示
    private IEnumerator MoveClerkAndTypewriteRoutine()
    {
        if (_rumorSpeechBubble != null) _rumorSpeechBubble.SetActive(false);

        // 店員を移動
        float elapsed = 0f;
        Vector2 startPos = _clerkRect.anchoredPosition;

        while (elapsed < _moveDuration)
        {
            elapsed += Time.deltaTime;
            _clerkRect.anchoredPosition = Vector2.Lerp(startPos, _clerkCenterPos, Mathf.SmoothStep(0f, 1f, elapsed / _moveDuration));
            yield return null;
        }

        // 吹き出し出現
        if (_rumorSpeechBubble != null) _rumorSpeechBubble.SetActive(true);

        // うわさ話を1文字ずつ表示
        _rumorText.text = "";
        string rumorMessage = $"『{_currentBossHint}』";

        for (int i = 0; i < rumorMessage.Length; i++)
        {
            _rumorText.text = rumorMessage.Substring(0, i);
            yield return new WaitForSeconds(_typerwiteSpeed);
        }
    }

    // 店員を元の位置に戻す
    private void ResetClerkToRest()
    {
        if (_clerkMoveCoroutine != null) StopCoroutine(_clerkMoveCoroutine);
        if (_typewriteCoroutine != null) StopCoroutine(_typewriteCoroutine);

        if (_rumorSpeechBubble != null) _rumorSpeechBubble.SetActive(false);
        _clerkRect.anchoredPosition = _clerkRestPos;

        // 店員ボタン活性化
        if (_clerkButton != null) _clerkButton.interactable = true;
    }

    // ダイス購入モーダルをオープン
    private void OpenDiceBuyModal(DiceType type)
    {
        int price = _shopManager.GetDicePrice(type);
        if (GameDataManager.Instance != null && GameDataManager.Instance.Coins < price) return;

        _isDiceMode = true;
        _buyingDiceType = type;
        _selectDiceIndex = 0;

        _modalHeaderTitle.text = $"【ダイス入れ替え】{GameMasterData.GetDiceName(type)} ({price}C)";
        _modalInstructionText.text = "置き換えたいダイスのドラッグしてください。";

        SetupModalUI();
        _customizeModalPanel.SetActive(true);
    }

    // シールパック購入モーダルをオープン
    private void OpenPackBuyModal(int packIndex)
    {
        if (packIndex >= _shopManager.SealPacks.Count) return;
        var pack = _shopManager.SealPacks[packIndex];

        int price = _shopManager.GetPackPrice(pack);
        if (GameDataManager.Instance != null && GameDataManager.Instance.Coins < price) return;

        //パック購入＆コイン消費
        _pendingPackPrice = price;

        _isDiceMode = false;
        _currentPackSeals = new List<SealType>(pack.Seals);
        _remainingPackSeals = _currentPackSeals.Count;
        _selectDiceIndex = 0;

        _modalHeaderTitle.text = $"【シール貼り付け】{pack.PackName}";
        _modalInstructionText.text = $"シールを貼りたい面にドラッグしてください。残り{_remainingPackSeals}";

        SetupModalUI();
        _customizeModalPanel.SetActive(true);
    }

    // 所持品ダイスタブクリック時
    private void OnInvenDiceTabClicked(int index)
    {
        _selectedInvenDiceIndex = index;
        UpdateInventoryUI();
    }

    // 所持ダイス5個と選択中のダイス面を表示
    private void UpdateInventoryUI()
    {
        var diceList = (GameDataManager.Instance != null) ? GameDataManager.Instance.PlayerDiceList : null;
        if (diceList == null) return;

        // ダイスタブ
        for (int i = 0; i < _invenDiceTabs.Length; i++)
        {
            if (i < diceList.Count)
            {
                var d = diceList[i];
                bool isSelected = (i == _selectedInvenDiceIndex);
                _invenDiceTabTexts[i].text = $"ダイス {i + 1}";
                _invenDiceTabIcons[i].sprite = GameDataManager.Instance.GetDiceIcon(d.Type);
                _invenDiceTabs[i].image.color = isSelected ? Color.yellow : Color.white;
            }
        }

        // ダイス面
        if (_selectedInvenDiceIndex < diceList.Count)
        {
            var curDice = diceList[_selectedInvenDiceIndex];
            for (int i = 0; i < _invenFaceTexts.Length; i++)
            {
                int faceVal = i + 1;
                _invenFaceTexts[i].text = $"{faceVal}";

                SealType seal = curDice.GetSealOnFace(faceVal);
                bool hasSeal = (seal != SealType.None);
                _invenFaceSealIcons[i].gameObject.SetActive(hasSeal);
                if (hasSeal && GameDataManager.Instance != null)
                    _invenFaceSealIcons[i].sprite = GameDataManager.Instance.GetSealIcon(seal);
            }
        }
    }

    // 
    private void SetupModalUI()
    {
        // 1. 上段アイテム枠の設定
        for (int i = 0; i < _modalItemSlots.Count; i++)
        {
            if (_isDiceMode)
            {
                // ダイス購入：3枠目を表示
                if (i == 2)
                {
                    _modalItemSlots[i].gameObject.SetActive(true);
                    _modalItemTexts[i].text = GameMasterData.GetDiceName(_buyingDiceType);
                    _modalItemIcons[i].sprite = GameDataManager.Instance.GetDiceIcon(_buyingDiceType);

                    var drag = _modalItemSlots[i].GetComponent<DraggableShopItem>();
                    if (drag == null) drag = _modalItemSlots[i].gameObject.AddComponent<DraggableShopItem>();
                    drag.SetupDice(_buyingDiceType, this, _mainCanvas);
                }
                else
                {
                    _modalItemSlots[i].gameObject.SetActive(false);
                }
            }
            else
            {
                // シールパック購入
                if (i < _currentPackSeals.Count && _currentPackSeals[i] != SealType.None)
                {
                    SealType seal = _currentPackSeals[i];
                    _modalItemSlots[i].gameObject.SetActive(true);
                    _modalItemTexts[i].text = GameMasterData.GetSealName(seal);
                    _modalItemIcons[i].sprite = GameDataManager.Instance.GetSealIcon(seal);

                    var drag = _modalItemSlots[i].GetComponent<DraggableShopItem>();
                    if (drag == null) drag = _modalItemSlots[i].gameObject.AddComponent<DraggableShopItem>();
                    drag.SetupSeal(seal, i, this, _mainCanvas);
                }
                else
                {
                    _modalItemSlots[i].gameObject.SetActive(false);
                }
            }
        }

        // ダイスタブの設定
        var diceList = (GameDataManager.Instance != null) ? GameDataManager.Instance.PlayerDiceList : null;
        for (int i = 0; i < _diceTabButtons.Count; i++)
        {
            if (diceList != null && i < diceList.Count)
            {
                _diceTabTexts[i].text = $"ダイス {i + 1}";
                _diceTabIcons[i].sprite = GameDataManager.Instance.GetDiceIcon(diceList[i].Type);
                _diceTabButtons[i].image.color = (i == _selectDiceIndex) ? Color.yellow : Color.white;
            }
        }

        // ダイス面
        if (diceList != null && _selectDiceIndex < diceList.Count)
        {
            var curDice = diceList[_selectDiceIndex];
            for (int i = 0; i < _faceButtons.Count; i++)
            {
                int faceVal = i + 1;
                SealType sealOnFace = curDice.GetSealOnFace(faceVal);
                _faceTexts[i].text = $"{faceVal}";

                bool hasSeal = (sealOnFace != SealType.None);
                _faceSealIcons[i].gameObject.SetActive(hasSeal);
                if (hasSeal)
                    _faceSealIcons[i].sprite = GameDataManager.Instance.GetSealIcon(sealOnFace);
            }
        }
    }

    // シールが特定の面にドロップされたときの処理
    public bool OnSealDroppedOnFace(SealType seal, int slotIndex, int faceVal)
    {
        _shopManager.ApplySeal(seal, _selectDiceIndex, faceVal);

        // 非表示にして左詰め防止
        if (slotIndex >= 0 && slotIndex < _currentPackSeals.Count)
            _currentPackSeals[slotIndex] = SealType.None;
        _remainingPackSeals--;

        // シール貼り付け音
        if (SoundManager.Instance != null) SoundManager.Instance.PlaySE(SeType.SealAttach);

        // すべて貼り終えたら自動終了
        if (_remainingPackSeals <= 0)
        {
            CloseModalDirectly();
            return true;
        }

        _modalInstructionText.text = $"シールを張り付けたいダイス面にドラッグしてください。（残り : {_remainingPackSeals}枚）";
        SetupModalUI();
        return true; ;
    }

    // ダイスがダイスタブにドロップされたときの処理
    public bool OnDiceDroppedOnTab(DiceType newType, int diceTabIndex)
    {
        if (_shopManager.TryBuyDice(newType, diceTabIndex))
        {
            // 購入音
            if (SoundManager.Instance != null) SoundManager.Instance.PlaySE(SeType.ShopBuy);
            CloseModalDirectly();
            return true;
        }
        return false;
    }

    // ドロップ判定ヘルパー(シール)
    public int GetFaceValueFromObject(GameObject obj)
    {
        for (int i = 0; i < _faceButtons.Count; i++)
        {
            if (_faceButtons[i].gameObject == obj ||
                obj.transform.IsChildOf(_faceButtons[i].transform))
                return i + 1;
        }
        return -1;
    }

    // ドロップ判定ヘルパー(ダイス)
    public int GetDiceIndexFromObject(GameObject obj)
    {
        for (int i = 0; i < _diceTabButtons.Count; i++)
        {
            if (_diceTabButtons[i].gameObject == obj ||
                obj.transform.IsChildOf(_diceTabButtons[i].transform))
                return i;
        }
        return -1;
    }

    // ダイスタブクリック時処理
    private void OnModalDiceTabClicked(int index)
    {
        _selectDiceIndex = index;
        SetupModalUI();
    }

    // 戻るボタンクリック時処理
    private void OnModalBackClicked()
    {
        if (!_isDiceMode && _remainingPackSeals > 0)
        {
            if (_warningDialogPanel != null)
            {
                if (_warningDialogText != null)
                    _warningDialogText.text =
                        $"まだ貼り付けていないシールがあります。\n" +
                        $"（残り {_remainingPackSeals}枚）\n" +
                        $"終了しますか？";
                _warningDialogPanel.SetActive(true);
            }
        }
        else
        {
            CloseModalDirectly();
        }
    }

    // モーダルを閉じる
    private void CloseModalDirectly()
    {
        // パック購入を閉じる場合、コイン消費＆SE再生
        if (!_isDiceMode && _pendingPackPrice > 0)
        {
            _shopManager.SpendPackCoins(_pendingPackPrice);
            if (SoundManager.Instance != null) SoundManager.Instance.PlaySE(SeType.ShopBuy);
            _pendingPackPrice = 0;
        }

        if (_warningDialogPanel != null) { _warningDialogPanel.SetActive(false); }
        if (_customizeModalPanel != null) _customizeModalPanel.SetActive(false);
        UpdateShopUI();
    }

    // タブの色変更
    private void SetTabButtonColor(Button btn, bool isSelected)
    {
        if (btn == null) return;
        btn.image.color = isSelected ? Color.yellow : Color.white;
    }
}