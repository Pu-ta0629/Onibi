using System;
using System.Collections.Generic;

/// <summary>
/// 所持している火の色を管理する純粋なC#クラス（最大7色）
/// ラジアルメニューはここの中身を見て項目を作る
/// </summary>
public class FireInventory
{
    public event Action<FireColor> OnFireAdded;

    private readonly List<FireColor> _ownedColors = new List<FireColor>();

    public IReadOnlyList<FireColor> ownedColors => _ownedColors;

    #region Initialize
    /// <summary>
    /// 初期装備を設定する。FireManagerから一度だけ呼ぶ
    /// </summary>
    public void Initialize(IReadOnlyList<FireColor> initialColors)
    {
        _ownedColors.Clear();
        if (initialColors == null)
        {
            return;
        }

        for (int i = 0; i < initialColors.Count; i++)
        {
            if (initialColors[i] != FireColor.None && !_ownedColors.Contains(initialColors[i]))
            {
                _ownedColors.Add(initialColors[i]);
            }
        }
    }
    #endregion

    #region Public
    /// <summary>
    /// 火を所持しているか
    /// </summary>
    public bool Has(FireColor color)
    {
        return _ownedColors.Contains(color);
    }

    /// <summary>
    /// 火を獲得する。すでに所持している場合はfalseを返す
    /// </summary>
    public bool TryAdd(FireColor color)
    {
        if (color == FireColor.None || _ownedColors.Contains(color))
        {
            return false;
        }

        _ownedColors.Add(color);
        OnFireAdded?.Invoke(color);
        return true;
    }
    #endregion
}