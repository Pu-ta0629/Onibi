using UnityEditor;
using UnityEngine;

// StageGroundProviderが使うレイヤーが、プロジェクトに無ければ、空いている場所に作る
[InitializeOnLoad]
public static class StageLayerSetup
{
    // 0から7は、Unityが予約している。User Layerは、8から
    private const int FirstUserLayer = 8;
    private const string TagManagerPath = "ProjectSettings/TagManager.asset";

    static StageLayerSetup()
    {
        // 起動の直後は、他の処理と重なるので、少し後で実行する
        EditorApplication.delayCall += EnsureAll;
    }

    [MenuItem("Tools/Stage Tools/Ensure Layers")]
    private static void EnsureAll()
    {
        // 再生中は、設定ファイルを書き換えない
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        foreach (TerrainType terrain in System.Enum.GetValues(typeof(TerrainType)))
            EnsureLayer(StageLayers.GetLayerName(terrain));

        foreach (Faction faction in StageLayers.Factions)
            EnsureLayerAt(StageLayers.GetFactionLayerName(faction), StageLayers.GetFactionLayerIndex(faction));            
    }

    // レイヤーが無ければ作る。すでにある、または作れたらtrue。空きが無いなどで作れなければfalse
    public static bool EnsureLayer(string layerName)
    {
        if (LayerMask.NameToLayer(layerName) >= 0) return true;

        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(TagManagerPath);
        if (assets == null || assets.Length == 0)
        {
            Debug.LogWarning($"[StageLayerSetup] {TagManagerPath} が読み込めません");
            return false;
        }

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        if (layers == null || !layers.isArray)
        {
            Debug.LogWarning("[StageLayerSetup] TagManagerの layers が見つかりません");
            return false;
        }

        for (int i = FirstUserLayer; i < layers.arraySize; i++)
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(slot.stringValue)) continue;

            slot.stringValue = layerName;
            tagManager.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            Debug.Log($"[StageLayerSetup] レイヤー {layerName} を、User Layer {i} に作りました");
            return true;
        }

        Debug.LogWarning($"[StageLayerSetup] User Layerに空きがなく、{layerName} を作れませんでした");
        return false;
    }

    // 決まった番号にレイヤーを作る。すでにその名前である、または作れたらtrue
    // 別の名前が入っている時は、上書きせずに警告を出してfalse
    public static bool EnsureLayerAt(string layerName, int index)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(TagManagerPath);
        if (assets == null || assets.Length == 0)
        {
            Debug.LogWarning($"[StageLayerSetup] {TagManagerPath} が読み込めません");
            return false;
        }

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        if (layers == null || !layers.isArray || index < 0 || index >= layers.arraySize)
        {
            Debug.LogWarning("[StageLayerSetup] TagManagerの layers が見つからないか、番号が範囲外です");
            return false;
        }

        SerializedProperty slot = layers.GetArrayElementAtIndex(index);
        if (slot.stringValue == layerName) return true;

        if (!string.IsNullOrEmpty(slot.stringValue))
        {
            Debug.LogWarning($"[StageLayerSetup] User Layer {index} は、すでに {slot.stringValue} が使っているため、{layerName} を作れませんでした");
            return false;
        }

        slot.stringValue = layerName;
        tagManager.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        Debug.Log($"[StageLayerSetup] レイヤー {layerName} を、User Layer {index} に作りました");
        return true;
    }
}