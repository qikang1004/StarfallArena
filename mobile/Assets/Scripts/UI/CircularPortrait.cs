using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace Starfall.Mobile.UI
{
    // Clip against a circle with the portrait's own geometry to avoid stencil passes for minimap markers.
    internal sealed class CircularPortrait : Image
    {
        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            const int segments = 48;
            vertices.Clear();
            if (!sprite) return;

            var rect = GetPixelAdjustedRect();
            var uv = DataUtility.GetOuterUV(sprite);
            var uvCenter = new Vector2(uv.x+uv.z,uv.y+uv.w)*.5f;
            var uvRadius = new Vector2(uv.z-uv.x,uv.w-uv.y)*.5f;
            vertices.AddVert(rect.center,color,uvCenter);
            for (int i=0;i<segments;i++)
            {
                float angle = i*2*Mathf.PI/segments;
                var radial = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                vertices.AddVert(rect.center+Vector2.Scale(rect.size*.5f,radial),color,
                    uvCenter+Vector2.Scale(uvRadius,radial));
                vertices.AddTriangle(0,(i+1)%segments+1,i+1);
            }
        }
    }
}
