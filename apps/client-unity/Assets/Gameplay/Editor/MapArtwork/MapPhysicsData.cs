using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace HuyenLo.MapArtwork.Editor
{
    [Serializable] public sealed class PhysicsRect { public string id, material; public int[] rect; }
    [Serializable] public sealed class PhysicsEdge { public string id; public int x0,x1,y,thicknessPx; public bool allowDropThrough,sourceRequestedDropThrough,optional; }
    [Serializable] public sealed class PhysicsSample { public string id; public int[] feet; }
    [Serializable] public sealed class PhysicsRoutePoint { public int x,y; }
    [Serializable] public sealed class PhysicsRoute { public string id; public PhysicsRoutePoint[] points; }
    [Serializable] public sealed class PhysicsBoundary { public float thicknessUnits; public string policy; }
    [Serializable] public sealed class MapPhysicsData
    {
        public string schema, layoutHash, bridgeHash, layoutPath;
        public int width,height,ppu;
        public PhysicsRect[] solids;
        public PhysicsEdge[] oneWays;
        // Coalesce touching coplanar strips without changing their geometric union.
        // Source edges/surface IDs remain in the export and approval unchanged.
        public bool mergeCoplanarOneWays;
        public PhysicsEdge[] ResolvedOneWays()
        {
            if(!mergeCoplanarOneWays)return oneWays;
            var result=new System.Collections.Generic.List<PhysicsEdge>();
            foreach(var edge in oneWays.OrderBy(p=>p.y).ThenBy(p=>p.x0))
            {
                var previous=result.LastOrDefault();
                if(previous!=null&&previous.y==edge.y&&previous.x1==edge.x0&&previous.thicknessPx==edge.thicknessPx&&previous.allowDropThrough==edge.allowDropThrough&&previous.optional==edge.optional&&previous.sourceRequestedDropThrough==edge.sourceRequestedDropThrough)
                    previous.x1=edge.x1;
                else result.Add(new PhysicsEdge{id=edge.id,x0=edge.x0,x1=edge.x1,y=edge.y,thicknessPx=edge.thicknessPx,allowDropThrough=edge.allowDropThrough,optional=edge.optional,sourceRequestedDropThrough=edge.sourceRequestedDropThrough});
            }
            return result.ToArray();
        }
        public PhysicsRect water;
        public int[] cameraRect;
        public PhysicsSample[] samples;
        public PhysicsBoundary boundaries;
        public ArtworkInput[] locks;
        public PhysicsRoute[] routes;
        public static MapPhysicsData Load(string exportRelative = "art-source/map-integration/exports/van-khe-thon/physics.json")
        {
            var root=HuyenLoMapBuilder.RepositoryRoot;
            var d=JsonUtility.FromJson<MapPhysicsData>(File.ReadAllText(Path.Combine(root,exportRelative)));
            bool legacy=d.schema=="huyen-lo-map01-physics-proposal-v1";
            if((!legacy && d.schema!="huyen-lo-map-physics-proposal-v1") || d.ppu!=96 || d.width<=0 || d.height<=0 || (legacy && (d.width!=6048 || d.height!=1728)))
                throw new InvalidOperationException("Unexpected physics schema");
            if(!legacy && (d.locks==null || d.locks.Length==0))throw new InvalidOperationException("Physics requires approved source locks");
            foreach(var pair in (legacy ? new[]{new[]{string.IsNullOrEmpty(d.layoutPath)?"art/maps/van-khe-thon/layout.json":d.layoutPath,d.layoutHash},new[]{"art-source/maps/forest-bridge-stream-01/recipe.json",d.bridgeHash}} : d.locks.Select(p=>new[]{p.path,p.sha256}).ToArray()))
                if(HuyenLoMapBuilder.Digest(File.ReadAllBytes(Path.Combine(root,pair[0])))!=pair[1]) throw new InvalidOperationException("Physics source changed: "+pair[0]);
            if(d.solids.Select(p=>p.id).Concat(d.oneWays.Select(p=>p.id)).Distinct().Count()!=d.solids.Length+d.oneWays.Length || d.oneWays.Any(p=>p.allowDropThrough))
                throw new InvalidOperationException("Duplicate geometry or unsupported drop-through");
            return d;
        }
        public Vector2 Point(float x,float y,Vector2 origin) => origin+new Vector2(x/ppu,(height-y)/ppu);
        public Vector2 Center(int[] r,Vector2 origin) => Point(r[0]+r[2]*.5f,r[1]+r[3]*.5f,origin);
        public Vector2 Size(int[] r) => new Vector2(r[2]/(float)ppu,r[3]/(float)ppu);
    }
}
