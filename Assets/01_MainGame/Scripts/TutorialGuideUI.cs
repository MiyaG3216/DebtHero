using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.ShaderKeywordFilter;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.GraphicsBuffer;

public class TutorialGuideUI : MonoBehaviour
{
    // ===== フィールド =====
    [Header("暗転マスク＆誘導枠")]
    [SerializeField] private GameObject _overlayDarkPanel;
    [SerializeField] private RectTransform _guideMessageBubble;
    [SerializeField] private TextMeshProUGUI _guideMessageText;
    [SerializeField] private Button _bubbleOKButton;

    [Header("指アイコン")]
    [SerializeField] private RectTransform _fingerIconRect;
    [SerializeField] private Canvas _mainCanvas;

    private Coroutine _fingerAnimationCoroutine;
    private List<Canvas> _managedCanvases = new List<Canvas>();
    private List<GraphicRaycaster> _managedRayCasters = new List<GraphicRaycaster>();
    private Action _onOkClickedCallback;

    // ===== Unityメッセージ =====
    private void Awake()
    {
        if (_mainCanvas == null) _mainCanvas = GetComponentInChildren<Canvas>();
        if (_bubbleOKButton != null) _bubbleOKButton.onClick.AddListener(OnOkButtonClicked);
        HideAll();
    }

    // ===== メソッド =====

    // 全て非表示にしてハイライトをリセット
    public void HideAll()
    {
        if (_fingerAnimationCoroutine != null) StopCoroutine(_fingerAnimationCoroutine);
        if (_fingerIconRect != null) _fingerIconRect.gameObject.SetActive(false);
        if (_overlayDarkPanel != null) _overlayDarkPanel.gameObject.SetActive(false);
        if (_guideMessageBubble != null) _guideMessageBubble.gameObject.SetActive(false);
        if (_bubbleOKButton != null) _bubbleOKButton.gameObject.SetActive(false);

        // ハイライトしていたオブジェクトのソートを元に戻す
        ClearHighLight();

        _onOkClickedCallback = null;
    }

    // 指定ターゲット以外を暗転
    public void HighLightTargets(params GameObject[] targets)
    {
        ClearHighLight();

        if (_overlayDarkPanel != null)
        {
            _overlayDarkPanel.SetActive(true);

            var darkRect = _overlayDarkPanel.GetComponent<RectTransform>();
            if (darkRect != null)
            {
                darkRect.anchoredPosition = Vector2.zero;
                darkRect.localScale = Vector3.one;
            }
        }

        if (targets == null) return;

        foreach (var obj in targets)
        {
            if (obj == null) continue;

            // 一時的にCanvasを追加して黒マスクの手前に描画
            if (!obj.TryGetComponent<Canvas>(out var canvas))
            {
                try
                {
                    canvas = obj.AddComponent<Canvas>();
                    _managedCanvases.Add(canvas);
                }
                catch (System.Exception)
                {
                    continue;
                }
            }

            if (canvas != null)
            {
                canvas.overrideSorting = true;
                // 親のcanvasより手前に設定
                int baseOrder = (_mainCanvas != null) ? _mainCanvas.sortingOrder : 0;
                canvas.sortingOrder = baseOrder + 30;
            }

            // クリック/ドラッグ判定を黒マスクより優先
            if (!obj.TryGetComponent<GraphicRaycaster>(out var raycaster))
            {
                try
                {
                    raycaster = obj.AddComponent<GraphicRaycaster>();
                    _managedRayCasters.Add(raycaster);
                }
                catch (System.Exception) { }
            }
        }
    }

    // ハイライトを削除
    public void ClearHighLight()
    {
        // レイキャスターの削除
        for (int i = 0; i < _managedRayCasters.Count; i++)
        {
            if (_managedRayCasters[i] != null)
                DestroyImmediate(_managedRayCasters[i]);
        }
        _managedRayCasters.Clear();

        // Canvasの削除
        for (int i = 0; i < _managedCanvases.Count; i++)
        {
            if (_managedCanvases[i] != null)
            {
                _managedCanvases[i].overrideSorting = false;
                DestroyImmediate(_managedCanvases[i]);
            }
        }
        _managedCanvases.Clear();
    }

    // 誘導文を表示
    public void ShowMessage(string message,
                            Vector2 anchoredPosition = default,
                            bool showOkButton = false,
                            Action onOkClicked = null)
    {
        _onOkClickedCallback = onOkClicked;

        if (_guideMessageBubble != null)
        {
            if (anchoredPosition != Vector2.zero)
                _guideMessageBubble.anchoredPosition = anchoredPosition;

            if (_guideMessageText != null) _guideMessageText.text = message;

            if (_bubbleOKButton != null)
                _bubbleOKButton.gameObject.SetActive(showOkButton);

            _guideMessageBubble.gameObject.SetActive(true);
            _guideMessageBubble.transform.SetAsLastSibling();
        }
    }

    private void OnOkButtonClicked()
    {
        var callback = _onOkClickedCallback;
        _onOkClickedCallback = null;
        callback?.Invoke();
    }

