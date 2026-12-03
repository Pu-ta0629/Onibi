using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>ラジアルメニューの内側の2マス</summary>
public enum RadialInnerButton
{
    None = -1,
    Enhance = 0,    //強化（左）
    Settings = 1,   //設定（右）
}

/// <summary>
/// 八卦モデル（八角形）のラジアルメニュー。見た目と入力を担当する
/// Canvasの下のGameObjectに付け、見た目の値はInspectorで調整する。中のマスは、Initializeでコードから作る
///   外周8マス ＝ 火（下に状態の文字）・閉じる / 内側 ＝ 強化（左）・設定（右）/ 中央 ＝ 選択中の火
/// 右クリックを押している間だけ開き、離したときにマウスが乗っていたマスを通知する
/// どのマスに何を置くかは、FireRadialMenuBinderが決める
/// </summary>
public class RadialMenu : MonoBehaviour
{
    public const int SlotCount = 8;

    private const float HighlightScale = 1.1f;
    private const float LabelWidth = 120f;
    private const float DropletOffsetY = 12f;   //火の雫を、マスの中心からこれだけ上に置く
    private const float LabelGap = 2f;          //雫と文字の間

    /// <summary>開閉したときに通知する（trueで開いた、falseで閉じた）</summary>
    public event Action<bool> OnOpenChanged;

    /// <summary>外周のマスが選ばれたときに、マスの番号を通知する（真上が0番目、時計回り）</summary>
    public event Action<int> OnSlotSelected;

    /// <summary>内側（強化・設定）が選ばれたときに通知する</summary>
    public event Action<RadialInnerButton> OnInnerSelected;

    [Header("Shape")]
    [Tooltip("外周の半径（中心から八角形の辺まで。Canvas単位）")]
    [SerializeField, Range(100f, 600f)] private float _octagonRadius = 250f;
    [Tooltip("内側（強化・設定）の外側の半径。これより外が火のマス")]
    [SerializeField, Range(50f, 500f)] private float _ringRadius = 120f;
    [Tooltip("中央（選択中の火）の半径")]
    [SerializeField, Range(20f, 300f)] private float _centerRadius = 55f;
    [Tooltip("マスどうしの隙間(度)")]
    [SerializeField, Range(0f, 30f)] private float _gapAngle = 3f;
    [Tooltip("外周・内側・中央の、輪の間の隙間（Canvas単位）")]
    [SerializeField, Range(0f, 30f)] private float _ringGap = 4f;

    [Header("Color")]
    [Tooltip("全体の背景。Aで濃さを調整する（200くらい）")]
    [SerializeField] private Color _backgroundColor = new Color(0f, 0f, 0f, 200f / 255f);
    [SerializeField] private Color _normalColor;
    [SerializeField] private Color _highlightColor;

    [Header("Fire")]
    [Tooltip("外周のマスの、火の雫の大きさ（幅、高さ）")]
    [SerializeField] private Vector2 _dropletSize = new Vector2(26f, 44f);
    [Tooltip("中央の、選択中の火の雫の大きさ（幅、高さ）")]
    [SerializeField] private Vector2 _centerDropletSize = new Vector2(32f, 54f);
    [Tooltip("所持していない火の色（火の色に混ぜる。Aは濃さ）")]
    [SerializeField] private Color _lockedColor = new Color(0.4f, 0.4f, 0.4f, 0.35f);

    [Header("Label")]
    [Tooltip("日本語の入ったTextMeshProのフォント")]
    [SerializeField] private TMP_FontAsset _fontAsset;
    [Tooltip("火の下に出す、火の状態の文字の大きさ")]
    [SerializeField, Range(8f, 100f)] private float _fontSize = 22f;
    [Tooltip("強化・設定・閉の文字の大きさ")]
    [SerializeField, Range(8f, 100f)] private float _innerFontSize = 30f;
    [SerializeField] private Color _stateTextColor = Color.white;
    [SerializeField] private Color _innerTextColor = new Color(0.95f, 0.9f, 0.78f, 1f);
    [SerializeField] private Color _closeTextColor = new Color(0.6f, 0.6f, 0.6f, 1f);
    [SerializeField] private string _enhanceLabel = "強化";
    [SerializeField] private string _settingsLabel = "設定";
    [SerializeField] private string _closeLabel = "閉";

