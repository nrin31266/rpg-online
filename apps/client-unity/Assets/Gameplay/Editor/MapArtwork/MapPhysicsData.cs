using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace HuyenLo.MapArtwork.Editor
{
    [Serializable] public sealed class PhysicsRect { public string id, material; public int[] rect; }
    [Serializable] public sealed class PhysicsEdge { public string id; public int x0,x1,y; public bool allowDropThrough; }
    [Serializable] public sealed class PhysicsSample { public string id; public int[] feet; }
    [Serializable] public sealed class PhysicsBoundary { public float thicknessUnits; public string policy; }
    [Serializable] public sealed class MapPhysicsData
    {
        public string schema, layoutHash, bridgeHash, layoutPath;
        public int width,height,ppu;
        public PhysicsRect[] solids;
        public PhysicsEdge[] oneWays;
        public PhysicsRect water;
        public int[] cameraRect;
        public PhysicsSample[] samples;
        public PhysicsBoundary boundaries;
        public static MapPhysicsData Load(string exportRelative = "art-source/map-integration/exports/van-khe-thon/physics.json")
        {
            var root=HuyenLoMapBuilder.RepositoryRoot;
            var d=JsonUtility.FromJson<MapPhysicsData>(File.ReadAllText(Path.Combine(root,exportRelative)));
            if(d.schema!="huyen-lo-map01-physics-proposal-v1" || d.ppu!=96 || d.width!=6048 || d.height!=1728)
                throw new InvalidOperationException("Unexpected physics schema");
            foreach(var pair in new[]{new[]{string.IsNullOrEmpty(d.layoutPath)?"art/maps/van-khe-thon/layout.json":d.layoutPath,d.layoutHash},new[]{"art-source/maps/forest-bridge-stream-01/recipe.json",d.bridgeHash}})
                if(HuyenLoMapBuilder.Digest(File.ReadAllBytes(Path.Combine(root,pair[0])))!=pair[1]) throw new InvalidOperationException("Physics source changed: "+pair[0]);
            if(d.solids.Select(p=>p.id).Distinct().Count()!=d.solids.Length || d.oneWays.Any(p=>p.allowDropThrough))
                throw new InvalidOperationException("Duplicate geometry or unsupported drop-through");
            return d;
        }
        public Vector2 Point(float x,float y,Vector2 origin) => origin+new Vector2(x/ppu,(height-y)/ppu);
        public Vector2 Center(int[] r,Vector2 origin) => Point(r[0]+r[2]*.5f,r[1]+r[3]*.5f,origin);
        public Vector2 Size(int[] r) => new Vector2(r[2]/(float)ppu,r[3]/(float)ppu);
    }
}
