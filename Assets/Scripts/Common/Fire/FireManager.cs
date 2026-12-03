using System;
using UnityEngine;

/// <summary>
/// 火に関する管理の窓口（MonoBehaviour）。Inspectorの設定を受け取り、役割ごとのクラスを組み立てて、毎フレームの順番を決める
///   ・FireRegistry ＝ 火の登録・取得
///   ・FireStateBinder ＝ Stateの変更を火とLightへ配る
///   ・FireInputHandler ＝ マウス操作（固定・追従モード・選択中の火の移動）
///   ・LostChildFollowLink ＝ 迷子へ追従先を渡す
///   ・FireRadialMenuBinder ＝ ラジアルメニューとの連携
///   ・MorphManager ＝ 木霊量・特殊木霊に応じた、火の進化・退化
/// Stateの取得・変更はすべてTypeManager経由で行う
/// </summary>
public class FireManager : MonoBehaviour
{
    [Header("Fires")]
    [Tooltip("シーンに置いてある火。所持している色だけ登録される")]
    [SerializeField] private FireController[] _sceneFires;
    [Tooltip("ステージ開始時にラジアルへ登録済みの火。これ以外の色は、焚き木に火をつけるまで非表示で待機する")]
    [SerializeField] private FireColor[] _initialColor = { FireColor.Red };
    [Tooltip("ステージ開始時にラジアルで選択済みにする火（初期登録の色の中から選ぶ）")]
    [SerializeField] private  FireColor _initialSelectColor = FireColor.Red;

    [Header("RadialMenu")]
    [SerializeField] private RadialMenu _radialMenu;
    [Tooltip("ラジアルの外周8マスに置く火。真上が0番目で時計回り（離・坤・兌・乾・坎・艮・震・巽）。Noneのマスは、何も選ばずに閉じるマス")]
    [SerializeField]
    private FireColor[] _radialSlotColors =
     {
        FireColor.Red,
        FireColor.Magenta,
        FireColor.Blue,
        FireColor.Cyan,
        FireColor.None,
        FireColor.White,
        FireColor.Green,
        FireColor.Yellow,
    };

    [Header("Light")]
    [Tooltip("火に付属するLightを管理する。明るさレベルごとの光量は全ての火で共通で、ここで設定する")]
    [SerializeField] private LightManager _lightManager;

    [Header("Effect")]
    [Tooltip("FireColorごとのEffectの色。Effect本体は、FireStateDataが持つ")]
    [SerializeField] private FireEffectCatalog _effectCatalog;

    [Header("Morph")]
    [Tooltip("全てのFireStateData。木霊量に応じた進化先・退化先の検索に使う")]
    [SerializeField] private FireStateCatalog _stateCatalog;

    [Header("Darkness")]
    [Tooltip("迷子の周りの暗さの判定設定。暗いと迷子は追従しなくなる")]
    [SerializeField] private DarknessConfig _darknessConfig = new DarknessConfig();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // 追加: Contextで木霊を渡すための設定（仮UIができたら外す）
    [Header("Debug Kodama")]
    [Tooltip("Contextで木霊を渡す先の火")]
    [SerializeField] private FireColor _debugTargetColor = FireColor.Red;
    [SerializeField, Min(1)] private int _debugKodamaAmount = 10;
    [SerializeField] private SpecialKodamaKind _debugSpecialKind = SpecialKodamaKind.KitsuneKodama;

#endif

    private TypeManager _typeManager;
    private LostChildController _lostChild;
    private FireInventory _fireInventory;
    private FireRegistry _registry;
    private FireStateBinder _stateBinder;
    private FireInputHandler _inputHandler;
    private LostChildFollowLink _followLink;
    private FireRadialMenuBinder _radialMenuBinder;
    private MorphManager _morph;
    private KodamaSupplier _kodamaSupplier;
    private DarknessSensor _darkness;
    private DarkDamageReaction _darkDamage;
    private bool _isInitialized;

    /// <summary>ラジアルのMenu項目が選ばれたときに通知する（Menu画面を開く側が購読する）</summary>
    public event Action OnMenuRequested;

    public FireInventory fireInventory => _fireInventory;

    /// <summary>迷子の周りの暗さの検知（暗いときの処理はAddReactionで追加できる）</summary>
    public DarknessSensor darkness => _darkness;

