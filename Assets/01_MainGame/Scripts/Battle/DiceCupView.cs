using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.ShaderKeywordFilter;

[RequireComponent(typeof(Rigidbody))]
public class DiceCupView : MonoBehaviour
{
    // ===== フィールド =====
    [Header("参照")]
    [SerializeField] private Rigidbody _rb;
    [SerializeField] private Collider _lidCollider; //フタのコライダ

    [Header("位置設定")]
    [SerializeField] private Vector3 _restPosition = new Vector3(15.0f, 5f, 0f);    // 定位置
    [SerializeField] private Vector3 _shakePosition = new Vector3(3f, 7.5f, 0f);    // 振る位置
    [SerializeField] private Vector3 _throwPosition = new Vector3(20, 13, 0);

    [Header("ダイス投下設定")]
    [SerializeField] private Vector3 _throwTiltEuler = new Vector3(0, 0f, 75f);  // 投げるときの傾き
    [SerializeField] private float _emptyWaitDuration = 0.4f;   // ダイスが落ちきるまでの時間
    [SerializeField] private float _returnDuration = 0.5f;      // 定位置に戻る時間
    [SerializeField] private float _moveToThrowDuration = 0.3f; // 投下位置への移動時間
    [SerializeField] private Collider[] _cupColliders;          // カップのコライダ

    [Header("アニメーション設定")]
    [SerializeField] private Vector3 _shakeAxis = new Vector3(0f, 0f, 1f);
    [SerializeField] private float _shakeDistance = 0.65f;  // 往復ストローク幅
    [SerializeField] private float _shakeFrequency = 14f;   // 振る速さ
    [SerializeField] private float _snapTiltAngle = 12f;    // 切り返し時のスナップ

    [Header("半透明演出用")]
    [SerializeField] private Renderer[] _cupRenderers;
    [SerializeField, Range(0f, 1f)] private float _transparentAlpha = 0.35f;    //半透明度
    [SerializeField] private float _alphaRestoreExp = 3.5f; // 指数カーブの強さ

    [Header("カップ内境界ガード設定")]
    [SerializeField] private float _innerRadius = 3.5f;
    [SerializeField] private float _innerDepth = 10.0f;
    [SerializeField] private Vector3 _innerOffset = new Vector3(0, 1f, 0);

    private Coroutine _currentActionCoroutine;
    private Quaternion _restRotation = Quaternion.Euler(-90, 0, 0);
    private List<DiceView3D> _containedDices = new List<DiceView3D>();
    private bool _isTrappingDices = false;

    private List<Material> _cachedMaterials = new List<Material>();
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    // ===== プロパティ =====
    public Vector3 RestPosition => _restPosition;

    // ===== Unityメッセージ =====
    private void Awake()
    {
        if (_rb == null) _rb = GetComponent<Rigidbody>();
        _rb.isKinematic = true;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;

        _restRotation = transform.rotation;
        transform.position = _restPosition;
        transform.rotation = _restRotation;

        if (_lidCollider != null) _lidCollider.enabled = false; //フタを開けておく

        // 自身と子のコライダを全て取得(フタ以外)
        if (_cupColliders == null || _cupColliders.Length == 0)
        {
            var cols = GetComponentsInChildren<Collider>();
            var list = new List<Collider>();
            foreach (var c in cols)
            {
                if (c != _lidCollider) list.Add(c);
            }
            _cupColliders = list.ToArray();
        }

        // カップのRendererとマテリアルを取得
        if (_cupRenderers == null || _cupRenderers.Length == 0)
            _cupRenderers = GetComponentsInChildren<Renderer>();

        _cachedMaterials.Clear();
        foreach (var r in _cupRenderers)
        {
            if (r != null)
            {
                foreach (var mat in r.materials)
                {
                    if (mat != null) _cachedMaterials.Add(mat);
                }
            }
        }
    }

    private void FixedUpdate()
    {
        if (!_isTrappingDices) return;

        // カップ内にダイスを閉じ込めるガード処理
        Vector3 cupCenter = transform.TransformPoint(_innerOffset);
        Vector3 cupUp = transform.up;

        foreach (var dice in _containedDices)
        {
            if (dice == null || dice.Rb == null) continue;

            Vector3 dicePos = dice.transform.position;
            Vector3 toDice = dicePos - cupCenter;

            // カップの軸方向の高さ成分
            float height = Vector3.Dot(toDice, cupUp);
            // 軸に垂直な水平成分
            Vector3 radial = toDice - (cupUp * height);
            float radiusDist = radial.magnitude;

            bool corrected = false;

            // 横壁のすり抜け防止
            if (radiusDist > _innerRadius)
            {
                radial = radial.normalized * (_innerRadius * 0.95f);
                corrected = true;
                // 外向きの速度を内向きに反転
                dice.Rb.linearVelocity = Vector3.Reflect(dice.Rb.linearVelocity, -radial.normalized) * 0.5f;
            }

            // 底とフタのすり抜け防止
            float halfDepth = _innerDepth * 0.5f;
            if (Mathf.Abs(height) > halfDepth)
            {
                height = Mathf.Sign(height) * (halfDepth * 0.95f);
                corrected = true;
                dice.Rb.linearVelocity = Vector3.Reflect(dice.Rb.linearVelocity, -cupUp * Mathf.Sign(height)) * 0.5f;
            }

            // 境界外へ飛び出ていたら内部へ押し戻す
            if (corrected) dice.transform.position = cupCenter + (cupUp * height) + radial;
        }
    }

