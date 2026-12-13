using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// マウスホイールとスクロールバー操作のみを許可し、画面ドラッグを無効化
public class NoDragScrollRect : ScrollRect
{
    // ===== フィールド =====
    [Header("ホイール調整")]
    [SerializeField, Range(60f, 100f)] private float _wheelScrollStep = 75f;
    [SerializeField] private float _smoothSpeed = 16f;

    private float _targetNormalizedPos = 1f;
    private bool _isInitialized = false;

    // ===== Unityメッセージ =====
    protected override void Awake()
    {
        base.Awake();

        movementType = MovementType.Clamped;
        inertia = false;
    }

    protected override void Start()
    {
        base.Start();

        _targetNormalizedPos = verticalNormalizedPosition;
        _isInitialized = true;
    }

    public override void OnBeginDrag(PointerEventData eventData) { }

    public override void OnDrag(PointerEventData eventData) { }

    public override void OnEndDrag(PointerEventData eventData) { }

    public override void OnScroll(PointerEventData data)
    {
        if (!IsActive() || !vertical || content == null || viewport == null) return;

        // スクロール可能な高さ
        float scrollableHeight = content.rect.height - viewport.rect.height;
        if (scrollableHeight <= 0.01f) return;

        // InputSystemの異常値を正規化
        float direction = Mathf.Sign(data.scrollDelta.y);

        // 1ノッチ当たりの移動比率
        float stepRatio = _wheelScrollStep / scrollableHeight;

        // 目標位置を最下部と最上部の範囲で計算
        _targetNormalizedPos = Mathf.Clamp01(_targetNormalizedPos + (direction * stepRatio));
    }

    protected virtual void Update()
    {
        if (!_isInitialized) return;

        // 目標位置へ向かって滑らかに移動
        if (Mathf.Abs(verticalNormalizedPosition - _targetNormalizedPos) > 0.0001f)
        {
            verticalNormalizedPosition = Mathf.Lerp(verticalNormalizedPosition, _targetNormalizedPos, Time.deltaTime * _smoothSpeed);
        }
        else
        {
            verticalNormalizedPosition = _targetNormalizedPos;
        }
    }

    // ===== メソッド =====
    public void RestToTop()
    {
        verticalNormalizedPosition = 1f;
        _targetNormalizedPos = 1f;
    }
}