    #region Initialize
    /// <summary>
    /// InitializeManagerから一度だけ呼ぶ。hitWorld: 全員で共有する当たり判定の世界 / kodamaStock: 火が突進で消費する木霊
    /// </summary>
    public void Initialize(TypeManager typeManager, InputManager inputManager, LostChildController lostChild, Camera mainCamera, HitWorld hitWorld, int initialKodama)
    {
        if (typeManager == null || inputManager == null || lostChild == null || mainCamera == null || hitWorld == null
            || _radialMenu == null || _lightManager == null || _effectCatalog == null || _stateCatalog == null)
        {
            //AI
            //どれがNullか分かるようにする（ここで止まると、火は1つも登録されず、出現しない）
            Debug.LogError("[FireManager] Initialize : Reference is Null!!! 初期化を中止したので火は出ません。Null = "
                + (typeManager == null ? "typeManager " : "")
                + (inputManager == null ? "inputManager " : "")
                + (lostChild == null ? "lostChild " : "")
                + (mainCamera == null ? "mainCamera " : "")
                + (hitWorld == null ? "hitWorld " : "")
                + (_radialMenu == null ? "_radialMenu(Inspector) " : "")
                + (_lightManager == null ? "_lightManager(Inspector) " : "")
                + (_effectCatalog == null ? "_effectCatalog(Inspector) " : "")
                + (_stateCatalog == null ? "_stateCatalog(Inspector) " : ""));
            return;
        }

        _typeManager = typeManager;
        _lostChild = lostChild;

        _fireInventory = new FireInventory();
        _fireInventory.Initialize(_initialColor);
        _lightManager.Initialize();
        _lightManager.SetDarkThreshold(_darknessConfig.DarkThreshold);

        //迷子の周りの明るさを検知する。明るいと停止、暗いとダメージ。やりたいことが増えたら、ここにReactionを足す
        _darkness = new DarknessSensor(_lostChild.transform, _lightManager.GetLightLevelAt, _darknessConfig);
        _darkness.AddBrightReaction(new StopFollowReaction(_lostChild));
        _darkDamage = new DarkDamageReaction(_lostChild, _darknessConfig);
        _darkness.AddReaction(_darkDamage);

        _registry = new FireRegistry(_typeManager, _lightManager, mainCamera, hitWorld, _lostChild,initialKodama, _effectCatalog);   //木霊は火ごとに持つ。kodamaStockの量は「各火が最初に持つ量」として使う
        _stateBinder = new FireStateBinder(_typeManager, _registry, _lightManager);
        _inputHandler = new FireInputHandler(_typeManager, inputManager, _registry);
        _followLink = new LostChildFollowLink(_typeManager, _registry, _lostChild, _darkness);
        _morph = new MorphManager(_typeManager, _registry, _stateCatalog);
        _kodamaSupplier = new KodamaSupplier(_lostChild.KodamaStack,_lostChild.KodamaConsume);
        _isInitialized = true;

        RegisterInitialFires();
        HideUnownedFires();
        SelectInitialFire();

        // 変更後
        _radialMenu.Initialize();
        _radialMenuBinder = new FireRadialMenuBinder();
        _radialMenuBinder.Initialize(_radialMenu, _typeManager, _fireInventory, this, _radialSlotColors);
    }

    //初期装備の火を登録する。所持している色だけ登録される
    private void RegisterInitialFires()
    {
        if (_sceneFires == null)
        {
            return;
        }

        for (int i = 0; i < _sceneFires.Length; i++)
        {
            if (_sceneFires[i] != null && _fireInventory.Has(_sceneFires[i].Color))
            {
                _registry.Register(_sceneFires[i]);
            }
        }
    }

    //ステージ開始時に、指定した火（通常は赤）を選択済みにする。これで迷子の追従先も決まる
    private void SelectInitialFire()
    {
        if (_initialSelectColor != FireColor.None)
        {
            ToggleSelectFire(_initialSelectColor);
        }
    }
    #endregion

    #region Public
    /// <summary>
    /// 火を新しく獲得したときに呼ぶ。所持リストへ追加し、ラジアルのその火のマスが選べるようになる
    /// </summary>
    public bool AcquireFire(FireController fire)
    {
        if (!_isInitialized || fire == null)
        {
            Debug.LogError("[FireManager] AcquireFire : Not initialized or fire is Null!!! ");
            return false;
        }

        if (!_fireInventory.TryAdd(fire.Color))
        {
            Debug.LogWarning($"[FireManager] AcquireFire : {fire.Color} is already owned!!");
            return false;
        }

        _registry.Register(fire);
        _morph.MarkDirty();   //新しい火も、今の木霊量で判定する
        return true;
    }

