using System.Collections.Generic;
using UnityEngine;


public static class StageLayers
{
    public const string Prefix = "Terrain_";

    // ==== 所属のレイヤー。Entityに使う(Terrainとは別) ====
    // 16番目以降に、Factionごとに1つずつ置く
    public const int FactionFirstLayer = 16;
    public const string FactionPrefix = "Faction_";

    public static readonly Faction[] Factions = { Faction.Fire, Faction.LostChild, Faction.Enemy };

    private static readonly HashSet<Faction> WarnedFactions = new();

    public static int GetFactionLayerIndex(Faction faction)
    {
        switch (faction)
        {
            case Faction.Fire:      return FactionFirstLayer;
            case Faction.LostChild: return FactionFirstLayer +1;
            case Faction.Enemy:     return FactionFirstLayer +2;
            default:                return -1;
        }
    }

    public static string GetFactionLayerName(Faction faction)
    {
        return FactionPrefix + faction;
    }

    public static int GetFactionLayer(Faction faction)
    {
        int layer = LayerMask.NameToLayer(GetFactionLayerName(faction));
        if (layer >= 0) return layer;

        if(WarnedFactions.Add(faction))
        {
            Debug.LogWarning($"[StageLayers] レイヤー{GetFactionLayerName(faction)}がありません。" +
                                "Tools > Stage Tools > Ensure Layers で作れます(Defaultレイヤーで出します)");
        }
        return 0;
    }

    // 複数の所属を合わせた、レイヤーマスク
    public static int GetFactionMask(Faction factions)
    {
        int mask = 0;
        foreach(var faction in Factions)
        {
            if ((factions & faction) == 0) continue;

            int layer = LayerMask.NameToLayer(GetFactionLayerName(faction));
            if (layer >= 0) mask |= 1 << layer;
        }
        return mask;
    }

    // オブジェクトと、その子すべてに、所属のレイヤーを付ける
    public static void ApplyFaction(GameObject target,Faction faction)
    {
        if (target == null) return;

        int layer = GetFactionLayer(faction);
        Transform[] all = target.GetComponentsInChildren<Transform>(true);
        for(int i = 0;i < all.Length; i++)
        {
            all[i].gameObject.layer = layer;
        }
    }


    private static readonly HashSet<TerrainType> Warned = new HashSet<TerrainType>();

    // 例: Terrain_Ground
    public static string GetLayerName(TerrainType terrain)
    {
        return Prefix + terrain;
    }

    // 地形のレイヤーの番号。作られていない時は、警告を一回だけ出して、Defaultレイヤー(0)にする
    public static int GetLayer(TerrainType terrain)
    {
        int layer = LayerMask.NameToLayer(GetLayerName(terrain));
        if (layer >= 0) return layer;

        if(Warned.Add(terrain))
        {
            Debug.LogWarning($"[StageLayers] レイヤー{GetLayerName(terrain)}がありません。" +
                             "Tools > Stage Tools > Ensure Layers で作れます(Defaultレイヤーで出します)");
        }
        return 0;
    }

    // 複数地形を合わせた、レイヤーマスク
    public static int GetMask(params TerrainType[] terrains)
    {
        int mask = 0;
        foreach(TerrainType terrain in terrains)
        {
            int layer = LayerMask.NameToLayer(GetLayerName(terrain));
            if (layer >= 0) mask |= 1 << layer;
        }
        return mask;
    }

    // 再生を始めるときに、前の状態を消す
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        Warned.Clear();
        WarnedFactions.Clear();
    }

}
