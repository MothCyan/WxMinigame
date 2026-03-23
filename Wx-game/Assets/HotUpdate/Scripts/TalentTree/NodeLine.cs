using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI 连线组件（单个物体、不创建子物体）
/// - 通过自定义 Graphic 生成网格，支持直线/二次贝塞尔曲线。
/// - 编辑器与 Game 中都可见（[ExecuteAlways] + OnPopulateMesh）。
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasRenderer))]
public class NodeLine : Graphic
{
    [Header("连接目标")]
    public RectTransform from;
    public RectTransform to;

    [Header("线条样式")]
    [Min(1f)]
    public float lineWidth = 6f;

    [Header("弯曲")]
    public bool useCurve = true;
    [Tooltip("曲线控制点偏移（参考坐标系 = referenceRect 局部坐标）")]
    public Vector2 curveOffset = new Vector2(0, 120);
    [Range(2, 128)]
    public int segments = 24;

    [Header("坐标参考")]
    [Tooltip("计算连线点的参考坐标系。为空则使用本物体的父 RectTransform。")]
    public RectTransform referenceRect;

    [Header("渲染")]
    [Tooltip("为避免裁剪，自动把自身 RectTransform 撑到能包住整条线")]
    public bool autoFitRect = true;
    public float padding = 20f;

    private RectTransform _rt;
    private static readonly List<Vector2> _points = new List<Vector2>(256);

    protected override void Awake()
    {
        base.Awake();
        _rt = rectTransform;
        raycastTarget = false;
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        if (!Application.isPlaying)
        {
            _rt = rectTransform;
            SetVerticesDirty();
            SetLayoutDirty();
        }
    }
#endif

    void LateUpdate()
    {
        if (from == null || to == null) return;

        // 目标移动时刷新
        SetVerticesDirty();

        if (autoFitRect)
            FitRectToLine();
    }

    private RectTransform GetReferenceRect()
    {
        if (referenceRect != null) return referenceRect;
        return rectTransform.parent as RectTransform;
    }

    private void FitRectToLine()
    {
        if (_rt == null) _rt = rectTransform;

        RectTransform refRect = GetReferenceRect();
        if (refRect == null) return;

        // 在 refRect 局部坐标里计算包围盒
        Vector2 a = WorldToLocal(refRect, from.position);
        Vector2 b = WorldToLocal(refRect, to.position);

        Vector2 min = Vector2.Min(a, b);
        Vector2 max = Vector2.Max(a, b);

        if (useCurve)
        {
            Vector2 p1 = (a + b) * 0.5f + curveOffset;
            min = Vector2.Min(min, p1);
            max = Vector2.Max(max, p1);
        }

        min -= Vector2.one * padding;
        max += Vector2.one * padding;

        Vector2 size = max - min;
        if (size.x < 1f) size.x = 1f;
        if (size.y < 1f) size.y = 1f;

        // 将 line 放在 refRect 坐标下的包围盒中心
        Vector2 centerInRef = (min + max) * 0.5f;

        // 把该中心点转到“父节点局部坐标”，作为 anchoredPosition。
        // 关键：anchoredPosition 永远是相对父节点，不是 referenceRect。
        RectTransform parentRect = _rt.parent as RectTransform;
        if (parentRect == null) return;

        Vector3 worldCenter = refRect.TransformPoint(centerInRef);
        Vector2 centerInParent = WorldToLocal(parentRect, worldCenter);

        _rt.anchorMin = _rt.anchorMax = new Vector2(0.5f, 0.5f);
        _rt.pivot = new Vector2(0.5f, 0.5f);
        _rt.anchoredPosition = centerInParent;
        _rt.sizeDelta = size;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (from == null || to == null) return;

        RectTransform refRect = GetReferenceRect();
        if (refRect == null) return;

        // 点先算在 referenceRect 局部
        Vector2 aR = WorldToLocal(refRect, from.position);
        Vector2 bR = WorldToLocal(refRect, to.position);

        BuildPoints(aR, bR);
        if (_points.Count < 2) return;

        // 再把 referenceRect 局部点 -> 世界 -> 本地（NodeLine）
        float half = lineWidth * 0.5f;
        Color32 col32 = color;

        int vertIndex = 0;
        for (int i = 0; i < _points.Count - 1; i++)
        {
            Vector2 p0 = RefLocalToSelfLocal(refRect, _points[i]);
            Vector2 p1 = RefLocalToSelfLocal(refRect, _points[i + 1]);

            Vector2 dir = (p1 - p0);
            float len = dir.magnitude;
            if (len <= 0.001f) continue;
            dir /= len;

            Vector2 n = new Vector2(-dir.y, dir.x) * half;

            UIVertex v0 = UIVertex.simpleVert; v0.color = col32; v0.position = p0 - n;
            UIVertex v1 = UIVertex.simpleVert; v1.color = col32; v1.position = p0 + n;
            UIVertex v2 = UIVertex.simpleVert; v2.color = col32; v2.position = p1 + n;
            UIVertex v3 = UIVertex.simpleVert; v3.color = col32; v3.position = p1 - n;

            vh.AddVert(v0);
            vh.AddVert(v1);
            vh.AddVert(v2);
            vh.AddVert(v3);

            vh.AddTriangle(vertIndex + 0, vertIndex + 1, vertIndex + 2);
            vh.AddTriangle(vertIndex + 2, vertIndex + 3, vertIndex + 0);
            vertIndex += 4;
        }
    }

    private Vector2 RefLocalToSelfLocal(RectTransform refRect, Vector2 pointInRef)
    {
        Vector3 w = refRect.TransformPoint(pointInRef);
        return (Vector2)rectTransform.InverseTransformPoint(w);
    }

    private void BuildPoints(Vector2 a, Vector2 b)
    {
        _points.Clear();

        if (!useCurve)
        {
            _points.Add(a);
            _points.Add(b);
            return;
        }

        int seg = Mathf.Max(2, segments);
        Vector2 p0 = a;
        Vector2 p2 = b;
        Vector2 p1 = (p0 + p2) * 0.5f + curveOffset;

        for (int i = 0; i < seg; i++)
        {
            float t = (float)i / (seg - 1);
            _points.Add(Bezier2(p0, p1, p2, t));
        }
    }

    private static Vector2 Bezier2(Vector2 p0, Vector2 p1, Vector2 p2, float t)
    {
        float u = 1f - t;
        return (u * u) * p0 + (2f * u * t) * p1 + (t * t) * p2;
    }

    private static Vector2 WorldToLocal(RectTransform rect, Vector3 world)
    {
        return (Vector2)rect.InverseTransformPoint(world);
    }
}