    /// <summary>
    /// ラジアルメニューで火が選ばれたときに呼ぶ（選択中の火をもう一度選ぶと選択解除）
    /// </summary>
    public void ToggleSelectFire(FireColor color)
    {
        if (!_registry.Has(color))
        {
            Debug.LogWarning($"[FireManager] ToggleSelectFire : {color} is not registered!!");
            return;
        }

        _typeManager.ToggleSelectFire(color);
    }

    /// <summary>
    /// ラジアルメニューを開いた・閉じたときに呼ぶ（開いている間、選択中の火は停止する）
    /// </summary>
    public void SetRadialOpen(bool isOpen)
    {
        _typeManager.SetRadialOpen(isOpen);
    }

    /// <summary>
    /// 指定した地点の光量（0-15）。所持している全ての火のうち、最も明るい値を返す
    /// </summary>
    public float GetLightLevelAt(Vector3 point)
    {
        return _lightManager.GetLightLevelAt(point);
    }

    /// <summary>
    /// ラジアルのMenu項目が選ばれたときに呼ぶ。Menu画面を開く依頼を通知する
    /// </summary>
    public void RequestMenu()
    {
        Debug.Log("[FireManager] RequestMenu : Menu is requested");
        OnMenuRequested?.Invoke();
    }

    /// <summary>
    /// ラジアルで選択中の火が、特殊木霊を取れるか
    /// 神社のインタラクトできるか・特殊木霊アイテムを拾えるかの判定に使う（すでに持っていれば、false）
    /// </summary>
    public bool CanAcquireSpecialKodama()
    {
        return _isInitialized
            && _registry.TryGet(_typeManager.SelectedColor, out FireController fire)
            && fire.CanAcquireSpecialKodama;
    }

    /// <summary>
    /// ラジアルで選択中の火に、特殊木霊を渡す。取れなければfalse
    /// 成功したら、MorphManagerが次のフレームで進化を判定する
    /// </summary>
    public bool TryAcquireSpecialKodama(SpecialKodamaKind type)
    {
        if (!_isInitialized
            || !_registry.TryGet(_typeManager.SelectedColor, out FireController fire)
            || !fire.TryAcquireSpecialKodama(type))
        {
            return false;
        }

        _morph.MarkDirty();
        return true;
    }

    public int SupplyKodama(FireColor color,SpecialKodamaKind kind = SpecialKodamaKind.None, int amount = 1)
    {
        Debug.Log($"[FireManager] SupplyKodama : Kind{ kind}");
        return _isInitialized && _registry.TryGet(color, out FireController fire)
             ? _kodamaSupplier.Supply(fire, kind, amount)
             : 0;
    }

    public bool TryGetFire(FireColor color, out FireController fire)
    {
        fire = null;
        return _isInitialized && _registry.TryGet(color, out fire);
    }

    /// <summary>
    /// 焚き木に火がついたときに呼ぶ（FireManagerから）
    /// シーンで待機している同じ色の火を、所持リストに加え、位置と形を与えて有効にする（ラジアルのその火のマスが選べるようになる）
    /// </summary>
    public bool TryLightFire(FireColor color, FireKind kind, Vector3 position)
    {
        if(!_isInitialized)
        {
            return false;
        }

        FireController fire = FindSceneFire(color);
        if (fire == null)
        {
            Debug.LogWarning($"[FireManager] TryLightFire : {color} is not in SceneFire");
            return false;
        }

        //登録（初期化）と位置・形の設定、非表示の内に済ませてから有効にする
        if(!AcquireFire(fire))
        {
            return false;
        }

        fire.Teleport(position);
        _morph.TrySetKind(color, kind);
        fire.gameObject.SetActive(true);
        return true;
    }

    #endregion

    #region Private
    //火のAIを進める。迷子の座標を中心に渡す（動いてよいかの判定は各火が行う）
    private void TickFires()
    {
        Vector3 center = _lostChild.transform.position;
        for (int i = 0; i < _registry.all.Count; i++)
        {
            _registry.all[i].Tick(center);
        }
    }

    //所持していない火は、焚き木に火が付くまで非表示にしておく
    private void HideUnownedFires()
    {
        if (_sceneFires == null)return;
        for (int i = 0; i < _sceneFires.Length; i++)
        {
            if (_sceneFires[i] != null && !_fireInventory.Has(_sceneFires[i].Color))
            {
                _sceneFires[i].gameObject.SetActive(false);
            }
        }
    }

