using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 火の雫（先が上）を描くGraphic。大きさはRectTransformの大きさ、色はGraphicのcolor
/// 中に明るい芯を重ねて、火らしく見せる
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class DropletGraphic : MaskableGraphic
{
    private const int Segments = 28;
    private const float WidthFactor = 0.65f;   //sin(t)sin(t/2)の最大値（約0.77）で、幅をおおよそ合わせる係数
    private const float CoreScale = 0.45f;     //芯の大きさ
    private const float CoreOffset = 0.12f;    //芯を、高さに対してこれだけ下に置く
    private const float CoreWhite = 0.6f;      //芯の白さ

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Vector2 size = rectTransform.rect.size;
        AddDroplet(vh, Vector2.zero, size, color);

        Color core = Color.Lerp(color, Color.white, CoreWhite);
        core.a = color.a;
        AddDroplet(vh, new Vector2(0f, -size.y * CoreOffset), size * CoreScale, core);
    }

    //雫の形。x = sin(t)sin(t/2)、y = cos(t)（t = 0 が上の先）
    private static void AddDroplet(VertexHelper vh, Vector2 center, Vector2 size, Color tint)
    {
        int start = vh.currentVertCount;
        vh.AddVert(center + new Vector2(0f, -size.y * 0.2f), tint, Vector2.zero);

        for (int i = 0; i <= Segments; i++)
        {
            float t = Mathf.PI * 2f * i / Segments;
            float x = Mathf.Sin(t) * Mathf.Sin(t * 0.5f) * size.x * WidthFactor;
            float y = Mathf.Cos(t) * size.y * 0.5f;
            vh.AddVert(center + new Vector2(x, y), tint, Vector2.zero);
        }

        for (int i = 0; i < Segments; i++)
        {
            vh.AddTriangle(start, start + 1 + i, start + 2 + i);
        }
    }
}