using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class DraggableSealCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    // ===== フィールド =====
    private SealType _sealType;
    private int _slotIndex;
    private RewardUIManager _manager;
    private GameObject _dragGhost;
    private Canvas _canvas;
    private CanvasGroup _canvasGroup;

    // ===== プロパティ =====

    // ===== Unityメッセージ =====
    private void Awake()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
    }

    // ===== メソッド =====
    public void Setup(SealType seal, int slotIndex, RewardUIManager manager, Canvas canvas)
    {
        _sealType = seal;
        _slotIndex = slotIndex;
        _manager = manager;
        _canvas = canvas;
        if (_canvasGroup != null) _canvasGroup.alpha = 1.0f;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (_manager == null || _manager.RemainingPicks <= 0) return;

        // ドラッグ開始（元のカードを透明化）
        if (_canvasGroup != null) _canvasGroup.alpha = 0f;

        // ドラッグ追従用のゴーストを生成
        _dragGhost = new GameObject("SealDragGhost");
        _dragGhost.transform.SetParent(_canvas.transform, false);
        _dragGhost.transform.SetAsLastSibling();

        // ゴーストにcanvasをつけて最前面に移動
        var ghostCanvas = _dragGhost.AddComponent<Canvas>();
        ghostCanvas.overrideSorting = true;
        ghostCanvas.sortingOrder = 150;

        var img = _dragGhost.AddComponent<Image>();
        img.sprite = GameDataManager.Instance != null ? GameDataManager.Instance.GetSealIcon(_sealType) : null;
        img.raycastTarget = false;
        img.color = new Color(1f, 1f, 1f, 0.85f);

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

        if (_manager == null || _manager.RemainingPicks <= 0 || _sealType == SealType.None)
        {
            if (_canvasGroup != null) _canvasGroup.alpha = 1f;
            return;
        }

        // ドロップ先のオブジェクトを判定
        bool dropSuccess = false;
        var hovered = eventData.pointerCurrentRaycast.gameObject;
        if (hovered != null)
        {
            // ドロップされたオブジェクトからダイス面番号を取得
            int faceValue = _manager.GetFaceValueFromObject(hovered);
            if (faceValue >= 1 && faceValue <= 6)
                dropSuccess = _manager.OnSealDroppedOnFace(_sealType, _slotIndex, faceValue);
        }

        // 貼り付け失敗時は元画像を再表示
        if (!dropSuccess && _canvasGroup != null) _canvasGroup.alpha = 1f;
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
