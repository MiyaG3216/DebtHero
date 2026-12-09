using UnityEngine;
using System.Collections;
using UnityEngine.Video;
using Unity.VisualScripting;

public enum DiceZoneState
{
    Tray,
    Kept,
    Reroll
}

[RequireComponent(typeof(Rigidbody))]
public class DiceView3D : MonoBehaviour
{
    // ===== フィールド =====
    [Header("参照")]
    [SerializeField] private Rigidbody _rb;
    [SerializeField] private DiceManager _diceManager;
    [SerializeField] private Renderer _diceRenderer;
    [SerializeField] private BoxCollider _boxCollider;
    [SerializeField] private MeshFilter _diceMeshFilter;

    [Header("3DモデルMesh")]
    [SerializeField] private Mesh _meshNS;
    [SerializeField] private Mesh _meshHL;
    [SerializeField] private Mesh _meshOE;

    [Header("物理誘導パラメータ")]
    [SerializeField] private float _maxTorqueStrength = 30f;// 目的面への最大誘導力
    [SerializeField] private float _angularDamping = 1f;    // 回転の減速
    [SerializeField] private float _bounceForce = 2.0f;
    [SerializeField] private float _diceRepelForce = 5.0f;  // ダイス同士の反発力
    [SerializeField] private float _extraGravity = 25f;     // 下向きの追加重力

    [Header("シール表示用パラメータ")]
    [SerializeField] private Material _sealBaseMaterial;
    [SerializeField] private float _faceDistance = 0.52f;
    [SerializeField] private float _sealSize = 0.85f;

    [Header("ジャラジャラ用パラメータ")]
    [SerializeField] private float _shakeAmount = 0.3f;     // 位置揺れの大きさ
    [SerializeField] private float _rotateSpeed = 400f;     // 回転スピード

    [Header("キープエリア設定")]
    [SerializeField] private float _keepAreaX = -4.5f;      // キープエリアX
    [SerializeField] private float _rerollAreaX = -3.0f;    // リロールエリアX
    [SerializeField] private float _dockHeight = 0.5f;      // エリアの高さ
    [SerializeField] private float _topSlotZ = 2.0f;        // 一番上のスロットのZ座標
    [SerializeField] private float _dockSlotSpacingZ = 1.5f;// 並び間隔
    [SerializeField] private float _shortHopHeight = 0.4f;  // 短距離の移動高さ
    [SerializeField] private float _longHopHeight = 6.8f;   // 長距離の移動高さ
    [SerializeField] private float _shortDuration = 0.18f;  // 短距離の所要時間
    [SerializeField] private float _longDuration = 0.28f;   // 長距離の所要時間

    [Header("状態")]
    [SerializeField] private int _diceIndex = 0;    // ダイススロットの何番目か(0~4)
    public DiceZoneState _currentZone = DiceZoneState.Tray;
    public bool IsRolling = false;
    public bool IsKept = false;

    private int _targetValue = 1;
    private bool _isGuiding = false;
    private float _guideWeight = 0f;    // 誘導の強さ(0.0 ~ 1.0)
    private int _bounceCount = 0;
    private Vector3 _landedPosition;    // 着地した位置

    private MeshRenderer[] _sealFaceRenderers = new MeshRenderer[6];    // 各面のシール表示用Quad
    private Coroutine _jiggleCroutine;  // 空中でジャラジャラする動き
    private Coroutine _moveCoroutine;
    private Coroutine _cupShakeCoroutine;

    // 各出目がダイスのローカル座標でどの方向を向いているか
    private static readonly Vector3[] _localFaceDirections = new Vector3[6]
    {
        Vector3.up,
        Vector3.back,
        Vector3.right,
        Vector3.left,
        Vector3.forward,
        Vector3.down,
    };

    private static readonly Vector3[] _keepEulerAngles = new Vector3[6]
    {
        new Vector3 (0,0,0),        // 1
        new Vector3 (90,0,0),       // 2
        new Vector3 (0,90,90),      // 3
        new Vector3 (0,-90,-90),    // 4
        new Vector3 (-90,0,180),    // 5
        new Vector3 (0,180,180)     // 6
    };

