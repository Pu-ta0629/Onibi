using System;
using UnityEngine;

/// <summary>
/// FireKindの、表示用の名前
/// </summary>
public static class FireKindText
{
    /// <summary>火の状態を、日本語の名前にする</summary>
    public static string ToJapanese(FireKind kind)
    {
        switch (kind)
        {
            case FireKind.Tanebi: return "種火";
            case FireKind.Kagaribi: return "篝火";
            case FireKind.Nobi: return "野火";
            case FireKind.Ininebi: return "遺念火";
            case FireKind.Kitsunebi: return "狐火";
            case FireKind.Kakurebi: return "隠火";
            case FireKind.Onibi: return "鬼火";
            default: return kind.ToString();
        }
    }
}

/// <summary>
/// RadialMenu（見た目と入力）と、所持している火・火の状態をつなぐ純粋なC#クラス
/// 外周8マスに、FireManagerで設定した並びで火を置く。所持していない火は暗く表示して、選べなくする
/// 火の下には、その火の状態（FireKind）を出す。所持・選択・状態が変わったら、表示を合わせる
/// </summary>
public class FireRadialMenuBinder : IDisposable
{
    private RadialMenu _radialMenu;
    private TypeManager _typeManager;
    private FireInventory _fireInventory;
    private FireManager _fireManager;
    private FireColor[] _slotColors;
    private bool _isInitialized;

    #region Initialize
    /// <summary>
    /// FireManagerから一度だけ呼ぶ。RadialMenu.Initializeの後に呼ぶ
    /// slotColors: 外周8マスに置く火（真上が0番目、時計回り。Noneは閉じるマス）
    /// </summary>
    public void Initialize(
        RadialMenu radialMenu,
        TypeManager typeManager,
        FireInventory fireInventory,
        FireManager fireManager,
        FireColor[] slotColors)
    {
        if (radialMenu == null || typeManager == null || fireInventory == null || fireManager == null || slotColors == null)
        {
            Debug.LogError("[FireRadialMenuBinder] Initialize : Reference is Null!!! ");
            return;
        }

        if (slotColors.Length != RadialMenu.SlotCount)
        {
            Debug.LogWarning($"[FireRadialMenuBinder] Initialize : slotColors must have {RadialMenu.SlotCount} elements. Length = {slotColors.Length}");
        }

        _radialMenu = radialMenu;
        _typeManager = typeManager;
        _fireInventory = fireInventory;
        _fireManager = fireManager;
        _slotColors = slotColors;

        for (int i = 0; i < _fireInventory.ownedColors.Count; i++)
        {
            WarnIfNotPlaced(_fireInventory.ownedColors[i]);
        }

        _radialMenu.OnSlotSelected += HandleSlotSelected;
        _radialMenu.OnInnerSelected += HandleInnerSelected;
        _radialMenu.OnOpenChanged += HandleOpenChanged;
        _fireInventory.OnFireAdded += HandleFireAdded;
        _typeManager.OnFireStateChanged += HandleFireStateChanged;
        _isInitialized = true;

        Refresh();
    }

    /// <summary>
    /// イベントの購読を解除する。FireManagerのOnDestroyから呼ぶ
    /// </summary>
    public void Dispose()
    {
        if (!_isInitialized)
        {
            return;
        }

        if (_radialMenu != null)
        {
            _radialMenu.OnSlotSelected -= HandleSlotSelected;
            _radialMenu.OnInnerSelected -= HandleInnerSelected;
            _radialMenu.OnOpenChanged -= HandleOpenChanged;
        }

        _fireInventory.OnFireAdded -= HandleFireAdded;
        _typeManager.OnFireStateChanged -= HandleFireStateChanged;
        _isInitialized = false;
    }
    #endregion

    #region Private
    //全てのマスと中央の表示を、今の所持・選択・状態に合わせる
    private void Refresh()
    {
        if (!_isInitialized || _radialMenu == null)
        {
            return;
        }

        for (int i = 0; i < RadialMenu.SlotCount; i++)
        {
            FireColor color = GetSlotColor(i);
            if (color == FireColor.None)
            {
                _radialMenu.SetSlotClose(i);
                continue;
            }

            FireState state = _typeManager.GetFireState(color);
            _radialMenu.SetSlotFire(i, TypeManager.ToUnityColor(color), _fireInventory.Has(color), FireKindText.ToJapanese(state.Kind));
        }

        //選択中の火は、Stateから読む（選択解除の通知の時点では、SelectedColorがまだ古いため）
        FireColor selected = FireColor.None;
        for (int i = 0; i < _fireInventory.ownedColors.Count; i++)
        {
            FireColor color = _fireInventory.ownedColors[i];
            if (_typeManager.GetFireState(color).IsSelected)
            {
                selected = color;
                break;
            }
        }

        _radialMenu.SetActiveFire(selected != FireColor.None, TypeManager.ToUnityColor(selected));
    }

    private FireColor GetSlotColor(int index)
    {
        return index >= 0 && index < _slotColors.Length ? _slotColors[index] : FireColor.None;
    }

    //所持している火が、どのマスにも置かれていないときの警告
    private void WarnIfNotPlaced(FireColor color)
    {
        if (Array.IndexOf(_slotColors, color) < 0)
        {
            Debug.LogWarning($"[FireRadialMenuBinder] WarnIfNotPlaced : {color} is not placed in RadialSlotColors. It can not be selected!!");
        }
    }
    #endregion

    #region Handler
    private void HandleSlotSelected(int slot)
    {
        //閉じるマスと、所持していない火は、何もしない
        FireColor color = GetSlotColor(slot);
        if (color == FireColor.None || !_fireInventory.Has(color))
        {
            return;
        }

        //選択の切り替え（同じ火をもう一度選ぶと解除）はTypeManagerの結果が正。見た目はその結果に合わせる
        _fireManager.ToggleSelectFire(color);
        Refresh();
    }

    private void HandleInnerSelected(RadialInnerButton button)
    {
        switch (button)
        {
            case RadialInnerButton.Enhance:
                Debug.Log("[FireRadialMenuBinder] HandleInnerSelected : 強化画面");   //強化画面は、いったんログだけ
                break;
            case RadialInnerButton.Settings:
                _fireManager.RequestMenu();
                break;
        }
    }

    private void HandleOpenChanged(bool isOpen)
    {
        _fireManager.SetRadialOpen(isOpen);
    }

    private void HandleFireAdded(FireColor color)
    {
        WarnIfNotPlaced(color);
        Refresh();
    }

    private void HandleFireStateChanged(FireColor color, FireState state)
    {
        Refresh();
    }
    #endregion
}