using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class DiceTooltipUI : MonoBehaviour
{
    public static DiceTooltipUI Instance { get; private set; }

    // ===== フィールド =====
    [Header("参照")]
    [SerializeField] private GameObject _tooltipPanel;      // パネル
    [SerializeField] private RectTransform _tooltipRect;    // パネルのRecttransform
    [SerializeField] private TextMeshProUGUI _titleText;    // ダイス名・種類・出目
    [SerializeField] private TextMeshProUGUI _sealListText; // シール一覧

    [Header("位置オフセット")]
    [SerializeField] private Vector2 _offset = new Vector2(25f, -25f);  // カーソルからのずれ

    private bool _isShowing = false;

    // ===== Unityメッセージ =====
    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (_tooltipPanel != null && _tooltipRect == null)
        {
            _tooltipRect = _tooltipPanel.GetComponent<RectTransform>();
        }

        Hide();
    }

    private void Update()
    {
        if (!_isShowing || _tooltipPanel == null) return;

        // マウス座標を取得して追従させる
        var mouse = Mouse.current;
        if (mouse != null)
        {
            Vector2 mousePos = mouse.position.ReadValue();
            _tooltipRect.position = mousePos + _offset;
        }
    }

    // ===== メソッド =====
    // パネルを表示する
    public void Show(Dice dice, int diceIndex)
    {
        if (dice == null || _tooltipPanel == null) return;

        // タイトル行
        string typeName = GameMasterData.GetDiceName(dice.Type);
        _titleText.text = $"{typeName} [出目：{dice.Value}]";

        // シール一覧を2行で表示
        string line1 = $"{FormatFaceSeal(dice, 1)}  {FormatFaceSeal(dice, 2)}  {FormatFaceSeal(dice, 3)}";
        string line2 = $"{FormatFaceSeal(dice, 4)}  {FormatFaceSeal(dice, 5)}  {FormatFaceSeal(dice, 6)}";

        _sealListText.text = $"{line1}\n{line2}";

        _tooltipPanel.SetActive(true);
        _isShowing = true;
    }

    // パネルを非表示にする
    public void Hide()
    {
        if (_tooltipPanel != null) _tooltipPanel.SetActive(false);
        _isShowing = false;
    }

    // シール表示
    private string FormatFaceSeal(Dice dice, int faceValue)
    {
        SealType seal = dice.GetSealOnFace(faceValue);
        if (seal != SealType.None)
        {
            return $"{faceValue}:{GameMasterData.GetSealName(seal)}";
        }
        return $"{faceValue}:[空き]";
    }
}
