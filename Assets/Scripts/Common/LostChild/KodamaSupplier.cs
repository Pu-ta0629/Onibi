using UnityEngine;

/// <summary>
/// 迷子の木霊を、火へ渡す純c#
/// 迷子のKodamaConsumeで減らして、火のKodamaStackへ足す
/// </summary>
public class KodamaSupplier
{
    private readonly KodamaStack _sourceStack;
    private readonly KodamaConsume _sourceConsume;

    /// <summary>
    /// 
    /// </summary>
    /// <param name="sourceStack">渡す側のスタック</param>
    /// <param name="sourceConsume">渡す側の消費</param>
    public KodamaSupplier(KodamaStack sourceStack,KodamaConsume sourceConsume)
    {
        _sourceStack = sourceStack;
        _sourceConsume = sourceConsume;
    }

    /// <summary>
    /// 木霊を火へ渡す。迷子の木霊が足りなければ、ある分だけ渡す。渡した数を返す
    /// </summary>
    public int Supply(FireController fire,SpecialKodamaKind kind = SpecialKodamaKind.None,int amount = 1)
    {

        Debug.Log($"[KodamaSupplier] Supply : Kind{kind}");
        if (fire == null || fire.KodamaStack == null)
        {
            return 0;
        }

        return kind == SpecialKodamaKind.None
            ? SupplyNormal(fire, amount)
            : SupplySpecial(fire, kind);
    }

    private int SupplyNormal(FireController fire,int amount)
    {
        if(amount <= 0)
        {
            return 0;
        }

        int given = _sourceConsume.ConsumeNormalUpTo(amount);
        fire.KodamaStack.Add(SpecialKodamaKind.None, given);
        return given;
    }

    private int SupplySpecial(FireController fire,SpecialKodamaKind kind)
    {
        if(!fire.CanAcquireSpecialKodama)
        {
            return 0;
        }

        if(!_sourceConsume.TryConsume(kind))
        {
            return 0;
        }

        if(!fire.TryAcquireSpecialKodama(kind))
        {
            _sourceStack.Add(kind);
            return 0;
        }

        return 1;
    }

}
