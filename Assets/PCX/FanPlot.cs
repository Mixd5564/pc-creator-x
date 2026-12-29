using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class FanPlot : MaskableGraphic
{
    FanCurve curve;
    public void Set(FanCurve value){curve=value;SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper mesh){
        mesh.Clear();
        Rect r=rectTransform.rect;
        for(int i=0;i<3;i++){
            float x=r.x+r.width*i*.5f;
            Color tint=color;
            tint.a=.025f;
            mesh.AddVert(new Vector3(x,r.y),tint,Vector2.zero);
            tint.a=.37f;
            mesh.AddVert(new Vector3(x,r.y+r.height*curve.Speed(i)*.01f),tint,Vector2.zero);
            if(i==0)continue;
            int k=2*i;
            mesh.AddTriangle(k-2,k-1,k);
            mesh.AddTriangle(k,k-1,k+1);
        }
    }
}
