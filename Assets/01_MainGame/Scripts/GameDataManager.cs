using UnityEngine;
using System.Collections.Generic;
using UnityEditor.ShaderKeywordFilter;

// ※デバッグ用
[System.Serializable]
public class DebugDiceSlot
{
    public string SlotName = "ダイス";
    public DiceType Type = DiceType.Nomal;
    public SealType Face1 = SealType.None;
    public SealType Face2 = SealType.None;
    public SealType Face3 = SealType.None;
    public SealType Face4 = SealType.None;
    public SealType Face5 = SealType.None;
    public SealType Face6 = SealType.None;
}

public class GameDataManager : MonoBehaviour
{
    // ===== フィールド =====
    public static GameDataManager _instance;

    [Header("デバッグ用")]
    [SerializeField] private bool _useDebugSetup = false;
    [SerializeField]
    private List<DebugDiceSlot> _debugDiceSlots =
        new List<DebugDiceSlot>()
        {
            new DebugDiceSlot{SlotName = "ダイス 1"},
            new DebugDiceSlot{SlotName = "ダイス 2"},
            new DebugDiceSlot{SlotName = "ダイス 3"},
            new DebugDiceSlot{SlotName = "ダイス 4"},
            new DebugDiceSlot{SlotName = "ダイス 5"}
        };
    public bool UseDebugSetup => _useDebugSetup;

    [Header("初期設定")]
    public int MaxCoins = 999;
    public int Coins = 5;
    public int MaxCheats = 5;

    [Header("チュートリアル設定")]
    public bool IsTutorialEnabled = false;
    public bool HasCompletedCheatTutorial = false;

    [Header("ダイス編成")]
    public List<Dice> PlayerDiceList = new List<Dice>();

    [Header("進行度")]
    public int CurrentStageIndex = 0;

    [Header("パッシブアイテム")]
    public List<PassiveType> AcquiredPassive = new List<PassiveType>();
    [SerializeField] private Sprite _iconDiceCup;
    [SerializeField] private Sprite _iconGoldCard;
    [SerializeField] private Sprite _iconMagicianSet;
    [SerializeField] private Sprite _iconMetalDetector;
    [SerializeField] private Sprite _iconPlatinumBank;
    [SerializeField] private Sprite _iconShowdownMedal;
    [SerializeField] private Sprite _iconVipCard;

    [Header("エンチャントシール")]
    [SerializeField] private Sprite _sealIconAsymmetry;
    [SerializeField] private Sprite _sealIconBlaze;
    [SerializeField] private Sprite _sealIconFrost;
    [SerializeField] private Sprite _sealIconGamble;
    [SerializeField] private Sprite _sealIconLegion;
    [SerializeField] private Sprite _sealIconMaverick;
    [SerializeField] private Sprite _sealIconSpark;
    [SerializeField] private Sprite _sealIconSymmetry;
    [SerializeField] private Sprite _sealIconTreasure;

    [Header("ダイス用テクスチャ")]
    [SerializeField] private Texture2D _normalDiceTexture;
    [SerializeField] private Texture2D _oddDiceTexture;
    [SerializeField] private Texture2D _evenDiceTexture;
    [SerializeField] private Texture2D _hirollerDiceTexture;
    [SerializeField] private Texture2D _lowrollerDiceTexture;
    [SerializeField] private Texture2D _straightDiceTexture;

    [Header("ショップアイテム")]
    [SerializeField] private Sprite _diceIconEven;
    [SerializeField] private Sprite _diceIconHiroller;
    [SerializeField] private Sprite _diceIconLowroller;
    [SerializeField] private Sprite _diceIconNomal;
    [SerializeField] private Sprite _diceIconOdd;
    [SerializeField] private Sprite _diceIconStraight;

    [Header("ダイス各面画像")]
    [SerializeField] private Sprite[] _evenDiceFaces = new Sprite[6];
    [SerializeField] private Sprite[] _hirollerDiceFaces = new Sprite[6];
    [SerializeField] private Sprite[] _lowrollerDiceFaces = new Sprite[6];
    [SerializeField] private Sprite[] _nomalDiceFaces = new Sprite[6];
    [SerializeField] private Sprite[] _oddDiceFaces = new Sprite[6];
    [SerializeField] private Sprite[] _straightDiceFaces = new Sprite[6];

