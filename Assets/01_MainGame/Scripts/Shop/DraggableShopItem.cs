using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Unity.VisualScripting;

[RequireComponent(typeof(CanvasGroup))]
public class DraggableShopItem : MonoBehaviour, IBeginDragHandler, IEndDragHandler, IDragHandler
{
    public enum ShopDragType { Seal, Dice }

    // ===== フィールド =====
    private ShopDragType _dragType;
    private SealType _sealType;
    private DiceType _diceType;
    private int _slotIndex;
    private ShopUIManager _manager;
    private GameObject _dragGhost;
    private Canvas _canvas;
    private CanvasGroup _canvasGroup;

    // ===== Unityメッセージ =====
    private void Awake()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
    }

    // ===== メソッド =====
    public void SetupSeal(SealType seal, int slotIndex, ShopUIManager manager, Canvas canvas)
    {
        _dragType = ShopDragType.Seal;
        _sealType = seal;
        _slotIndex = slotIndex;
        _manager = manager;
        _canvas = canvas;
        if (_canvasGroup != null) _canvasGroup.alpha = 1.0f;
    }

    public void SetupDice(DiceType dice, ShopUIManager manager, Canvas canvas)
    {
        _dragType = ShopDragType.Dice;
        _diceType = dice;
        _manager = manager;
        _canvas = canvas;
        if (_canvasGroup != null) _canvasGroup.alpha = 1.0f;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (_manager == null) return;

        if (_canvasGroup != null) _canvasGroup.alpha = 0f;

        _dragGhost = new GameObject("ShopDragGhost");
        _dragGhost.transform.SetParent(_canvas.transform, false);
        _dragGhost.transform.SetAsLastSibling();

        // ゴーストにcanvasをつけて最前面に移動
        var ghostCanvas = _dragGhost.AddComponent<Canvas>();
        ghostCanvas.overrideSorting = true;
        ghostCanvas.sortingOrder = 150;

        var img = _dragGhost.AddComponent<Image>();
        img.raycastTarget = false;
        img.color = new Color(1f, 1f, 1f, 0.85f);

        if (_dragType == ShopDragType.Seal)
            img.sprite = (GameDataManager.Instance != null) ? GameDataManager.Instance.GetSealIcon(_sealType) : null;
        else
            img.sprite = (GameDataManager.Instance != null) ? GameDataManager.Instance.GetDiceIcon(_diceType) : null;

        var rect = _dragGhost.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(200f, 200f);

        UpdateGhostPos(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_dragGhost != null) UpdateGhostPos(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (_dragGhost != null) Destroy(_dragGhost);

        bool success = false;
        var hovered = eventData.pointerCurrentRaycast.gameObject;

        if (hovered != null && _manager != null)
        {
            if (_dragType == ShopDragType.Seal)
            {
                int faceValue = _manager.GetFaceValueFromObject(hovered);
                if (faceValue >= 1 && faceValue <= 6)
                    success = _manager.OnSealDroppedOnFace(_sealType, _slotIndex, faceValue);
            }
            else if (_dragType == ShopDragType.Dice)
            {
                int diceTabIdx = _manager.GetDiceIndexFromObject(hovered);
                if (diceTabIdx >= 0)
                    success = _manager.OnDiceDroppedOnTab(_diceType, diceTabIdx);
            }
        }

        if (!success && _canvasGroup != null)
            _canvasGroup.alpha = 1.0f;
    }

    private void UpdateGhostPos(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvas.transform as RectTransform,
            eventData.position,
            _canvas.worldCamera,
            out Vector2 localPoint);

        _dragGhost.transform.localPosition = localPoint;
    }
}