    // ===== メソッド =====
    // ダイスを投入し、持ち上げて振る
    public void AnimeteLiftAndShake(Action onShakeStarted = null)
    {
        if (_currentActionCoroutine != null) StopCoroutine(_currentActionCoroutine);
        _currentActionCoroutine = StartCoroutine(LiftAndShakeRoutine(onShakeStarted));
    }

    private IEnumerator LiftAndShakeRoutine(Action onShakeStarted)
    {
        // ダイス投入中は待機
        yield return new WaitForSeconds(1.0f);

        // 投入後フタを閉める
        if (_lidCollider != null) _lidCollider.enabled = true;

        // トレイ上へ移動
        Vector3 startPos = _restPosition;
        float elapsed = 0f;
        float duration = 0.55f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            _rb.MovePosition(Vector3.Lerp(startPos, _shakePosition, t));
            yield return new WaitForFixedUpdate();
        }

        // カップの持ち上げ完了を通知
        onShakeStarted?.Invoke();

        Vector3 normalizedAxis = _shakeAxis.normalized;
        normalizedAxis.y = 0f;
        normalizedAxis.Normalize();

        float shakeTimer = 0f;

        // カップを振る
        while (true)
        {
            shakeTimer += Time.fixedDeltaTime * _shakeFrequency;

            float rawSin = Mathf.Sin(shakeTimer);
            float sharpWave = Mathf.Sign(rawSin) * Mathf.Pow(Mathf.Abs(rawSin), 0.75f);

            // 位置の移動
            Vector3 targetPos = _shakePosition + (normalizedAxis * (sharpWave * _shakeDistance));
            _rb.MovePosition(targetPos);

            // 回転のスナップ
            float velocityCos = Mathf.Cos(shakeTimer);
            Vector3 rotattionAxis = Vector3.Cross(Vector3.up, normalizedAxis);
            Quaternion snapRotation = _restRotation * Quaternion.AngleAxis(velocityCos * _snapTiltAngle, rotattionAxis);

            _rb.MoveRotation(snapRotation);

            yield return new WaitForFixedUpdate();
        }
    }


    // カップを傾けてダイスを放り、定位置に戻る
    public void ThrowAndReturn(Action onReleaseDice)
    {
        StartCoroutine(ThrowSequenceRoutine(onReleaseDice));
    }

    private IEnumerator ThrowSequenceRoutine(Action onReleaseDice)
    {
        yield return new WaitForSeconds(0.5f);

        if (_currentActionCoroutine != null) StopCoroutine(_currentActionCoroutine);

        yield return StartCoroutine(ThrowAndReturnRoutine(onReleaseDice));
    }

    private IEnumerator ThrowAndReturnRoutine(Action onReleaseDice)
    {
        // 傾き動作中にもフタは閉めたままにする
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;
        Quaternion tiltRot = Quaternion.Euler(_throwTiltEuler) * _restRotation;

        float elapsed = 0f;

        // 投下位置へ移動
        while (elapsed < _moveToThrowDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / _moveToThrowDuration);

            _rb.MovePosition(Vector3.Lerp(startPos, _throwPosition, t));
            _rb.MoveRotation(Quaternion.Slerp(startRot, tiltRot, t));

            // 徐々に透明化
            SetCupAlpha(Mathf.Lerp(1.0f, _transparentAlpha, t));

            yield return new WaitForFixedUpdate();
        }

        _rb.MovePosition(_throwPosition);
        _rb.MoveRotation(tiltRot);
        SetCupAlpha(_transparentAlpha);

        // 傾き終わったタイミングでフタ解放
        if (_lidCollider != null) _lidCollider.enabled = false;
        _isTrappingDices = false;

        // ダイスを放出
        onReleaseDice?.Invoke();
        _containedDices.Clear();

        // ダイスが出るのを待つ
        yield return new WaitForSeconds(_emptyWaitDuration);

        // カップの全コライダを一時的にOFF
        SetCupCollidersEnabled(false);

        // カップを起こしながら定位置に戻る
        elapsed = 0f;
        Vector3 currentPos = transform.position;
        Quaternion currentRot = transform.rotation;

        while (elapsed < _returnDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / _returnDuration);

            _rb.MovePosition(Vector3.Lerp(currentPos, _restPosition, t));
            _rb.MoveRotation(Quaternion.Slerp(currentRot, _restRotation, t));

            // 定位置に戻る直前でAlphaを急激に1に戻す
            float expT = Mathf.Pow(t, _alphaRestoreExp);
            SetCupAlpha(Mathf.Lerp(_transparentAlpha, 1.0f, expT));

            yield return new WaitForFixedUpdate();
        }

        transform.position = _restPosition;
        transform.rotation = _restRotation;
        SetCupAlpha(1.0f);

        // 定位置に戻ったらコライダを復活
        SetCupCollidersEnabled(true);
        _currentActionCoroutine = null;
    }

    private void SetCupCollidersEnabled(bool isEnabled)
    {
        if (_cupColliders == null) return;
        foreach (var col in _cupColliders)
        {
            if (col != null) col.enabled = isEnabled;
        }
    }

    // カップのマテリアルの透明度を変更
    private void SetCupAlpha(float alpha)
    {
        for (int i = 0; i < _cachedMaterials.Count; i++)
        {
            var mat = _cachedMaterials[i];
            if (mat == null) continue;

            if (mat.HasProperty(BaseColorId))
            {
                Color c = mat.GetColor(BaseColorId);
                c.a = alpha;
                mat.SetColor(BaseColorId, c);
            }
            else if (mat.HasProperty("_Color"))
            {
                Color c = mat.GetColor("_Color");
                c.a = alpha;
                mat.SetColor("_Color", c);
            }
        }
    }
}
