using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // The DoomFX draw code uses the first two textures as halves of the
    // horizon. Drawing either through the ordinary column reader can show
    // streaks. PC "-" sides and always-hidden portal bands need a material
    // if simplifying a stair, recess or window exposes them later.
    internal static class PwadWallRepair {
        internal const int Blank=2,Default=64;
        static bool Material(int id){
            // Do not turn a repaired span into an apparent switch or exit.
            return id>=4&&id<=124&&(id<76||id>114)&&id!=26&&id!=28;
        }
        static void Vote(Dictionary<int,int> votes,int id,int weight){
            if(!Material(id))return;
            int value;votes.TryGetValue(id,out value);votes[id]=value+weight;
        }
        static int Best(Dictionary<int,int> votes){
            return votes.OrderByDescending(x=>x.Value).ThenBy(x=>x.Key).Select(x=>x.Key).DefaultIfEmpty(Default).First();
        }
        // A two-sided opening is becoming solid. Keep its lower material
        // when usable, then try the top and the wall on the opposite side.
        internal static int Close(Face face,Face reverse){
            foreach(int id in new[]{face.Lower,face.Upper,reverse.Lower,reverse.Upper})
                if(Material(id))return id;
            return Blank;
        }
        internal static void Apply(Map map,List<string> report,bool legacy=false){
            if(legacy&&map.RoomTexture==Blank)map.RoomTexture=Default;
            var faces=map.Faces.ToDictionary(f=>f.Offset);
            var attached=new Dictionary<int,List<Wall>>();
            var vertices=new Dictionary<int,List<Face>>();
            var room=map.Sectors.Select(s=>new Dictionary<int,int>()).ToArray();
            foreach(var wall in map.Walls){
                foreach(int offset in new[]{wall.Face,wall.BackFace}){
                    Face f;
                    if(offset<0||!faces.TryGetValue(offset,out f))continue;
                    List<Wall> lines;
                    if(!attached.TryGetValue(offset,out lines))attached[offset]=lines=new List<Wall>();
                    lines.Add(wall);
                    foreach(int v in new[]{wall.Start,wall.End}){
                        List<Face> neighbors;
                        if(!vertices.TryGetValue(v,out neighbors))vertices[v]=neighbors=new List<Face>();
                        neighbors.Add(f);
                    }
                    Vote(room[f.Near],f.Upper,f.Solid?3:1);
                    if(!f.Solid)Vote(room[f.Near],f.Lower,1);
                }
            }
            int[] fallback=room.Select(Best).ToArray();
            int solid=0,upper=0,lower=0;
            // Group by exactly the bytes NativeCompiler shares. One original
            // face always yields one result. This cannot grow the face table.
            var tops=new Dictionary<Face,int>();
            var bottoms=new Dictionary<Face,int>();
            foreach(var group in map.Faces.GroupBy(f=>new{f.Near,Far=f.Solid?-1:f.Far,f.Upper,Lower=f.Solid?0:f.Lower})){
                var sample=group.First();
                var near=map.Sectors[sample.Near];
                var far=sample.Solid?null:map.Sectors[sample.Far];
                bool sky=far!=null&&near.CeilingTexture==255&&far.CeilingTexture==255;
                bool top=!sky&&(sample.Upper==Blank||(!legacy&&sample.Upper==0));
                bool bottom=far!=null&&(sample.Lower==Blank||(!legacy&&sample.Lower==0));
                if(!top&&!bottom)continue;
                var votes=new Dictionary<int,int>();
                if(!sample.Solid){
                    Vote(votes,sample.Upper,6);Vote(votes,sample.Lower,6);
                }
                foreach(Face face in group){
                    List<Wall> lines;
                    if(!attached.TryGetValue(face.Offset,out lines))continue;
                    foreach(Wall line in lines){
                        Face reverse;
                        if(!face.Solid&&faces.TryGetValue(line.Face==face.Offset?line.BackFace:line.Face,out reverse)){
                            Vote(votes,reverse.Upper,3);Vote(votes,reverse.Lower,3);
                        }
                        foreach(int v in new[]{line.Start,line.End})foreach(var neighbor in vertices[v]){
                            if(neighbor==face||neighbor.Near!=face.Near)continue;
                            Vote(votes,neighbor.Upper,neighbor.Solid?4:1);
                            if(!neighbor.Solid)Vote(votes,neighbor.Lower,1);
                        }
                    }
                }
                int color=votes.Count>0?Best(votes):fallback[sample.Near];
                foreach(var face in group){
                    if(top&&sample.Solid)solid++;
                    if(top&&!sample.Solid&&near.Ceiling>far.Ceiling)upper++;
                    if(bottom&&near.Floor<far.Floor)lower++;
                    if(top)tops[face]=color;
                    if(bottom)bottoms[face]=color;
                }
            }
            foreach(var change in tops)change.Key.Upper=change.Value;
            foreach(var change in bottoms)change.Key.Lower=change.Value;
            if(report!=null&&solid+upper+lower>0)report.Add(map.SourceMarker+" wall repair: filled "+
                solid+" solid, "+upper+" upper and "+lower+" lower exposed spans from adjacent or sector materials. Sky openings preserved.");
        }
    }
}
