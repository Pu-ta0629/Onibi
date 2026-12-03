using UnityEngine;

/// <summary>
/// 迷子の木霊を取り出して、火へ供給する純c#
/// いつ、どの火に渡すかは呼び出し側が決める
/// 退化進化の再判定は火側の通知でMorphManagerに伝わる
/// </summary>
public class KodamaConsume
{
    private readonly KodamaStack _stack;

    public KodamaConsume(KodamaStack stack)
    {
        _stack = stack;
    }

    /// <summary>
    /// TryConsume(amount: x);のように記述すること、今後、SpecialKodamaを消費することを考えて設計
    /// 現状KindがNoneでない場合失敗するように設計している
    /// </summary>
    /// <param name="kodamaKind">木霊の種類、基本は未設定</param>
    /// <param name="amount">消費量</param>
    /// <returns></returns>
    public bool TryConsume(SpecialKodamaKind kodamaKind = SpecialKodamaKind.None,int amount = 1)
    {
        if(amount < 0)
        {
            return false;
        }

        int current = kodamaKind == SpecialKodamaKind.None
            ? _stack.NormalCount
            : _stack.GetSpecialCount(kodamaKind);

        if(current < amount)
        {
            return false;
        }

        if(amount == 0)
        {
            return true;
        }

        _stack.Set(kodamaKind,_stack.NormalCount - amount);
        return true;
    }

    public int ConsumeNormalUpTo(int max)
    {
        int consumed = Mathf.Clamp(max, 0, _stack.NormalCount);
        if(consumed > 0)
        {
            _stack.Set(SpecialKodamaKind.None,_stack.NormalCount - consumed);
        }

        return consumed;
    }

    
    

  

}