    private FireController FindSceneFire(FireColor color)
    {
        if (_sceneFires == null) return null;
        for (int i = 0; i < _sceneFires.Length; i++)
        {
            if (_sceneFires[i] != null && _sceneFires[i].Color == color)
            {
                return _sceneFires[i];
            }
        }
        return null;
    }

    #region UnityLifeCycle
    private void Update()
    {
        if (!_isInitialized)
        {
            return;
        }

        _inputHandler.Tick();            //選択中の火のマウス追従
        _darkness.Tick();                //迷子の周りの暗さの判定
        _darkDamage.Tick(Time.deltaTime);//暗い間のダメージ
        _followLink.Tick();              //迷子へ追従先を渡す
        _lostChild.UpdateCombat();       //火が迷子の索敵結果を読むので、火のTickより先に更新する
        _morph.Tick();                   //木霊量・特殊木霊に応じて、進化・退化を判定する
        TickFires();
    }

    private void OnDestroy()
    {
        _radialMenuBinder?.Dispose();
        _followLink?.Dispose();
        _inputHandler?.Dispose();
        _stateBinder?.Dispose();
        _morph?.Dispose();
        _registry?.Dispose();
    }
    #endregion

    #region Debug

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    //コンテキストメニュー（FireManagerのコンポーネントの右上「:」）で、特殊木霊の取得をテストする
    [ContextMenu("GetKitsunebi")] private void DebugGetKitsunebi() => DebugGet(SpecialKodamaKind.KitsuneKodama);
    [ContextMenu("GetKakurebi")] private void DebugGetKakurebi() => DebugGet(SpecialKodamaKind.KakureKodama);
    [ContextMenu("GetOnibi")] private void DebugGetOnibi() => DebugGet(SpecialKodamaKind.OniKodama);

    private void DebugGet(SpecialKodamaKind type)
    {
        if (!_isInitialized)
        {
            Debug.LogWarning("[FireManager] DebugGet : Not initialized (Play mode only)");
            return;
        }

        Debug.Log(TryAcquireSpecialKodama(type)
            ? $"[FireManager] DebugGet : {_typeManager.SelectedColor} got {type}"
            : $"[FireManager] DebugGet : cannot acquire {type} (no selected fire or already has one)");
    }

    //迷子の通常木霊を、Amountの分だけ増やす
    [ContextMenu("LostChild AddNormal")]
    private void DebugAddNormal()
    {
        if (!_isInitialized)
        {
            return;
        }

        _lostChild.KodamaStack.Add(SpecialKodamaKind.None, _debugKodamaAmount);
        DebugLogKodama();
    }

    //迷子の特殊木霊を、1つ増やす
    [ContextMenu("LostChild AddSpecial")]
    private void DebugAddSpecial()
    {
        if (!_isInitialized)
        {
            return;
        }

        _lostChild.KodamaStack.Add(_debugSpecialKind);
        DebugLogKodama();
    }

    //迷子の通常木霊を、対象の火へ渡す
    [ContextMenu("Supply Normal")]
    private void DebugSupplyNormal()
    {
        if (!_isInitialized)
        {
            return;
        }

        int supplied = SupplyKodama(_debugTargetColor, amount: _debugKodamaAmount);
        Debug.Log($"[FireManager] DebugSupplyNormal : {_debugTargetColor} + {supplied}");
        DebugLogKodama();
    }

    //迷子の特殊木霊を、対象の火へ渡す
    [ContextMenu("Supply Special")]
    private void DebugSupplySpecial()
    {
        if (!_isInitialized)
        {
            return;
        }

        int result = SupplyKodama(_debugTargetColor, _debugSpecialKind);
        Debug.Log($"[FireManager] DebugSupplySpecial : {_debugTargetColor} {_debugSpecialKind} = {result != 0}");
        DebugLogKodama();
    }

    //迷子と、全ての火の木霊の量をログに出す
    [ContextMenu("Log Kodama")]
    private void DebugLogKodama()
    {
        if (!_isInitialized)
        {
            return;
        }

        KodamaStack stack = _lostChild.KodamaStack;
        Debug.Log($"[FireManager] LostChild : normal = {stack.NormalCount}, {_debugSpecialKind} = {stack.GetSpecialCount(_debugSpecialKind)}");
        for (int i = 0; i < _registry.all.Count; i++)
        {
            FireController fire = _registry.all[i];
            int count = fire.KodamaStack != null ? fire.KodamaStack.NormalCount : 0;
            Debug.Log($"[FireManager] {fire.Color} : kind = {fire.Data.FireKind}, normal = {count}, special = {fire.SpecialKodama}");
        }
    }
#endif
#endregion

#endregion


}