    // ===== プロパティ =====
    public Rigidbody Rb => _rb;

    // ===== Unityメッセージ =====
    private void Awake()
    {
        if (_rb == null) _rb = GetComponent<Rigidbody>();
        _rb.maxAngularVelocity = 50f;   // 高速回転を許可

        // トンネリング防止のため高精度の衝突判定モード
        _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        // Rendererコンポーネントを取得
        if (_diceRenderer == null) _diceRenderer = GetComponentInChildren<Renderer>();

        // BoxColliderコンポーネントを取得
        if (_boxCollider == null) _boxCollider = GetComponent<BoxCollider>();

        // MeshFilterを取得
        if (_diceMeshFilter == null) _diceMeshFilter = GetComponentInChildren<MeshFilter>();

        // シール表示用パネル(Quad)を作成
        CreateSealFacePanels();
    }

    private void OnMouseDown()
    {
        // 転がっている最中はクリック無効
        if (IsRolling) return;
        if (BattleUIManager.Instance != null &&
            BattleUIManager.Instance.IsAnyPanelOpen) return;

        // DiceManaagerにキープ切り替えを通知
        if (BattleUIManager.Instance != null)
        {
            BattleUIManager.Instance.Handle3DDiceClicked(_diceIndex);
        }
        else if (_diceManager != null)
        {
            _diceManager.ToggleKeepDice(_diceIndex);
        }

        // ダイス詳細パネルを非表示にする
        if (DiceTooltipUI.Instance != null) DiceTooltipUI.Instance.Hide();
    }

    private void FixedUpdate()
    {
        // 転がっている最中は下向きの重力を追加し、素早く着地させる
        if (IsRolling && !_rb.isKinematic)
            _rb.AddForce(Vector3.down * _extraGravity, ForceMode.Acceleration);

        if (!_isGuiding) return;

        // 毎フレーム現在のダイスの向きから目標角度をリアルタイム計算
        Quaternion targetRotation = CalculateTargetRotationPreservingYaw(_targetValue);

        // 現在の角度から目標角度への回転差分を計算
        Quaternion deltaRot = targetRotation * Quaternion.Inverse(transform.rotation);
        deltaRot.ToAngleAxis(out float angle, out Vector3 axis);

        if (angle > 180f) angle -= 360f;

        if (Mathf.Abs(angle) > 0.5f)
        {
            // _guideWeightを掛けて、誘導力を徐々に強める
            float currentStrength = _maxTorqueStrength * _guideWeight;

            // 目標へ向けるばねの力 + 行き過ぎを防ぐブレーキ力
            Vector3 torque = axis.normalized * (angle * Mathf.Deg2Rad * currentStrength) - (_rb.angularVelocity * _angularDamping);
            _rb.AddTorque(torque, ForceMode.Acceleration);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!IsRolling) return;

        // ダイス同士が接触した時の処理
        DiceView3D otherDice = collision.gameObject.GetComponent<DiceView3D>();
        if (otherDice != null)
        {
            Vector3 pushDir = transform.position - collision.transform.position;
            pushDir.y = 0;

            // 重なって完全に同じ位置にいる場合のフォールバック
            if (pushDir.sqrMagnitude < 0.001f)
            {
                pushDir = new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f));
            }

            pushDir.Normalize();

