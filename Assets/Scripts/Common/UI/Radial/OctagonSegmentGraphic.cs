using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 八角形の帯の一部（角度 from～to、中心からの距離 inner～outer）を描くGraphic
/// ラジアルメニューの背景・外周のマス・内側のマス・中央に使う。色はGraphicのcolor
/// 角度は真上を0度とした時計回り。距離は八角形の中心から辺までの距離
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class OctagonSegmentGraphic : MaskableGraphic
{
    public const float EdgeAngle = 45f;   //八角形の辺1つ分の角度

    private const float HalfEdgeAngle = EdgeAngle * 0.5f;
    private const float Epsilon = 0.001f;

    private readonly List<float> _angles = new List<float>();
    private float _from;
    private float _to;
    private float _innerApothem;
    private float _outerApothem;

    #region Public
    /// <summary>
    /// 形を設定する（RadialMenuが生成時に呼ぶ）
    /// </summary>
    public void Setup(float from, float to, float innerApothem, float outerApothem)
    {
        _from = from;
        _to = to;
        _innerApothem = Mathf.Max(0f, innerApothem);
        _outerApothem = Mathf.Max(_innerApothem, outerApothem);
        raycastTarget = false;   //マウスの判定は、RadialMenuが角度と距離で自前計算する
        SetVerticesDirty();
    }

    /// <summary>角度（真上が0度、時計回り）の向き</summary>
    public static Vector2 Direction(float angle)
    {
        float radian = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(radian), Mathf.Cos(radian));
    }

    /// <summary>八角形として測った、中心からの距離（辺までの距離と同じ尺度）</summary>
    public static float OctagonDistance(Vector2 point)
    {
        float angle = Mathf.Repeat(Mathf.Atan2(point.x, point.y) * Mathf.Rad2Deg, 360f);
        float edge = Mathf.Round(angle / EdgeAngle) * EdgeAngle;
        return point.magnitude * Mathf.Cos((angle - edge) * Mathf.Deg2Rad);
    }
    #endregion

    #region Mesh
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_to - _from <= Epsilon || _outerApothem <= _innerApothem)
        {
            return;
        }

        CollectAngles();
        Color tint = color;

        for (int i = 0; i < _angles.Count; i++)
        {
            vh.AddVert(OctagonPoint(_angles[i], _innerApothem), tint, Vector2.zero);
            vh.AddVert(OctagonPoint(_angles[i], _outerApothem), tint, Vector2.zero);
        }

        for (int i = 0; i < _angles.Count - 1; i++)
        {
            int index = i * 2;
            vh.AddTriangle(index, index + 1, index + 3);
            vh.AddTriangle(index, index + 3, index + 2);
        }
    }

    //from と to の間にある、八角形の角の角度を集める（帯の角が、八角形の角に合うように）
    private void CollectAngles()
    {
        _angles.Clear();
        _angles.Add(_from);

        float vertex = Mathf.Ceil((_from - HalfEdgeAngle) / EdgeAngle) * EdgeAngle + HalfEdgeAngle;
        for (; vertex < _to - Epsilon; vertex += EdgeAngle)
        {
            if (vertex > _from + Epsilon)
            {
                _angles.Add(vertex);
            }
        }

        _angles.Add(_to);
    }

    //八角形（辺までの距離 = apothem）の、角度の向きにある辺上の点
    private static Vector2 OctagonPoint(float angle, float apothem)
    {
        float edge = Mathf.Round(angle / EdgeAngle) * EdgeAngle;
        return Direction(angle) * (apothem / Mathf.Cos((angle - edge) * Mathf.Deg2Rad));
    }
    #endregion
}