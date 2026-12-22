using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JP.MercatorVtol
{
    // One dynamic mesh for the map marks and panel. Reuse text objects between frames.
    public sealed class PatrolCanvas : MaskableGraphic
    {
        struct Tile {
            internal Vector2 a,b,c,d;
            internal Color32 tint;
        }
        readonly List<Tile> shapes=new List<Tile>(232);
        readonly List<TextMeshProUGUI> labels=new List<TextMeshProUGUI>(32);
        TMP_FontAsset textFace,instrumentFace;
        int used;
        float scale;
        internal static PatrolCanvas Create(){
            var root=new GameObject("Mercator | Tanker orders",typeof(RectTransform),typeof(Canvas));
            var layer=root.GetComponent<Canvas>();
            layer.renderMode=RenderMode.ScreenSpaceOverlay;
            layer.sortingOrder=29500;
            var go=new GameObject("Patrol track",typeof(RectTransform));
            go.transform.SetParent(root.transform,false);
            var view=go.AddComponent<PatrolCanvas>();
            // Resolve the game's own menu and instrument faces once per scene.
            foreach(var face in Resources.FindObjectsOfTypeAll<TMP_FontAsset>()){
                if(!face)continue;
                if(face.name=="Barlow-Medium SDF")view.textFace=face;
                if(face.name=="Brass Mono Regular")view.instrumentFace=face;
            }
            view.raycastTarget=false;
            var r=view.rectTransform;
            r.pivot=Vector2.up;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
            r.offsetMin=r.offsetMax=Vector2.zero;
            return view;
        }
        internal void Begin(float ratio){
            scale=ratio;used=0;shapes.Clear();
        }
        internal void Quad(Rect r,Color c){
            shapes.Add(new Tile{a=r.min,b=new Vector2(r.xMax,r.yMin),c=r.max,d=new Vector2(r.xMin,r.yMax),tint=c});
        }
        internal void Stroke(Vector2 a,Vector2 b,Color c,float width){
            var v=(b-a).normalized;
            var side=new Vector2(-v.y,v.x)*(width*.5f);
            shapes.Add(new Tile{a=a-side,b=b-side,c=b+side,d=a+side,tint=c});
        }
        internal void Label(Rect r,string value,int size,Color tint,TextAnchor align,bool instrument){
            if(used==labels.Count){
                var go=new GameObject("Orbit data",typeof(RectTransform));
                go.transform.SetParent(transform,false);
                var label=go.AddComponent<TextMeshProUGUI>();
                label.raycastTarget=false;
                label.richText=false;label.textWrappingMode=TextWrappingModes.NoWrap;
                label.overflowMode=TextOverflowModes.Truncate;
                label.rectTransform.anchorMin=label.rectTransform.anchorMax=label.rectTransform.pivot=Vector2.up;
                labels.Add(label);
            }
            var t=labels[used++];
            if(!t.gameObject.activeSelf)t.gameObject.SetActive(true);
            var face=instrument&&instrumentFace?instrumentFace:textFace;
            if(!face)face=TMP_Settings.defaultFontAsset;
            if(face && t.font!=face)t.font=face;
            t.rectTransform.anchoredPosition=new Vector2(r.x,-r.y)*scale;
            t.rectTransform.sizeDelta=r.size*scale;
            t.fontSize=size*scale;t.color=tint;
            t.alignment=align==TextAnchor.MiddleRight?TextAlignmentOptions.Right:
                align==TextAnchor.MiddleCenter?TextAlignmentOptions.Center:TextAlignmentOptions.Left;
            t.text=value;
        }
        internal void Flush(){
            for(int i=used;i<labels.Count;i++)if(labels[i].gameObject.activeSelf)labels[i].gameObject.SetActive(false);
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh){
            vh.Clear();
            void Add(Vector2 p,Color32 tint)=>vh.AddVert(new Vector3(p.x,-p.y,0)*scale,tint,Vector2.zero);
            foreach(var q in shapes){
                int n=vh.currentVertCount;
                Add(q.a,q.tint);Add(q.b,q.tint);Add(q.c,q.tint);Add(q.d,q.tint);
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n+2,n+3,n);
            }
        }
    }
}