            // 相手から離れる方向へ押し出す力を加える
            _rb.AddForce(pushDir * _diceRepelForce, ForceMode.Impulse);
            return;
        }

        // 床に接触したときの処理
        if (_bounceCount < 2)
        {
            foreach (var contact in collision.contacts)
            {
                // 床との衝突時のみ判定
                if (contact.normal.y > 0.7f)
                {
                    _bounceCount++;

                    float currentDownwardSpeed = Mathf.Abs(_rb.linearVelocity.y);
                    float actualBounce = Mathf.Min(currentDownwardSpeed * 0.4f, _bounceForce / _bounceCount);
                    _rb.AddForce(Vector3.up * actualBounce, ForceMode.Impulse);

                    // バウンド音を再生
                    if (SoundManager.Instance != null)
                    {
                        // 連続で鳴りすぎないように音量0.7倍
                        SoundManager.Instance.PlaySE(SeType.DiceBounce, 0.7f);
                    }

                    break;
                }
            }
        }
    }

    private void OnMouseEnter()
    {
        // 転がっている最中は非表示
        if (IsRolling) return;

        // パネル表示中は非表示
        if (BattleUIManager.Instance != null && BattleUIManager.Instance.IsAnyPanelOpen)
        {
            if (DiceTooltipUI.Instance != null)
            {
                DiceTooltipUI.Instance.Hide();
                return;
            }
        }

        // 自身のダイスデータを取得してダイス詳細パネルを表示
        if (DiceTooltipUI.Instance != null && _diceManager != null)
        {
            if (_diceIndex >= 0 && _diceIndex < _diceManager.DiceList.Count)
            {
                var diceData = _diceManager.DiceList[_diceIndex];
                DiceTooltipUI.Instance.Show(diceData, _diceIndex);
            }
        }
    }

    private void OnMouseExit()
    {
        if (DiceTooltipUI.Instance != null) DiceTooltipUI.Instance.Hide();
    }

    // ===== メソッド =====
    public void MoveToDock(DiceZoneState zone, int slotOder)
    {
        _currentZone = zone;
        IsKept = (zone == DiceZoneState.Kept);

        if (_moveCoroutine != null) StopCoroutine(_moveCoroutine);

        if (!_rb.isKinematic)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }
        _rb.isKinematic = true;

        // X座標
        float targetX = (zone == DiceZoneState.Kept) ? _keepAreaX : _rerollAreaX;
        // Z座標
        float targetZ = _topSlotZ - (slotOder * _dockSlotSpacingZ);
        // Y座標
        Vector3 targetPos = new Vector3(targetX, _dockHeight, targetZ);

        // カメラ正面を向くように回転
        Quaternion frontTargetRot = GetKeepUprightRotation(_targetValue);

        // 効果音の再生
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlaySE(zone == DiceZoneState.Kept ? SeType.DiceLock : SeType.DiceUnLock);

        _moveCoroutine = StartCoroutine(MoveAndLandRoutine(targetPos, frontTargetRot));
    }

    // 移動コルーチン
    private IEnumerator MoveAndLandRoutine(Vector3 targetPos, Quaternion targetRot)
    {
        // 移動中はコライダをOFFにする
        if (_boxCollider != null) _boxCollider.enabled = false;

        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;

        // 移動距離を算出
        float distance = Vector3.Distance(startPos, targetPos);

        // 距離に応じた高さと移動時間を算出
        float distRatio = Mathf.InverseLerp(7f, 22f, distance);
        float hopHeight = Mathf.Lerp(_shortHopHeight, _longHopHeight, distRatio);
        float moveDuration = Mathf.Lerp(_shortDuration, _longDuration, distRatio);

        float elapsed = 0f;
        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float rawT = Mathf.Clamp01(elapsed / moveDuration);

            // 水平移動
            float smoothT = Mathf.SmoothStep(0f, 1f, rawT);
            Vector3 currentPos = Vector3.Lerp(startPos, targetPos, rawT);

            // 山なり移動
            float parabolicArc = 4f * rawT * (1f - rawT);
            currentPos.y += parabolicArc * hopHeight;

            transform.position = currentPos;
            transform.rotation = Quaternion.Slerp(startRot, targetRot, smoothT);
            yield return null;
        }

        transform.position = targetPos;
        transform.rotation = targetRot;
        _landedPosition = targetPos;

        // 移動完了いたらコライダをONにする
        if (_boxCollider != null) _boxCollider.enabled = true;
        _moveCoroutine = null;
    }

    // カップにランダム回転で投入
    public void DropIntoCup(Vector3 cupRestPos, int diceOder)
    {
        StopAllCoroutines();
        IsRolling = true;
        _isGuiding = false;
        IsKept = false;
        _currentZone = DiceZoneState.Tray;

        StartCoroutine(DropIntoCupRoutine(cupRestPos, diceOder));
    }

    private IEnumerator DropIntoCupRoutine(Vector3 cupRestPos, int diceOder)
    {
        if (_boxCollider != null) _boxCollider.enabled = true;
        _rb.isKinematic = false;

        // ダイスごとに時間差をつけて落とす
        yield return new WaitForSeconds(diceOder * 0.15f);

        // カップの真上の位置
        float spawnHeight = 5.0f + (diceOder * 1.5f);
        Vector3 spawnPos = cupRestPos +
            new Vector3(Random.Range(-0.3f, 0.3f), spawnHeight, Random.Range(-0.3f, 0.3f));
        transform.position = spawnPos;

        // ランダムな姿勢
        transform.rotation = Random.rotation;

        _rb.linearVelocity = Vector3.down * 12f;
        _rb.angularVelocity = Random.insideUnitSphere * 25f;
    }

    // 投げるボタンが押されたらダイスロール
    public void ThrowDice(int targetValue)
    {
        if (_jiggleCroutine != null)
        {
            StopCoroutine(_jiggleCroutine);
            _jiggleCroutine = null;
        }

        _targetValue = targetValue;
        StartCoroutine(RollRoutine());
    }

    // 投げるボタンが押されたとき
    public void ThrowFromCup(int targetValue, Vector3 cupPosition)
    {
        StopAllCoroutines();

        _targetValue = targetValue;
        _isGuiding = false;
        _bounceCount = 0;

        _rb.isKinematic = false;
        if (_boxCollider != null) _boxCollider.enabled = true;

        // 初速を加えてトレイへ投げ込む
        Vector3 tossForce = new Vector3(
            Random.Range(-50f, -40f),
            Random.Range(-2.5f, -1.0f),
            Random.Range(-2.0f, 2.0f)
            );

        // ランダムな回転
        Vector3 tossTorque = new Vector3(
            Random.Range(-40f, 40f),
            Random.Range(-40f, 40f),
            Random.Range(-40f, 40f)
            );


        _rb.linearVelocity = tossForce;
        //_rb.angularVelocity = tossTorque;

        StartCoroutine(RollRoutine());
    }


    public void Roll(int targetValue, Vector3 spawnPosition)
    {
        StopAllCoroutines();
        _targetValue = targetValue;
        StartCoroutine(RollRoutine());
    }

    private IEnumerator RollRoutine()
    {
        IsRolling = true;
        _guideWeight = 0f;

        // 自由落下時間
        yield return new WaitForSeconds(0.1f);
        _isGuiding = true;

        // 転がりながら徐々に誘導力を高める
        float elapsed = 0f;
        while (elapsed < 0.5f)
        {
            elapsed += Time.deltaTime;
            _guideWeight = Mathf.Clamp01(elapsed / 0.5f);
            yield return null;
        }
        _guideWeight = 1f;

        // 転がり待ち
        float timer = 0f;
        while (timer < 2.5f)
        {
            timer += Time.deltaTime;
            if (timer > 0.7f &&
                _rb.linearVelocity.sqrMagnitude < 0.05f &&
                _rb.angularVelocity.sqrMagnitude < 0.1f) break;
            yield return null;
        }

        // 静止完了
        _isGuiding = false;
        transform.rotation = CalculateTargetRotationPreservingYaw(_targetValue);
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        _landedPosition = transform.position;   // 着地位置を記録
        _currentZone = DiceZoneState.Tray;
        IsRolling = false;
    }

    // 現在のダイスの向き(水平方向)を維持したまま、目的の面を上に向ける回転を算出
    private Quaternion CalculateTargetRotationPreservingYaw(int value)
    {
        int index = Mathf.Clamp(value - 1, 0, 5);
        Vector3 localFace = _localFaceDirections[index];

        // ダイスの現在向いている目的の面のワールド方向
        Vector3 currentWorldFace = transform.TransformDirection(localFace);

        // その面を真上に向ける為の最小回転を計算
        Quaternion alignRotation = Quaternion.FromToRotation(currentWorldFace, Vector3.up);

        // 現在の回転に合成
        return alignRotation * transform.rotation;
    }

    public void AnimateCheatFaceChange(int newValue)
    {
        StartCoroutine(CheatAnimateRoutine(newValue));
    }

    // イカサマ発動時の演出
    private IEnumerator CheatAnimateRoutine(int newValue)
    {
        IsRolling = true;
        _rb.isKinematic = true;

        Vector3 startPos = transform.position;
        Vector3 liftPos = startPos + Vector3.up * 2.0f;

        // 浮かび上がる演出
        float elapsed = 0f;
        while (elapsed < 0.15f)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(startPos, liftPos, elapsed / 0.15f);
            yield return null;
        }

        // 空中で回転
        _targetValue = newValue;
        Quaternion startRot = transform.rotation;
        Quaternion targetRot = GetKeepUprightRotation(_targetValue);

        elapsed = 0f;
        while (elapsed < 0.3f)
        {
            elapsed += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(startRot, targetRot, Mathf.SmoothStep(0f, 1f, elapsed / 0.3f));
            yield return null;
        }
        transform.rotation = targetRot;

        // 床に着地する
        elapsed = 0f;
        while (elapsed < 0.15f)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(liftPos, startPos, elapsed / 0.15f);
            yield return null;
        }

        transform.position = startPos;
        _landedPosition = startPos;
        IsRolling = false;
    }

    private void CreateSealFacePanels()
    {
        // BoxColliderがついていれば、そのサイズから自動で距離を算出
        BoxCollider boxCol = GetComponent<BoxCollider>();
        if (boxCol != null)
        {
            // ダイスの表面から少し浮かせた位置に配置
            _faceDistance = (boxCol.size.x * 0.5f) + 0.005f;

            // シールサイズを少し大きくしてダイス内に収まるようにする
            _sealSize = boxCol.size.x * 0.98f;
        }

        // 各面のローカル位置と回転
        Vector3[] facePotisions = new Vector3[6]
        {
            new Vector3(0,_faceDistance,0),     // 上
            new Vector3(0,0,-_faceDistance),    // 正面
            new Vector3(_faceDistance,0,0),     // 右
            new Vector3(-_faceDistance,0,0),    // 左
            new Vector3(0,0,_faceDistance),     // 後ろ
            new Vector3(0,-_faceDistance,0),    // 下
        };

        // 各面のQuadがサイコロの外側を向く回転角
        Vector3[] faceRotations = new Vector3[6]
        {
            new Vector3(90,0,0),
            new Vector3(0,0,0),
            new Vector3(0,-90,0),
            new Vector3(0,90,0),
            new Vector3(0,180,0),
            new Vector3(-90,0,0)
        };

        for (int i = 0; i < 6; i++)
        {
            GameObject sealObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sealObj.name = $"SealPanel_Face_{i + 1}";
            sealObj.transform.SetParent(transform);
            sealObj.transform.localPosition = facePotisions[i];
            sealObj.transform.localRotation = Quaternion.Euler(faceRotations[i]);
            sealObj.transform.localScale = new Vector3(_sealSize, _sealSize, 1f);

            DestroyImmediate(sealObj.GetComponent<Collider>());

            var meshRenderer = sealObj.GetComponent<MeshRenderer>();
            if (_sealBaseMaterial != null)
            {
                meshRenderer.material = new Material(_sealBaseMaterial);
            }

            _sealFaceRenderers[i] = sealObj.GetComponent<MeshRenderer>();
            sealObj.SetActive(false);
        }
    }

    public void UpdateVisuals(Dice diceData)
    {
        if (diceData == null) return;

        // 3Dモデルの切り替え
        if (_diceMeshFilter != null)
        {
            Mesh targetMesh = GetDiceMesh(diceData.Type);
            if (targetMesh != null)
            {
                _diceMeshFilter.sharedMesh = targetMesh;
            }
        }

        // ダイス本体のテクスチャを変更
        if (_diceRenderer != null)
        {
            Texture2D targetTex = (GameDataManager.Instance != null) ? GameDataManager.Instance.GetDiceTexture(diceData.Type) : null;
            if (targetTex != null)
            {
                // ダイスのベースカラーを白に
                _diceRenderer.material.SetColor("_BaseColor", Color.white);

                // URP LitのBase Mapテクスチャを差し替え
                _diceRenderer.material.SetTexture("_BaseMap", targetTex);
                _diceRenderer.material.mainTexture = targetTex; // フォールバック用
            }
        }

        // 各面のシールの表示を更新
        for (int i = 0; i < 6; i++)
        {
            int faceVal = i + 1;
            SealType seal = diceData.GetSealOnFace(faceVal);

            if (_sealFaceRenderers[i] != null)
            {
                if (seal == SealType.None)
                {
                    _sealFaceRenderers[i].gameObject.SetActive(false);
                }
                else
                {
                    _sealFaceRenderers[i].gameObject.SetActive(true);

                    Sprite sealSprite = (GameDataManager.Instance != null) ? GameDataManager.Instance.GetSealIcon(seal) : null;
                    if (sealSprite != null)
                    {
                        _sealFaceRenderers[i].material.SetColor("_BaseColor", Color.white);
                        _sealFaceRenderers[i].material.SetTexture("_BaseMap", sealSprite.texture);
                    }
                }
            }
        }
    }

    private Quaternion GetKeepUprightRotation(int faceValue)
    {
        int index = Mathf.Clamp(faceValue - 1, 0, 5);
        if (_keepEulerAngles != null && index < _keepEulerAngles.Length)
        {
            return Quaternion.Euler(_keepEulerAngles[index]);
        }
        return Quaternion.identity;
    }

    // ダイスの種類に応じたMeshを取得
    private Mesh GetDiceMesh(DiceType type)
    {
        switch (type)
        {
            case DiceType.Odd:
            case DiceType.Even:
                return _meshOE != null ? _meshOE : _meshNS;

            case DiceType.HighRoller:
            case DiceType.LowRoller:
                return _meshHL != null ? _meshHL : _meshNS;

            case DiceType.Straight:
            case DiceType.Nomal:
            default:
                return _meshNS;
        }
    }

    // 空中でジャラジャラする
    public void PrepareRoll(Vector3 spawnPosition)
    {
        // ダイス詳細パネルを非表示にする
        if (DiceTooltipUI.Instance != null) DiceTooltipUI.Instance.Hide();

        StopAllCoroutines();
        IsRolling = true;
        _isGuiding = false;
        IsKept = false;
        _rb.isKinematic = true;

        transform.position = spawnPosition;
        transform.rotation = Random.rotation;

        // 空中でジャラジャラ開始
        _jiggleCroutine = StartCoroutine(JiggleRoutine(spawnPosition));
    }

    // ジャラジャラアニメーション
    private IEnumerator JiggleRoutine(Vector3 basePos)
    {
        float randomSeed = _diceIndex * 1.5f;

        while (true)
        {
            // 位置の小刻みな揺れ
            Vector3 shakeOffset = new Vector3(
                Mathf.Sin(Time.time * 18f + randomSeed) * _shakeAmount,
                Mathf.Sin(Time.time * 22f + randomSeed) * (_shakeAmount * 1.2f),
                Mathf.Sin(Time.time * 15f + randomSeed * 2f) * _shakeAmount);

            transform.position = basePos + shakeOffset;

            transform.Rotate(new Vector3(
                Mathf.Sin(Time.time * 10f) * _rotateSpeed,
                _rotateSpeed,
                Mathf.Cos(Time.time * 12f) * _rotateSpeed
                ) * Time.deltaTime);

            yield return null;
        }
    }

}

