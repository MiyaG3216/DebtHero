using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using TMPro;
using UnityEditor.ShaderKeywordFilter;

public class BattleTutorialController : MonoBehaviour
{
    // ===== フィールド =====
    [Header("参照")]
    [SerializeField] private DiceManager _diceManager;
    [SerializeField] private BattleManager _battleManager;
    [SerializeField] private BattleUIManager _battleUIManager;
    [SerializeField] private TutorialGuideUI _tutorialGuide;

    [Header("UIボタン")]
    [SerializeField] private Button _throwButton;
    [SerializeField] private Button _rerollButton;
    [SerializeField] private Button _submitButton;

    [Header("イカサマボタン")]
    [SerializeField] private Button _cheatRerollButton;
    [SerializeField] private Button _cheatFlipButton;
    [SerializeField] private Button _cheatSetButton;
    [SerializeField] private TextMeshProUGUI _cheatText;

    [Header("3Dダイス")]
    [SerializeField] private List<DiceView3D> _diceViews = new List<DiceView3D>();

    [Header("吹き出しの位置指定")]
    [SerializeField] private Vector2 _bubblePosCenter = new Vector2(0f, 150f);
    [SerializeField] private Vector2 _bubblePosTop = new Vector2(0f, 320f);
    [SerializeField] private Vector2 _bubblePosBottom = new Vector2(0f, -220f);

    // 内部状態
    private int _step = 0;
    private bool _isTutorialActive = false;
    private bool _hasShownCheatTutorial = false;
    private bool _isWaitingOk = false;
    public static bool IsExplainingCheats = false;

    // ===== Unityメッセージ =====
    private void Start()
    {
        bool isInitialStage = (GameDataManager.Instance != null && GameDataManager.Instance.CurrentStageIndex == 0);
        bool isTutorialOn = (GameDataManager.Instance != null && GameDataManager.Instance.IsTutorialEnabled);

        // 基本操作チュートリアルを行うか
        _isTutorialActive = isTutorialOn && isInitialStage;

        // イカサマ解説が終わっていないならコントローラーを活かしておく
        bool needCheatTutorial = (GameDataManager.Instance != null && !GameDataManager.Instance.HasCompletedCheatTutorial);

        _isTutorialActive = (GameDataManager.Instance != null &&
                             GameDataManager.Instance.IsTutorialEnabled &&
                             GameDataManager.Instance.CurrentStageIndex == 0);

        if (!_isTutorialActive && !needCheatTutorial)
        {
            enabled = false;
            return;
        }

        //イカサマ未完了ならボタンを隠す
        if (needCheatTutorial)
        {
            SetCheatButtonsActive(false);
        }

        // ボタンの登録
        if (_throwButton != null) _throwButton.onClick.AddListener(OnThrowClicked);
        if (_rerollButton != null) _rerollButton.onClick.AddListener(OnRerollClicked);
        if (_submitButton != null) _submitButton.onClick.AddListener(OnSubmitClicked);

        if (_isTutorialActive)
            StartCoroutine(TutorialFlowRoutine());
    }

    private void LateUpdate()
    {
        bool needcheatTutorial = (GameDataManager.Instance != null && !GameDataManager.Instance.HasCompletedCheatTutorial);

        // イカサマ監視＆詳細フロー
        // リロールが初めて0回になった瞬間を検知
        if (needcheatTutorial &&
            !_hasShownCheatTutorial &&
            _diceManager != null &&
            _battleManager.IsBattleActive)
        {
            bool isSubmitRedy = (_submitButton != null &&
                                 _submitButton.gameObject.activeInHierarchy &&
                                 _submitButton.interactable);

            if (_diceManager.RemainingRerolls == 0 && isSubmitRedy)
            {
                _hasShownCheatTutorial = true;
                StartCoroutine(CheatTutorialSequence());
            }
        }
    }

    private void OnDestroy()
    {
        // シーン終了時に時間停止を解除
        Time.timeScale = 1.0f;

        IsExplainingCheats = false;
    }

