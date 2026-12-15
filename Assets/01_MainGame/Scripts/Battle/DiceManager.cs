using UnityEngine;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using UnityEditor.ShaderKeywordFilter;
using Unity.VisualScripting;




#if UNITY_EDITOR
using UnityEditor;
using System.Reflection;
#endif

public class DiceManager : MonoBehaviour
{
    // ===== フィールド =====
    [Header("参照")]
    [SerializeField] private BattleManager _battleManager;
    [SerializeField] private CheatingManager _cheatingManager;
    [SerializeField] private DiceCupView _diceCup;

    [Header("3Dダイスの表示オブジェクト")]
    [SerializeField] private List<DiceView3D> _diceViews = new List<DiceView3D>();

    [Header("設定")]
    [SerializeField] private int _maxRerollCount = 2;   // 最大リロール可能回数

    [Header("状態")]
    public bool IsWaitingForThrow = false;      // 投げるボタンフラグ

    [Header("ダイスタイプ")]
    [SerializeField]
    private List<DiceType> _initialDiceTypes = new List<DiceType>()
    {
        DiceType.Nomal,
        DiceType.Nomal,
        DiceType.Nomal,
        DiceType.Nomal,
        DiceType.Nomal
    };

    [Header("エリア整列管理")]
    // -1は空欄
    [SerializeField] private int[] _keepSlots = new int[5] { -1, -1, -1, -1, -1 };
    [SerializeField] private int[] _rerollSlots = new int[5] { -1, -1, -1, -1, -1 };

    [Header("確認用")]
    public List<Dice> DiceList = new List<Dice>();
    public int RemainingRerolls;   // 残リロール
    public bool IsTurnActive;

    // ===== プロパティ =====
    public bool IsAnyDiceRolling
    {
        get
        {
            if (_diceViews == null) return false;
            return _diceViews.Exists(v => v != null && v.IsRolling);
        }
    }

    // ===== Unityメッセージ =====
    private void Awake()
    {
        if (GameDataManager.Instance != null)
        {
            DiceList = GameDataManager.Instance.PlayerDiceList;
        }
        else
        {
            // 5つのダイスを作成
            DiceList.Clear();
            for (int i = 0; i < 5; i++)
            {
                DiceType type = (1 < _initialDiceTypes.Count) ? _initialDiceTypes[i] : DiceType.Nomal;
                DiceList.Add(new Dice(type));
            }
        }
    }

    // ===== メソッド =====
    public void StartNewTurn()
    {
        if (_cheatingManager != null) _cheatingManager.OnNewTurnStarted();

        // キープ・リロールエリアを初期化
        for (int i = 0; i < 5; i++)
        {
            _keepSlots[i] = -1;
            _rerollSlots[i] = -1;
        }

        int maxRerolls = (GameDataManager.Instance != null && GameDataManager.Instance.HasPassive(PassiveType.DiceCup)) ? 4 : _maxRerollCount;
        RemainingRerolls = maxRerolls;
        IsTurnActive = true;
        IsWaitingForThrow = false;

        UpdateAllDiceVisuals();

        Vector3 cupRestPos = (_diceCup != null) ? _diceCup.RestPosition : new Vector3(8f, 0.5f, 0f);

        List<DiceView3D> rollDices = new List<DiceView3D>();

        // ダイスをカップに投入
        for (int i = 0; i < DiceList.Count; i++)
        {
            DiceList[i].Reset();
            DiceList[i].Roll();

            if (i < _diceViews.Count && _diceViews[i] != null)
            {
                _diceViews[i].DropIntoCup(cupRestPos, i);
                rollDices.Add(_diceViews[i]);
            }
        }

        // 投入後持ち上げて振る
        if (_diceCup != null) _diceCup.AnimeteLiftAndShake(() => IsWaitingForThrow = true);

        // ジャラジャラ音を再生
        if (SoundManager.Instance != null) SoundManager.Instance.StartDiceShake();
    }

    // リロール（キープされていないダイスだけ振り直す）
    public void Reroll()
    {
        if (!IsTurnActive) return;

        if (RemainingRerolls <= 0) return;

        RemainingRerolls--;

        for (int i = 0; i < DiceList.Count; i++)
        {
            // キープされていないダイスだけ再計算＆リロール
            if (!DiceList[i].IsKept)
            {
                DiceList[i].Roll();

                if (i < _diceViews.Count && _diceViews[i] != null)
                {
                    float zOffset = (i % 2 == 0) ? 0.6f : -0.6f;
                    Vector3 spawnPos = new Vector3((i - 2) * 2.2f, 4.5f, zOffset);
                    _diceViews[i].Roll(DiceList[i].Value, spawnPos);
                }
            }
        }
    }