    // 単一のターゲットを連続タップするアニメーション
    public void PlayTapAnimation(RectTransform target)
    {
        if (_fingerAnimationCoroutine != null) StopCoroutine(_fingerAnimationCoroutine);
        if (_fingerIconRect == null || target == null) return;

        EusureFingerOnTop();
        _fingerAnimationCoroutine = StartCoroutine(TapFingerRoutine(target));
    }

    public void PlayTapAnimationOn3D(Transform target3D, Vector3 worldOffset)
    {
        if (_fingerAnimationCoroutine != null) StopCoroutine(_fingerAnimationCoroutine);
        if (_fingerIconRect == null || target3D == null) return;

        EusureFingerOnTop();
        _fingerAnimationCoroutine = StartCoroutine(TapFinger3DRoutine(target3D, worldOffset));
    }

    private void EusureFingerOnTop()
    {
        _fingerIconRect.gameObject.SetActive(true);

        // 指アイコンに専用canvasをつけて最前面に固定
        if (!_fingerIconRect.TryGetComponent<Canvas>(out var fingerCanvas))
            fingerCanvas = _fingerIconRect.gameObject.AddComponent<Canvas>();

        fingerCanvas.overrideSorting = true;
        fingerCanvas.sortingOrder = 200;
        _fingerIconRect.SetAsLastSibling();
    }

    // 単一のターゲットを連続タップするアニメーション
    private IEnumerator TapFingerRoutine(RectTransform target)
    {
        while (true)
        {
            Vector3 targetP = target.position;
            _fingerIconRect.position = new Vector3(targetP.x, targetP.y, 0f);

            // タップ
            float t = 0f;
            while (t < 0.2f)
            {
                t += Time.deltaTime;
                _fingerIconRect.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.8f, t / 0.2f);
                yield return null;
            }

            t = 0f;
            while (t < 0.2f)
            {
                t += Time.deltaTime;
                _fingerIconRect.localScale = Vector3.Lerp(Vector3.one * 0.8f, Vector3.one, t / 0.2f);
                yield return null;
            }

            yield return new WaitForSeconds(0.4f);
        }
    }

    private IEnumerator TapFinger3DRoutine(Transform target3D, Vector3 worldOffset)
    {
        Camera cam = Camera.main;
        while (true)
        {
            if (cam != null && target3D != null)
            {
                // 3D座標をUIの画面座標に変換
                Vector3 screenPos = cam.WorldToScreenPoint(target3D.position + worldOffset);
                _fingerIconRect.position = screenPos;
            }

            // タップアニメ（時間停止中も動作）
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                _fingerIconRect.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.75f, t / 0.25f);
                yield return null;
            }
            t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                _fingerIconRect.localScale = Vector3.Lerp(Vector3.one * 0.75f, Vector3.one, t / 0.25f);
                yield return null;
            }

            // 待機
            yield return new WaitForSecondsRealtime(0.35f);
        }
    }

    // 指アイコンタップ→ドラッグ移動するアニメーション
    public void PlayDragAnimetion(RectTransform fromTarget, RectTransform toTarget)
    {
        if (_fingerAnimationCoroutine != null) StopCoroutine(_fingerAnimationCoroutine);
        if (_fingerIconRect == null || fromTarget == null || toTarget == null) return;

        _fingerIconRect.gameObject.SetActive(true);

        if (!_fingerIconRect.TryGetComponent<Canvas>(out var canvas))
            canvas = _fingerIconRect.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 100;

        _fingerIconRect.SetAsLastSibling();
        _fingerAnimationCoroutine = StartCoroutine(DragFingerRoutine(fromTarget, toTarget));
    }

    // 指アイコンタップ→ドラッグ移動するアニメーション
    private IEnumerator DragFingerRoutine(RectTransform fromTarget, RectTransform toTarget)
    {
        while (true)
        {
            Vector3 fromPos = fromTarget.position;
            Vector3 toPos = toTarget.position;

            Vector3 startPos = new Vector3(fromPos.x + 40f, fromPos.y - 40f, 0f);
            Vector3 endPos = new Vector3(toPos.x, toPos.y, 0f);

            _fingerIconRect.position = startPos;
            _fingerIconRect.localScale = Vector3.one;

            // タップ
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.deltaTime;
                _fingerIconRect.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.8f, t / 0.25f);
                yield return null;
            }

            // ドラッグ移動
            t = 0f;
            float dragDuration = 0.8f;
            while (t < dragDuration)
            {
                t += Time.deltaTime;
                float smoothT = Mathf.SmoothStep(0f, 1f, t / dragDuration);
                Vector3 currentP = Vector3.Lerp(startPos, endPos, smoothT);
                currentP.z = 0f;
                _fingerIconRect.position = currentP;
                yield return null;
            }

            // もとにもどる
            _fingerIconRect.localScale = Vector3.one;
            yield return new WaitForSeconds(0.5f);
        }
    }
}
