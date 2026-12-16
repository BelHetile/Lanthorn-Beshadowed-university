using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ARTD.UI
{
    [AddComponentMenu("UI/Effects/ARTD Gradient")]
    public class UIGradient : BaseMeshEffect
    {
        public Color top = Color.white;
        public Color bottom = new(0.75f, 0.55f, 0.25f, 1f);

        static readonly List<UIVertex> s_Verts = new();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0)
                return;
            s_Verts.Clear();
            vh.GetUIVertexStream(s_Verts);

            float min = float.MaxValue, max = float.MinValue;
            foreach (var v in s_Verts)
            {
                min = Mathf.Min(min, v.position.y);
                max = Mathf.Max(max, v.position.y);
            }
            bool isText = graphic is Text;
            float lineHeight = isText ? ((Text)graphic).fontSize * 1.05f : max - min;

            for (int i = 0; i < s_Verts.Count; i++)
            {
                var v = s_Verts[i];
                float t;
                if (isText)
                {
                    float fromTop = (max - v.position.y) / Mathf.Max(1f, lineHeight);
                    t = Mathf.Clamp01(fromTop - Mathf.Floor(fromTop - 0.001f));
                }
                else
                    t = Mathf.InverseLerp(max, min, v.position.y);
                v.color *= Color.Lerp(top, bottom, t);
                s_Verts[i] = v;
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(s_Verts);
        }
    }
}
