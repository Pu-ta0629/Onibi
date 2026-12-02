using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 迷子が取得した木霊数。通常の木霊と、特殊木霊の種類ごとに、べつべつに積む
/// </summary>
public class KodamaStack
{
    private readonly Dictionary<SpecialKodamaKind, int> _specialCounts = new();
    private int _normalCount;

    ///<summary>数が変わったときに通知する</summary>
    public event Action Changed;

    ///<summary>通常の木霊の数</summary>
    public int NormalCount  => _normalCount;

    public KodamaStack(int initialNormalCount)
    {
        _normalCount = Mathf.Max(0, initialNormalCount);
    }

    ///<summary>特殊木霊の、指定した種類の数</summary>
    public int GetSpecialCount(SpecialKodamaKind kind)
    {
        return _specialCounts.TryGetValue(kind,out int count) ? count : 0;
    }

    ///<summary>木霊を、指定した量だけ積む(旧版のため変更してください)</summary>
    public void Add(KodamaData data,int amount = 1)
    {
        Add(data.SpecialKind,amount);
    }
    /// <summary>
    /// 木霊を、種類と数で積む。種類がNoneなら通常の木霊として積む
    /// </summary>
    public void Add(SpecialKodamaKind kind, int amount = 1)
    {
        if(amount <= 0)
        {
            return;
        }

        if(kind == SpecialKodamaKind.None)
        {
            _normalCount += amount;
        }
        else
        {
            _specialCounts[kind] = GetSpecialCount(kind) + amount;
        }

        Changed?.Invoke();
    }

    public void Set(SpecialKodamaKind kind,int amount)
    {
        int next = Mathf.Max(0, amount);

        if(kind == SpecialKodamaKind.None)
        {
            if(kind == SpecialKodamaKind.None)
            {
                if(_normalCount == next)
                {
                    return;
                }

                _normalCount = next;
            }
            else
            {
                if(GetSpecialCount(kind) == next)
                {
                    return;
                }

                _specialCounts[kind] = next;
            }

            Changed?.Invoke();
        }
    }

    ///<summary>すべて空にする</summary>
    public void Clear()
    {
        _normalCount = 0;
        _specialCounts.Clear();
        Changed?.Invoke();
    }

}