    public BossTraitType CurrentFinalBossTrait = BossTraitType.None;

    public bool HasSetupInitialSeals = false;  // 初期シール貼り終えたかフラグ

    public readonly List<StageData> StageRoute = new List<StageData>()
    {
        // Stage 1
        new StageData { StageName = "取り立て屋のしたっぱ", Type = StageType.Battle, TargetQuota = 300, MaxTurns = 3, BossTrait = BossTraitType.None },
        // Stage 2
        new StageData { StageName = "ベテラン取り立て屋", Type = StageType.Battle, TargetQuota = 600, MaxTurns = 3, BossTrait = BossTraitType.None },
        // Shop 1
        new StageData { StageName = "カジノショップ", Type = StageType.Shop },
        // Stage 3 (中ボス)     
        new StageData { StageName = "用心棒【中ボス】", Type = StageType.Battle, TargetQuota = 1000, MaxTurns = 4, BossTrait = BossTraitType.ScoreMinus50 },
        // Stage 4
        new StageData { StageName = "エリート取り立て屋", Type = StageType.Battle, TargetQuota = 2500, MaxTurns = 4, BossTrait = BossTraitType.None },
        // Stage 5
        new StageData { StageName = "取り立てロボ", Type = StageType.Battle, TargetQuota = 4000, MaxTurns = 5, BossTrait = BossTraitType.None },
        // Stage 6
        new StageData { StageName = "ボスの右腕【中ボス】",Type = StageType.Battle,TargetQuota = 8000,MaxTurns = 5,BossTrait = BossTraitType.Fee75Percent},
        //Shop 2
        new StageData { StageName = "裏カジノショップ", Type = StageType.Shop },
        // Stage 7 (ラスボス)
        new StageData { StageName = "魔王城ボス", Type = StageType.Battle, TargetQuota = 15000, MaxTurns = 6, BossTrait = BossTraitType.None }
    };

    // ===== プロパティ =====
    // どのシーンを再生しても自動生成される
    public static GameDataManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<GameDataManager>();