    // ダイスのキープ状態切り替え
    public void ToggleKeepDice(int index)
    {
        if (index < 0 || index >= DiceList.Count) return;

        bool currentlyKept = DiceList[index].IsKept;
        bool nextKept = !currentlyKept;

        DiceList[index].IsKept = nextKept;

        if (nextKept)
        {
            // リロールエリアにいた場合、そのスロットを空欄にする
            ClearFromSlots(_rerollSlots, index);

            // キープリストに追加
            int targetSlot = GetFirstEmptySlot(_keepSlots);
            if (targetSlot != -1)
            {
                _keepSlots[targetSlot] = index;
                _diceViews[index].MoveToDock(DiceZoneState.Kept, targetSlot);
            }
        }
        else
        {
            // リロールエリアにいた場合、そのスロットを空欄にする
            ClearFromSlots(_keepSlots, index);

            // リロールリストに追加
            int targetSlot = GetFirstEmptySlot(_rerollSlots);
            if (targetSlot != -1)
            {
                _rerollSlots[targetSlot] = index;
                _diceViews[index].MoveToDock(DiceZoneState.Reroll, targetSlot);
            }
        }
    }

    // 現在の出目で役を確定する
    public HandEvaluationResult SubmitHand()
    {
        if (!IsTurnActive)
        {
            return null;
        }

        // 5つのダイスの出目をリスト化
        List<int> currentValues = new List<int>();
        foreach (var dice in DiceList)
        {
            currentValues.Add(dice.Value);
        }

        // 役判定
        HandEvaluationResult result = HandEvaluator.Evaluate(currentValues);

        // ターン終了
        IsTurnActive = false;

        if (_battleManager != null)
        {
            _battleManager.OnHandSubmitted(result);
        }

        return result;
    }

    // イカサマ使用時のダイスの回転演出
    public void AnimateDiceCheat(int diceIndex, int newValue)
    {
        if (diceIndex >= 0 && diceIndex < _diceViews.Count && _diceViews[diceIndex] != null)
        {
            _diceViews[diceIndex].AnimateCheatFaceChange(newValue);
        }
    }

    // ダイスの色とシールの見た目をデータと同期する
    public void UpdateAllDiceVisuals()
    {
        for (int i = 0; i < DiceList.Count; i++)
        {
            if (i < _diceViews.Count && _diceViews[i] != null)
            {
                _diceViews[i].UpdateVisuals(DiceList[i]);
            }
        }
    }

    public void PrepareReroll()
    {
        if (!IsTurnActive || RemainingRerolls <= 0 || IsWaitingForThrow) return;

        RemainingRerolls--;
        IsWaitingForThrow = false;

        Vector3 cupRestPos = (_diceCup != null) ? _diceCup.RestPosition : new Vector3(8f, 0.5f, 0f);

        List<DiceView3D> rollDices = new List<DiceView3D>();
        int dropOrder = 0;

        // キープされていないダイスだけカップに入れる
        for (int i = 0; i < DiceList.Count; i++)
        {
            if (!DiceList[i].IsKept)
            {
                DiceList[i].Roll();
                if (i < _diceViews.Count && _diceViews[i] != null)
                {
                    _diceViews[i].DropIntoCup(cupRestPos, dropOrder);
                    rollDices.Add(_diceViews[i]);
                    dropOrder++;
                }
            }
        }

        // カップを持ち上げて振る
        if (_diceCup != null) _diceCup.AnimeteLiftAndShake(() => IsWaitingForThrow = true);

        // ジャラジャラ音を再生
        if (SoundManager.Instance != null) SoundManager.Instance.StartDiceShake();
    }

    public void ThrowDice()
    {
        if (!IsWaitingForThrow) return;
        IsWaitingForThrow = false;

        // ダイスを投下してカップを定位置に戻す
        if (_diceCup != null)
        {
            _diceCup.ThrowAndReturn(() =>
            {
                for (int i = 0; i < DiceList.Count; i++)
                {
                    if (!DiceList[i].IsKept && i < _diceViews.Count && _diceViews[i] != null)
                        _diceViews[i].ThrowFromCup(DiceList[i].Value, _diceCup.transform.position);
                }

            });
        }

        // ジャラジャラ音停止 + 投げる音を再生
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.StopDiceShake();
            SoundManager.Instance.PlaySE(SeType.DiceThrow);
        }
    }

    // 一番若い空きスロット探す
    private int GetFirstEmptySlot(int[] slots)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == -1) return i;
        }
        return 0;   // リストが埋まっている際のフォールバック
    }

    private void ClearFromSlots(int[] slots, int diceIndex)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == diceIndex)
            {
                slots[i] = -1;
                break;
            }
        }
    }

    // チュートリアル用：未キープダイスに出目を割り当て
    public void SetTutorialRerollValue(int[] rerollValues)
    {
        int valIdx = 0;
        for (int i = 0; i < DiceList.Count; i++)
        {
            if (!DiceList[i].IsKept && valIdx < rerollValues.Length)
            {
                DiceList[i].SetValueDirectly(rerollValues[valIdx]);
                valIdx++;
            }
        }
    }
}