    // ===== メソッド =====
    private IEnumerator TutorialFlowRoutine()
    {
        _step = 0;

        // 全ボタン非表示
        if (_battleManager != null)
        {
            _battleUIManager.IsTutorialButtonOverride = true;
            _battleUIManager.SetTutorialButtonVisibility(false, false, false, false);
        }

        // ダイスシェイク待ち
        while (!_diceManager.IsWaitingForThrow) yield return null;
        yield return new WaitForSeconds(0.2f);

        // 時間停止
        PauseGame(true);

        // 投げるボタンだけ表示
        if (_battleUIManager != null)
            _battleUIManager.SetTutorialButtonVisibility(true, false, false, false);

        // 投げるボタンへ誘導
        if (_tutorialGuide != null && _throwButton != null)
        {
            _tutorialGuide.HighLightTargets(_throwButton.gameObject);
            _tutorialGuide.ShowMessage("ダイスをトレイに投げ入れよう", _bubblePosCenter, false);
            _tutorialGuide.PlayTapAnimation(_throwButton.GetComponent<RectTransform>());
        }

        //投げるボタンが押されるのを待つ
        while (_step == 0) yield return null;
        if (_battleUIManager != null)
            _battleUIManager.SetTutorialButtonVisibility(false, false, false, false);
        if (_tutorialGuide != null) _tutorialGuide.HideAll();

        // 1投目の出目を固定
        _diceManager.SetTutorialRerollValue(new int[] { 1, 6, 4, 3, 2 });

        // ダイス止まるまで待機
        while (_diceManager.IsAnyDiceRolling) yield return null;
        yield return new WaitForSeconds(0.5f);

        _step = 1;
        // ボタン非表示
        if (_battleUIManager != null)
            _battleUIManager.SetTutorialButtonVisibility(false, false, false, false);

        if (_tutorialGuide != null)
        {
            _tutorialGuide.HideAll();
            _tutorialGuide.ShowMessage("ダイスをクリックしてキープしてみよう。", _bubblePosCenter, false);

            // ダイスの上に指アイコンを表示
            if (_diceViews.Count > 0 && _diceViews[0] != null)
                _tutorialGuide.PlayTapAnimationOn3D(_diceViews[0].transform, Vector3.up * 1.5f);
        }

        // ダイスがキープされるまで待機
        while (_diceManager.DiceList.Count > 0 && !_diceManager.DiceList[0].IsKept)
        {
            yield return null;
        }


        // リロールボタンへ誘導
        _step = 2;

        // リロールだけ表示
        if (_battleUIManager != null)
            _battleUIManager.SetTutorialButtonVisibility(false, true, false, false);

        if (_tutorialGuide != null && _rerollButton != null)
        {
            _tutorialGuide.HideAll();
            _tutorialGuide.HighLightTargets(_rerollButton.gameObject);
            _tutorialGuide.ShowMessage("残ったダイスを振り直そう", _bubblePosCenter, false);
            _tutorialGuide.PlayTapAnimation(_rerollButton.GetComponent<RectTransform>());
        }

        // リロール待ち
        while (_step == 2) yield return null;
        if (_battleUIManager != null)
            _battleUIManager.SetTutorialButtonVisibility(false, false, false, false);
        if (_tutorialGuide != null) _tutorialGuide.HideAll();

        // リロール後カップが持ち上がって投げるボタンが出るのを待つ
        while (!_diceManager.IsWaitingForThrow) yield return null;
        yield return new WaitForSeconds(1.0f);

        // 2投目の投げるへ誘導
        PauseGame(true);
        _step = 25;

        // 投げるボタンだけ表示
        if (_battleUIManager != null)
            _battleUIManager.SetTutorialButtonVisibility(true, false, false, false);

        if (_tutorialGuide != null && _throwButton != null)
        {
            _tutorialGuide.HighLightTargets(_throwButton.gameObject);
            _tutorialGuide.ShowMessage("ダイスをトレイに投げ入れよう", _bubblePosCenter, false);
            _tutorialGuide.PlayTapAnimation(_throwButton.GetComponent<RectTransform>());
        }

        // 投げるクリック待ち
        while (_step == 25) yield return null;
        if (_battleUIManager != null)
            _battleUIManager.SetTutorialButtonVisibility(false, false, false, false);
        if (_tutorialGuide != null) _tutorialGuide.HideAll();

        // 2投目の出目を固定
        _diceManager.SetTutorialRerollValue(new int[] { 1, 2, 6, 4 });

        // ダイス止まるまで待機
        while (_diceManager.IsAnyDiceRolling) yield return null;
        yield return new WaitForSeconds(0.5f);

        _step = 3;

        // 役決定のみ表示
        if (_battleUIManager != null)
            _battleUIManager.SetTutorialButtonVisibility(false, false, true, false);

        if (_tutorialGuide != null)
        {
            _tutorialGuide.HideAll();
            _tutorialGuide.HighLightTargets(_submitButton.gameObject);
            _tutorialGuide.ShowMessage("ワンペアが成立した！\n役を決定しよう。", _bubblePosCenter, false);
            _tutorialGuide.PlayTapAnimation(_submitButton.GetComponent<RectTransform>());
        }

        // 役決定待ち
        while (_step == 3) yield return null;
        if (_battleUIManager != null)
            _battleUIManager.SetTutorialButtonVisibility(false, false, false, false);
        if (_tutorialGuide != null) _tutorialGuide.HideAll();

        // 詳細パネルが閉じて2ターン目が開始されるのを待つ
        while (_battleUIManager.IsAnyPanelOpen) yield return null;
        yield return new WaitForSeconds(1.0f);

        // 2ターン目開始時
        PauseGame(true);
        _isWaitingOk = true;
        if (_tutorialGuide != null)
        {
            _tutorialGuide.ShowMessage("ここからは自由にプレイしよう！",
                _bubblePosCenter,
                true,
                () => { PauseGame(false); _isWaitingOk = false; });
        }

        while (_isWaitingOk) yield return null;

        // チュートリアル終了：ガイド消去
        if (_tutorialGuide != null) _tutorialGuide.HideAll();
        PauseGame(false);

        // ボタンを全表示
        if (_battleUIManager != null)
        {
            _battleUIManager.IsTutorialButtonOverride = false;
            _battleUIManager.UpdateUI();
        }

        _isTutorialActive = false;
    }

