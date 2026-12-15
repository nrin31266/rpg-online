using System.Collections.Generic;
using UnityEngine;

namespace HuyenLo.Probes
{
    // nameCT: native integer segments, short branches, white core and +/-1px blue edges.
    public sealed class BambooProbeNsoChain : MonoBehaviour
    {
        private readonly List<Vector3> vertices=new List<Vector3>();
        private readonly List<Color32> colors=new List<Color32>();
        private readonly List<int> indices=new List<int>();
        private struct Segment { public Vector2Int from,to;public bool branch; }
        private readonly List<Segment> segments=new List<Segment>();
        private readonly Vector2[] targets=new Vector2[5];
        private Mesh mesh;
        private MeshRenderer view;
        private float started;
        private int count,lastTick=-1;
        private System.Random random;
        private Color32 edge;
        private static readonly Color32 Core=new Color32(252,252,253,255);
        // nameDN's 1024-unit sine table; integer lookup/angle selection matches the source.
        private static readonly short[] SinQuarter={0,18,36,54,71,89,107,125,143,160,178,195,213,230,248,265,282,299,316,333,350,367,384,400,416,433,449,465,481,496,512,527,543,558,573,587,602,616,630,644,658,672,685,698,711,724,737,749,761,773,784,796,807,818,828,839,849,859,868,878,887,896,904,912,920,928,935,943,949,956,962,968,974,979,984,989,994,998,1002,1005,1008,1011,1014,1016,1018,1020,1022,1023,1023,1024,1024};
        public int TargetCount=>count;
        public int VertexCount=>vertices.Count;
        public static BambooProbeNsoChain Create(Transform parent,Material material)
        {
            var existing=parent.Find("NSO_nameCT");
            if(existing!=null){var reused=existing.GetComponent<BambooProbeNsoChain>();reused.mesh=existing.GetComponent<MeshFilter>().sharedMesh;reused.view=existing.GetComponent<MeshRenderer>();reused.Clear();return reused;}
            var go=new GameObject("NSO_nameCT");go.transform.SetParent(parent,false);
            var chain=go.AddComponent<BambooProbeNsoChain>();chain.mesh=new Mesh{name="NSO chain pixels"};chain.mesh.MarkDynamic();
            go.transform.position=Vector3.zero;
            go.AddComponent<MeshFilter>().sharedMesh=chain.mesh;chain.view=go.AddComponent<MeshRenderer>();chain.view.sharedMaterial=material;chain.view.sortingOrder=210;
            var properties=new MaterialPropertyBlock();properties.SetTexture("_MainTex",Texture2D.whiteTexture);chain.view.SetPropertyBlock(properties);chain.view.enabled=false;
            return chain;
        }
        public void Begin(Vector2[] positions,int length,bool bow=false)
        {
            Clear();if(length==0)return;
            count=Mathf.Min(length,targets.Length);
            System.Array.Copy(positions,targets,count);
            started=Time.time;
            edge=bow?new Color32(0,128,255,255):new Color32(255,0,0,255);
            random=new System.Random(unchecked(Time.frameCount*397+count));enabled=true;Sample(0);
        }
        public void Sample(float age)
        {
            if(count<2 || age>=.4f){view.enabled=false;enabled=false;return;}
            int tick=Mathf.FloorToInt(Mathf.Max(0,age)/.08f);
            if(tick==lastTick)return;
            lastTick=tick;segments.Clear();
            for(int i=1;i<count;i++)BuildLeg(Native(targets[0]),Native(targets[i]));
            vertices.Clear();colors.Clear();indices.Clear();
            foreach(var s in segments)
            {if(s.branch)Line(s.from,s.to,Core);else Stroke(s.from,s.to);}
            mesh.Clear();mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();view.enabled=vertices.Count>0;
        }
        private static Vector2Int Native(Vector2 point)=>new Vector2Int(Mathf.RoundToInt(point.x*32),Mathf.RoundToInt(-point.y*32));
        private void BuildLeg(Vector2Int from,Vector2Int to)
        {
            var delta=to-from;
            int distance=Mathf.FloorToInt(delta.magnitude),step=random.Next(10,16);
            int angle=Angle(delta.x,-delta.y),start=segments.Count;
            Vector2Int previous=from;
            for(int n=1;;n++)
            {
                if(distance<=20)break;
                int direction=angle-5+random.Next(10);
                var next=from+new Vector2Int((step*n*Cos(direction))>>10,(-(step*n*Sin(direction)))>>10);
                // Keep NSO pixel branches; amplify alternating bends for the arena's short target spacing.
                int bend=random.Next(4,8)*(n%2==0?-1:1);
                next+=new Vector2Int((bend*Cos(angle+90))>>10,(-(bend*Sin(angle+90)))>>10);
                segments.Add(new Segment{from=previous,to=next});previous=next;
                if((next-from).magnitude>=distance-20)break;
            }
            segments.Add(new Segment{from=previous,to=to});
            int end=segments.Count-1;
            for(int i=start;i<end;i++)if(random.Next(2)>0)
            {int direction=180+random.Next(180),length=random.Next(5,15);var point=segments[i].to;segments.Add(new Segment{from=point,to=point+new Vector2Int((length*Cos(direction))>>10,(-(length*Sin(direction)))>>10),branch=true});}
        }
        private static int Sin(int angle)
        {angle=(angle%360+360)%360;return angle<=90?SinQuarter[angle]:angle<=180?SinQuarter[180-angle]:angle<=270?-SinQuarter[angle-180]:-SinQuarter[360-angle];}
        private static int Cos(int angle)=>Sin(angle+90);
        private static int Angle(int x,int y)
        {
            if(x==0)return y>0?90:270;
            int ratio=Mathf.Abs((y<<10)/x),angle=0;
            while(angle<90 && (SinQuarter[angle]<<10)/SinQuarter[90-angle]<ratio)angle++;
            if(y>=0 && x<0)angle=180-angle;else if(y<0 && x<0)angle+=180;else if(y<0)angle=360-angle;
            return angle;
        }
        private void Stroke(Vector2Int from,Vector2Int to)
        {Line(from+Vector2Int.left,to+Vector2Int.left,edge);Line(from+Vector2Int.right,to+Vector2Int.right,edge);Line(from,to,Core);}
        private void Line(Vector2Int from,Vector2Int to,Color32 color)
        {
            int x=from.x,y=from.y,dx=Mathf.Abs(to.x-x),dy=-Mathf.Abs(to.y-y),sx=x<to.x?1:-1,sy=y<to.y?1:-1,error=dx+dy;
            while(true)
            {
                Pixel(x,y,color);if(x==to.x && y==to.y)break;
                int e=2*error;if(e>=dy){error+=dy;x+=sx;}if(e<=dx){error+=dx;y+=sy;}
            }
        }
        private void Pixel(int x,int y,Color32 color)
        {
            int i=vertices.Count;float left=(x-.5f)/32,top=(-y+.5f)/32;
            vertices.Add(new Vector3(left,top,0));vertices.Add(new Vector3(left+1f/32,top,0));vertices.Add(new Vector3(left+1f/32,top-1f/32,0));vertices.Add(new Vector3(left,top-1f/32,0));
            for(int n=0;n<4;n++)colors.Add(color);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }
        private void LateUpdate(){transform.position=Vector3.zero;Sample(Time.time-started);}
        public void Clear(){count=0;lastTick=-1;segments.Clear();vertices.Clear();colors.Clear();indices.Clear();if(mesh!=null)mesh.Clear();if(view!=null)view.enabled=false;enabled=false;}
        private void OnDestroy(){if(mesh!=null)Destroy(mesh);}
    }
}
