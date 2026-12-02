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
        if(fire == null || fire.Kodama == null || amount <= 0)
        {
            return 0;
        }

        int given = _sourceConsume.ConsumeNormalUpTo(amount);
        // fire.Kodama.Add(kind, given);
        return given;
    }


}
