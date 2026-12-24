using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // Optional geometric alternative to leaving all decorative ridges intact.
    // Every island of a shared record must be a complete thin rectangle, with
    // the same static lower floor on both long sides. Never flatten stairs.
    internal static class PwadViewTrim {
        sealed class Edge {
            public Wall Line;
            public int Other,X0,X1,Y0,Y1;
            public bool Spans(int x0,int y0,int x1,int y1){
                return X0==x0&&X1==x1&&Y0==y0&&Y1==y1;
            }
        }
        sealed class Band {
            public Edge A,B,From,To;
            public int Left,Right,Top,Bottom;
        }
        static bool Pair(List<Edge> sides,List<Band> result){
            while(sides.Count!=0){
                var a=sides.FirstOrDefault(e=>e.X1-e.X0>=128||e.Y1-e.Y0>=128);
                if(a==null||a.Other<0)return false;
                bool horizontal=a.Y0==a.Y1;
                var b=sides.FirstOrDefault(e=>e!=a&&e.Other==a.Other&&
                    (horizontal?e.X0==a.X0&&e.X1==a.X1&&Math.Abs(e.Y0-a.Y0)<=16:
                        e.Y0==a.Y0&&e.Y1==a.Y1&&Math.Abs(e.X0-a.X0)<=16));
                if(b==null)return false;
                int left=Math.Min(a.X0,b.X0),right=Math.Max(a.X1,b.X1);
                int top=Math.Max(a.Y1,b.Y1),bottom=Math.Min(a.Y0,b.Y0);
                if(left==right||top==bottom)return false;
                sides.Remove(a);sides.Remove(b);
                var from=sides.FirstOrDefault(e=>e.Spans(left,bottom,horizontal?left:right,horizontal?top:bottom));
                var to=sides.FirstOrDefault(e=>e.Spans(horizontal?right:left,horizontal?bottom:top,right,top));
                if(from==null||to==null)return false;
                sides.Remove(from);sides.Remove(to);
                result.Add(new Band{A=a,B=b,From=from,To=to,Left=left,Right=right,Bottom=bottom,Top=top});
            }
            return result.Count>0;
        }
        // Plain markers keep the original empty-strip project format. The
        // suffix is stored only in this option, never in the map name.
        internal static readonly string[] Choices={
            "Lower empty raised strips",
            "Lower strips, including ones with pickups",
            "Simplify short steps and strips",
            "Make unreachable shelves solid",
            "Combine steps, strips and shelves"
        };
        static string Key(string name,int mode){return mode==1?name:name+"#"+mode;}
        internal static int Get(IEnumerable<string> selected,string name){
            if(selected!=null)for(int mode=1;mode<=Choices.Length;mode++)
                if(selected.Contains(Key(name,mode)))return mode;
            return 0;
        }
        internal static void Set(HashSet<string> selected,string name,int mode){
            for(int i=1;i<=Choices.Length;i++)selected.Remove(Key(name,i));
            if(mode>0&&mode<=Choices.Length)selected.Add(Key(name,mode));
        }
        internal static string Describe(int mode,int count){
            if(mode<=2)return "lowered "+count+(mode==1?" empty":"")+" raised strip"+(count==1?"":"s")+" by at most 16 units";
            return Choices[mode-1]+" ("+count+" surface changes)";
        }
        internal static string Effect(int mode){
            if(mode==1)return "Empty strips only. Floors can change by up to 16 units.";
            if(mode==2)return "Objects keep their positions and follow the lowered floor (up to 16 units).";
            if(mode==4)return "High shelves become solid. Check sight lines and shooting through gaps.";
            return "Strips may lower by 16 units, steps by up to 23 more. Check pickups, movement and sight lines.";
        }
        internal static Map Preview(Map original,int mode,out int count){
            if(mode==1||mode==2)return Strips(original,mode==2,out count);
            count=0;if(mode<3||mode>5)return null;
            var map=PwadGeometryFit.Copy(original);
            if(mode!=4){
                var strips=Strips(map,true,out count);
                if(strips!=null)map=strips;
                var before=map.Sectors.Select(s=>s.Floor).ToArray();
                PwadGeometryFit.Steps(map,24,0);
                count+=map.Sectors.Where((s,i)=>s.Floor!=before[i]).Count();
                int n=map.Sectors.Count;
                PwadGeometryFit.Share(map,0);
                count+=n-map.Sectors.Count;
            }
            if(mode>=4){
                int n=map.Sectors.Count;
                PwadGeometryFit.SolidTrim(map,128);
                count+=n-map.Sectors.Count;
            }
            return count==0?null:map;
        }
        internal static Map Preview(Map original,out int count){return Strips(original,false,out count);}
        static Map Strips(Map original,bool includeOccupied,out int count){
            count=0;
            var map=PwadGeometryFit.Copy(original);
            var locked=PwadGeometryFit.Locked(map);
            var held=new HashSet<int>(locked);
            var faces=map.Faces.ToDictionary(f=>f.Offset);
            var shared=new HashSet<int>(map.Walls.SelectMany(w=>new[]{w.Face,w.BackFace}).Where(n=>n>=0)
                .GroupBy(n=>n).Where(g=>g.Count()>1).Select(g=>g.Key));
            int[] parent=Enumerable.Range(0,map.Sectors.Count).ToArray();
            var borders=map.Sectors.Select(s=>new List<Edge>()).ToArray();
            foreach(var w in map.Walls){
                var face=faces[w.Face];var a=map.Vertices[w.Start];var b=map.Vertices[w.End];
                foreach(int i in new[]{face.Near,face.Far}){
                    if(i<0)continue;
                    if(w.Type!=0||w.Tag!=0||w.TextTrigger!=null||face.Near==face.Far||shared.Contains(w.Face)||shared.Contains(w.BackFace)||
                       (face.Far>=0&&w.Flags!=0)||(a.X!=b.X&&a.Y!=b.Y))held.Add(i);
                    borders[i].Add(new Edge{Line=w,Other=i==face.Near?face.Far:face.Near,
                        X0=Math.Min(a.X,b.X),Y0=Math.Min(a.Y,b.Y),X1=Math.Max(a.X,b.X),Y1=Math.Max(a.Y,b.Y)});
                }
            }
            var drop=new HashSet<Wall>();
            for(int i=0;i<parent.Length;i++){
                if(held.Contains(i)||borders[i].Count%4!=0)continue;
                var pairs=new List<Band>();
                if(!Pair(new List<Edge>(borders[i]),pairs))continue;
                int target=pairs[0].A.Other;
                if(locked.Contains(target)||target==i||pairs.Any(e=>e.A.Other!=target))continue;
                var band=map.Sectors[i];var outer=map.Sectors[target];
                if(outer.Floor>=band.Floor||band.Floor-outer.Floor>16||
                    outer.Ceiling!=band.Ceiling||outer.CeilingTexture!=band.CeilingTexture||
                    outer.Darkness!=band.Darkness||outer.NeighborDarkness!=band.NeighborDarkness||
                    band.Ceiling-band.Floor<56)continue;
                // Preserve both directions of travel at every short end.
                if(borders[i].Any(e=>e.Other>=0&&(locked.Contains(e.Other)||
                    Math.Abs(map.Sectors[e.Other].Floor-band.Floor)>24||
                    Math.Abs(map.Sectors[e.Other].Floor-outer.Floor)>24||
                    Math.Min(band.Ceiling,map.Sectors[e.Other].Ceiling)-Math.Max(band.Floor,map.Sectors[e.Other].Floor)<56)))continue;
                // Identical strips can share a sector but hold different
                // pickups. Keep occupied islands by default.
                int reduced=0;
                foreach(var pair in pairs){
                    if(!includeOccupied&&map.Things.Any(t=>t.X>=pair.Left&&t.X<=pair.Right&&t.Y>=pair.Bottom&&t.Y<=pair.Top))continue;
                    foreach(var cap in new[]{pair.From,pair.To}){
                        foreach(int id in new[]{cap.Line.Face,cap.Line.BackFace}){
                            if(id<0)continue;
                            var face=faces[id];
                            if(face.Near==i)face.Near=target;
                            if(face.Far==i)face.Far=target;
                        }
                    }
                    drop.Add(pair.A.Line);drop.Add(pair.B.Line);reduced++;
                }
                if(reduced==pairs.Count)parent[i]=target;
            }
            if(drop.Count==0)return null;
            count=drop.Count/2;
            map.Walls.RemoveAll(w=>drop.Contains(w));
            PwadGeometryFit.Compact(map);
            PwadGeometryFit.Remap(map,parent,false);
            return map;
        }
    }
}