                if (_instance == null)
                {
                    GameObject obj = new GameObject("[PersistentGameManager]");
                    _instance = obj.AddComponent<GameDataManager>();
                    DontDestroyOnLoad(obj);
                }
            }

            return _instance;
        }
    }

    // ===== Unityメッセージ =====
    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeNewGameData();
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
            return;
        }
    }

    // ===== メソッド =====
    public void InitializeNewGameData()
    {
        Coins = MaxCoins;
        CurrentStageIndex = 0;
        AcquiredPassive.Clear();
        PlayerDiceList.Clear();

        BossTraitType[] traits =
        {
            BossTraitType.DisableOdd,
            BossTraitType.DisableEven,
            BossTraitType.DisableHighHand,
            BossTraitType.HalfPair
        };
        CurrentFinalBossTrait = traits[Random.Range(0, traits.Length)];

        // シールデザインデバッグ用（確認終わったらelseの中以外消す）
        if (_useDebugSetup && _debugDiceSlots != null && _debugDiceSlots.Count >= 5)
        {
            HasSetupInitialSeals = true;
            for (int i = 0; i < 5; i++)
            {
                var slot = _debugDiceSlots[i];
                var dice = new Dice(slot.Type);

                if (slot.Face1 != SealType.None) dice.AttachSeal(1, slot.Face1);
                if (slot.Face2 != SealType.None) dice.AttachSeal(2, slot.Face2);
                if (slot.Face3 != SealType.None) dice.AttachSeal(3, slot.Face3);
                if (slot.Face4 != SealType.None) dice.AttachSeal(4, slot.Face4);
                if (slot.Face5 != SealType.None) dice.AttachSeal(5, slot.Face5);
                if (slot.Face6 != SealType.None) dice.AttachSeal(6, slot.Face6);

                PlayerDiceList.Add(dice);
            }
        }
        else
        {
            HasSetupInitialSeals = false;
            for (int i = 0; i < 5; i++)
            {
                PlayerDiceList.Add(new Dice(DiceType.Nomal));
            }
        }

        IsTutorialEnabled = false;
        HasCompletedCheatTutorial = !IsTutorialEnabled;
    }

    public StageData GetCurrentStageData()
    {
        if (CurrentStageIndex >= 0 && CurrentStageIndex < StageRoute.Count)
        {
            StageData stage = StageRoute[CurrentStageIndex];

            if (CurrentStageIndex == StageRoute.Count - 1) stage.BossTrait = CurrentFinalBossTrait;

            return stage;
        }
        return null;
    }

    // パッシブアイテムを持っているか判定する
    public bool HasPassive(PassiveType type)
    {
        return AcquiredPassive != null && AcquiredPassive.Contains(type);
    }

    // パッシブアイテム画像を取得
    public Sprite GetPassiveIcon(PassiveType type)
    {
        switch (type)
        {
            case PassiveType.DiceCup: return _iconDiceCup;
            case PassiveType.GoldCard: return _iconGoldCard;
            case PassiveType.MagicianSet: return _iconMagicianSet;
            case PassiveType.MetalDerector: return _iconMetalDetector;
            case PassiveType.PlatinumBank: return _iconPlatinumBank;
            case PassiveType.ShowdownMedal: return _iconShowdownMedal;
            case PassiveType.VipCard: return _iconVipCard;
            default: return null;
        }
    }

    // シール画像を取得
    public Sprite GetSealIcon(SealType type)
    {
        switch (type)
        {
            case SealType.Asymmetry: return _sealIconAsymmetry;
            case SealType.Blaze: return _sealIconBlaze;
            case SealType.Frost: return _sealIconFrost;
            case SealType.Gamble: return _sealIconGamble;
            case SealType.Legion: return _sealIconLegion;
            case SealType.Maverick: return _sealIconMaverick;
            case SealType.Spark: return _sealIconSpark;
            case SealType.Symmetry: return _sealIconSymmetry;
            case SealType.Treasure: return _sealIconTreasure;
            default: return null;
        }
    }

    // ダイステクスチャを取得
    public Texture2D GetDiceTexture(DiceType type)
    {
        switch (type)
        {
            case DiceType.Even: return _evenDiceTexture;
            case DiceType.HighRoller: return _hirollerDiceTexture;
            case DiceType.LowRoller: return _lowrollerDiceTexture;
            case DiceType.Odd: return _oddDiceTexture;
            case DiceType.Straight: return _straightDiceTexture;
            default: return _normalDiceTexture;
        }
    }

    // ダイス画像（ショップ）を取得
    public Sprite GetDiceIcon(DiceType type)
    {
        switch (type)
        {
            case DiceType.Even: return _diceIconEven;
            case DiceType.HighRoller: return _diceIconHiroller;
            case DiceType.LowRoller: return _diceIconLowroller;
            case DiceType.Odd: return _diceIconOdd;
            case DiceType.Straight: return _diceIconStraight;
            default: return _diceIconNomal;
        }
    }

    // 各ダイス各面の画像を取得（スコア詳細で使用）
    public Sprite GetDiceFaceSprite(DiceType type, int faceVal)
    {
        int index = Mathf.Clamp(faceVal - 1, 0, 5);
        Sprite[] targetArray = null;

        switch (type)
        {
            case DiceType.Even: targetArray = _oddDiceFaces; break;
            case DiceType.HighRoller: targetArray = _hirollerDiceFaces; break;
            case DiceType.LowRoller: targetArray = _lowrollerDiceFaces; break;
            case DiceType.Odd: targetArray = _oddDiceFaces; break;
            case DiceType.Straight: targetArray = _straightDiceFaces; break;
            case DiceType.Nomal:
            default:
                targetArray = _nomalDiceFaces; break;
        }

        if (targetArray != null &&
            index < targetArray.Length &&
            targetArray[index] != null)
        {
            return targetArray[index];
        }

        return null;
    }
}