    private readonly OctagonSegmentGraphic[] _slotGraphics = new OctagonSegmentGraphic[SlotCount];
    private readonly DropletGraphic[] _slotDroplets = new DropletGraphic[SlotCount];
    private readonly TextMeshProUGUI[] _slotLabels = new TextMeshProUGUI[SlotCount];
    private readonly bool[] _isSelectable = new bool[SlotCount];
    private readonly OctagonSegmentGraphic[] _innerGraphics = new OctagonSegmentGraphic[2];   //0 = 強化、1 = 設定
    private readonly TextMeshProUGUI[] _innerLabels = new TextMeshProUGUI[2];

    private RectTransform _root;
    private RectTransform _canvasRect;
    private RectTransform _body;   //開いている間だけ表示する、中身の親
    private Camera _uiCamera;
    private OctagonSegmentGraphic _background;
    private OctagonSegmentGraphic _center;
    private DropletGraphic _centerDroplet;
    private int _hoverSlot = -1;
    private RadialInnerButton _hoverInner = RadialInnerButton.None;
    private bool _isOpen;
    private bool _isInitialized;

    public bool isOpen => _isOpen;

    #region Initialize
    /// <summary>
    /// FireManagerから一度だけ呼ぶ。マスをコードで作り、閉じた状態で始める
    /// </summary>
    public void Initialize()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[RadialMenu] Initialize : Canvas is Null!!! RadialMenuはCanvasの下に置いてください");
            return;
        }

        if (_centerRadius >= _ringRadius || _ringRadius >= _octagonRadius)
        {
            Debug.LogWarning($"[RadialMenu] Initialize : Radius must be center < ring < octagon. center = {_centerRadius}, ring = {_ringRadius}, octagon = {_octagonRadius}");
        }

        _root = (RectTransform)transform;
        canvas = canvas.rootCanvas;
        _canvasRect = (RectTransform)canvas.transform;

        //Overlayはnullのまま、それ以外はRender Cameraを使う
        if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            _uiCamera = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        }

        Build();
        _body.gameObject.SetActive(false);
        _isInitialized = true;
    }

    //背景・外周8マス・内側2マス・中央を作る
    private void Build()
    {
        float half = _gapAngle * 0.5f;
        float ringHalfGap = _ringGap * 0.5f;

        _body = CreateRect("Object_Body", _root);
        _background = CreateSegment("Object_Background", _body, 0f, 360f, 0f, _octagonRadius);

        for (int i = 0; i < SlotCount; i++)
        {
            float angle = i * OctagonSegmentGraphic.EdgeAngle;
            float edgeHalf = OctagonSegmentGraphic.EdgeAngle * 0.5f;
            OctagonSegmentGraphic slot = CreateSegment("Object_Slot", _body, angle - edgeHalf + half, angle + edgeHalf - half, _ringRadius + ringHalfGap, _octagonRadius);

            _slotGraphics[i] = slot;
            _slotDroplets[i] = CreateDroplet(slot.rectTransform, GetDropletPosition(i), _dropletSize);
            _slotDroplets[i].enabled = false;
            _slotLabels[i] = CreateLabel(slot.rectTransform, GetLabelPosition(i), _fontSize, _stateTextColor);
        }

        //内側。左が強化、右が設定
        float innerX = (_centerRadius + _ringRadius) * 0.5f;
        _innerGraphics[0] = CreateSegment("Object_Enhance", _body, 180f + half, 360f - half, _centerRadius + ringHalfGap, _ringRadius - ringHalfGap);
        _innerGraphics[1] = CreateSegment("Object_Settings", _body, half, 180f - half, _centerRadius + ringHalfGap, _ringRadius - ringHalfGap);
        _innerLabels[0] = CreateLabel(_innerGraphics[0].rectTransform, new Vector2(-innerX, 0f), _innerFontSize, _innerTextColor);
        _innerLabels[1] = CreateLabel(_innerGraphics[1].rectTransform, new Vector2(innerX, 0f), _innerFontSize, _innerTextColor);
        _innerLabels[0].text = _enhanceLabel;
        _innerLabels[1].text = _settingsLabel;

        //中央。選択中の火を出す
        _center = CreateSegment("Object_Center", _body, 0f, 360f, 0f, _centerRadius - ringHalfGap);
        _centerDroplet = CreateDroplet(_center.rectTransform, Vector2.zero, _centerDropletSize);
        _centerDroplet.enabled = false;

        ApplyColors();
    }

    private RectTransform CreateRect(string objectName, Transform parent)
    {
        GameObject child = new GameObject(objectName, typeof(RectTransform));
        child.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)child.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.one * _octagonRadius * 2.2f;
        return rect;
    }

    private OctagonSegmentGraphic CreateSegment(string objectName, Transform parent, float from, float to, float inner, float outer)
    {
        RectTransform rect = CreateRect(objectName, parent);
        OctagonSegmentGraphic segment = rect.gameObject.AddComponent<OctagonSegmentGraphic>();
        segment.Setup(from, to, inner, outer);
        return segment;
    }

    private DropletGraphic CreateDroplet(Transform parent, Vector2 position, Vector2 size)
    {
        RectTransform rect = CreateRect("Object_Droplet", parent);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        DropletGraphic droplet = rect.gameObject.AddComponent<DropletGraphic>();
        droplet.raycastTarget = false;
        return droplet;
    }

    private TextMeshProUGUI CreateLabel(Transform parent, Vector2 position, float fontSize, Color textColor)
    {
        RectTransform rect = CreateRect("Object_Label", parent);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(LabelWidth, fontSize * 1.5f);

        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (_fontAsset != null)
        {
            text.font = _fontAsset;
        }

        text.fontSize = fontSize;
        text.color = textColor;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }
    #endregion

    #region Public
    /// <summary>
    /// 外周のマスに火を置く。所持していない火は暗く表示して、選べなくする
    /// stateText: 火の下に出す、火の状態の文字
    /// </summary>
    public void SetSlotFire(int index, Color fireColor, bool isOwned, string stateText)
    {
        if (!_isInitialized || !IsValidSlot(index))
        {
            return;
        }

        _isSelectable[index] = isOwned;

        DropletGraphic droplet = _slotDroplets[index];
        droplet.enabled = true;
        droplet.color = isOwned ? fireColor : ToLockedColor(fireColor);

        TextMeshProUGUI label = _slotLabels[index];
        label.text = isOwned ? stateText : string.Empty;
        label.color = _stateTextColor;
        label.fontSize = _fontSize;
        label.rectTransform.anchoredPosition = GetLabelPosition(index);
    }

    /// <summary>
    /// 外周のマスに、文字だけを置く（閉じるマス）。選ぶと、何もせずに閉じる
    /// </summary>
    public void SetSlotClose(int index)
    {
        if (!_isInitialized || !IsValidSlot(index))
        {
            return;
        }

        _isSelectable[index] = true;
        _slotDroplets[index].enabled = false;

        TextMeshProUGUI label = _slotLabels[index];
        label.text = _closeLabel;
        label.color = _closeTextColor;
        label.fontSize = _innerFontSize;
        label.rectTransform.anchoredPosition = GetContentPosition(index);
    }

    /// <summary>
    /// 中央に、選択中の火を表示する。hasFire = false なら何も出さない
    /// </summary>
    public void SetActiveFire(bool hasFire, Color fireColor)
    {
        if (!_isInitialized)
        {
            return;
        }

        _centerDroplet.enabled = hasFire;
        if (hasFire)
        {
            _centerDroplet.color = fireColor;
        }
    }
    #endregion

    #region UnityLifeCycle
    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (!_isInitialized || mouse == null)
        {
            return;
        }

        var right = mouse.rightButton;
        Vector2 position = mouse.position.ReadValue();

        if (right.wasPressedThisFrame)
        {
            Open(position);
        }

        if (!_isOpen)
        {
            return;
        }

        if (right.isPressed)
        {
            UpdateSelection(position);
        }

        if (right.wasReleasedThisFrame)
        {
            Close();
        }
    }
    #endregion

    #region OpenClose
    private void Open(Vector2 screenPosition)
    {
        _isOpen = true;
        OnOpenChanged?.Invoke(true);

        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(_canvasRect, screenPosition, _uiCamera, out Vector3 world))
        {
            _root.position = world;
        }

        ApplyColors();   //再生中にInspectorで色を変えても、次に開いたときに反映する
        Highlight(-1, RadialInnerButton.None);
        _body.gameObject.SetActive(true);
    }

    //閉じて、マウスが乗っていたマスを通知する
    private void Close()
    {
        if (_hoverSlot >= 0)
        {
            OnSlotSelected?.Invoke(_hoverSlot);
        }
        else if (_hoverInner != RadialInnerButton.None)
        {
            OnInnerSelected?.Invoke(_hoverInner);
        }

        _isOpen = false;
        Highlight(-1, RadialInnerButton.None);
        _body.gameObject.SetActive(false);
        OnOpenChanged?.Invoke(false);
    }
    #endregion

    #region Selection
    //メニュー中心から見たマウスの位置で選択する。中央はDeadZone（未選択）
    private void UpdateSelection(Vector2 screenPosition)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screenPosition, _uiCamera, out Vector2 local))
        {
            return;
        }

        int slot = -1;
        RadialInnerButton inner = RadialInnerButton.None;
        float distance = OctagonSegmentGraphic.OctagonDistance(local);

        if (distance >= _ringRadius)
        {
            float angle = Mathf.Repeat(Mathf.Atan2(local.x, local.y) * Mathf.Rad2Deg, 360f);
            slot = Mathf.RoundToInt(angle / OctagonSegmentGraphic.EdgeAngle) % SlotCount;
            if (!_isSelectable[slot])
            {
                slot = -1;   //所持していない火は選べない
            }
        }
        else if (distance >= _centerRadius)
        {
            inner = local.x < 0f ? RadialInnerButton.Enhance : RadialInnerButton.Settings;
        }

        if (slot != _hoverSlot || inner != _hoverInner)
        {
            Highlight(slot, inner);
        }
    }

    //マウスが乗っているマスを、ハイライトの色にして少し大きくする
    private void Highlight(int slot, RadialInnerButton inner)
    {
        _hoverSlot = slot;
        _hoverInner = inner;

        for (int i = 0; i < SlotCount; i++)
        {
            SetHighlight(_slotGraphics[i], i == slot);
        }

        SetHighlight(_innerGraphics[0], inner == RadialInnerButton.Enhance);
        SetHighlight(_innerGraphics[1], inner == RadialInnerButton.Settings);
    }

    private void SetHighlight(OctagonSegmentGraphic graphic, bool isOn)
    {
        graphic.color = isOn ? _highlightColor : _normalColor;
        graphic.rectTransform.localScale = isOn ? Vector3.one * HighlightScale : Vector3.one;
    }

    private void ApplyColors()
    {
        _background.color = _backgroundColor;
        _center.color = _normalColor;
        Highlight(_hoverSlot, _hoverInner);
    }
    #endregion

    #region Private
    //マスの中心（外周の帯の真ん中）
    private Vector2 GetContentPosition(int slot)
    {
        float radius = (_ringRadius + _octagonRadius) * 0.5f;
        return OctagonSegmentGraphic.Direction(slot * OctagonSegmentGraphic.EdgeAngle) * radius;
    }

    private Vector2 GetDropletPosition(int slot)
    {
        return GetContentPosition(slot) + new Vector2(0f, DropletOffsetY);
    }

    //火の雫の、すぐ下
    private Vector2 GetLabelPosition(int slot)
    {
        float y = DropletOffsetY - _dropletSize.y * 0.5f - LabelGap - _fontSize * 0.5f;
        return GetContentPosition(slot) + new Vector2(0f, y);
    }

    private Color ToLockedColor(Color fireColor)
    {
        Color locked = Color.Lerp(fireColor, _lockedColor, 0.7f);
        locked.a = _lockedColor.a;
        return locked;
    }

    private static bool IsValidSlot(int index)
    {
        return index >= 0 && index < SlotCount;
    }
    #endregion
}