    // イカサマ解説
    private IEnumerator CheatTutorialSequence()
    {
        IsExplainingCheats = true;

        SetCheatButtonsActive(true);
        PauseGame(true);

        // 導入説明
        yield return WaitOkMessage("振り直し回数がなくなってしまった...", _bubblePosCenter);
        yield return WaitOkMessage("イカサマを使ってさらに高得点を目指そう！", _bubblePosCenter);


        // 解説：追加リロール
        if (_cheatRerollButton != null)
            _tutorialGuide.HighLightTargets(_cheatRerollButton.gameObject);
        yield return WaitOkMessage("【追加リロール】1コイン\nリロール回数を1回増やす。", _bubblePosCenter);

        // 解説：フリップ
        if (_cheatFlipButton != null)
            _tutorialGuide.HighLightTargets(_cheatFlipButton.gameObject);
        yield return WaitOkMessage("【ダイスフリップ】2コイン\n指定したダイスを反転させる。", _bubblePosCenter);

        // 解説：目押し
        if (_cheatSetButton != null)
            _tutorialGuide.HighLightTargets(_cheatSetButton.gameObject);
        yield return WaitOkMessage("【目押し】4コイン\n指定したダイスを好きな目に変更する。", _bubblePosCenter);

        // 注意点説明
        _tutorialGuide.ClearHighLight();
        yield return WaitOkMessage("2回目以降のイカサマは見破られてしまうので使えない。\n慎重に使おう。", _bubblePosCenter);

        // 完了フラグを立てる
        if (GameDataManager.Instance != null)
            GameDataManager.Instance.HasCompletedCheatTutorial = true;

        // 解説モードOFF
        IsExplainingCheats = false;

        // 終了
        if (_tutorialGuide != null) _tutorialGuide.HideAll();
        PauseGame(false);

        // UIに即座にボタン状態を反映
        if (_battleUIManager != null)
            _battleUIManager.UpdateUI();
    }

    // メッセージを表示してOKが押されるのを待つ
    private IEnumerator WaitOkMessage(string message, Vector2 pos)
    {
        _isWaitingOk = true;
        if (_tutorialGuide != null)
            _tutorialGuide.ShowMessage(message, pos, true, () => _isWaitingOk = false);

        while (_isWaitingOk) yield return null;
    }

    // 時間停止/解除
    private void PauseGame(bool isPause)
    {
        Time.timeScale = isPause ? 0f : 1f;
    }

    // 「投げる」ボタンクリック時
    private void OnThrowClicked()
    {
        PauseGame(false);

        if (_step == 0) _step = 1;
        if (_step == 25) _step = 26;
    }

    // 「リロール」ボタンクリック時
    private void OnRerollClicked()
    {
        if (_step == 2) _step = 3;
    }

    // 「決定」ボタンクリック時
    private void OnSubmitClicked()
    {
        if (_step == 3) _step = 4;
    }

    // 3Dダイスの上に指アイコンを表示するアニメーション
    private IEnumerator Track3DDiceFingerRoutine(Transform targetDice)
    {
        Camera cam = Camera.main;
        var finger = _tutorialGuide.GetComponentInChildren<RectTransform>(true);

        while (_step == 1 && targetDice != null)
        {
            if (cam != null && finger != null)
            {
                Vector3 screenPos = cam.WorldToScreenPoint(targetDice.position + Vector3.up * 0.8f);
                finger.position = screenPos;
            }
            yield return null;
        }
    }

    // イカサマボタンを一括非表示
    private void SetCheatButtonsActive(bool isActive)
    {
        if (_cheatRerollButton != null) _cheatRerollButton.gameObject.SetActive(isActive);
        if (_cheatFlipButton != null) _cheatFlipButton.gameObject.SetActive(isActive);
        if (_cheatSetButton != null) _cheatSetButton.gameObject.SetActive(isActive);
        if (_cheatText != null) _cheatText.gameObject.SetActive(isActive);
    }
}
