using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    internal static class PwadCompatibility {
        // Some vanilla maps close a door or decorative sliver by sinking
        // its ceiling a few units below the floor. DoomFX represents a closed
        // sector with equal heights. Keep the floor and its step relationships.
        internal static void ClosedSectors(Map map,bool substitutions,List<string> report){
            for(int i=0;i<map.Sectors.Count;i++){
                var sector=map.Sectors[i];
                if(sector.Ceiling>=sector.Floor)continue;
                int overlap=sector.Floor-sector.Ceiling;
                Bin.Require(substitutions&&overlap<=24&&sector.Floor<=4096&&sector.Ceiling>=-4096,
                    map.SourceMarker+" sector "+i+" has a ceiling below the floor by "+overlap+
                    " units. "+(overlap<=24?"Enable substitutions for a fully closed native sector.":"Check the source geometry."));
                sector.Ceiling=sector.Floor;
                report.Add("SUBSTITUTION: "+map.SourceMarker+" sector "+i+" closed at floor height "+sector.Floor+
                    " (ceiling was "+overlap+" units below it).");
            }
        }
        // GetSectorDonut in ripdoom3.asm assumes the ring is numbered
        // immediately before its pillar. PC maps make the link by adjacency.
        // Resolve an unambiguous single ring without renumbering any sectors.
        internal static int DonutRing(Map map,int center){
            var adjacent=GeometryTools.Neighbors(map,center);
            if(adjacent.Count==1){
                int ring=adjacent[0];
                var outside=GeometryTools.Neighbors(map,ring).Where(i=>i!=center).ToArray();
                if(outside.Length==1&&map.Sectors[ring].Floor<map.Sectors[outside[0]].Floor&&
                    map.Sectors[outside[0]].Floor<map.Sectors[center].Floor)return ring;
            }
            return center-1;
        }
        // Translating the whole world by complete 128-unit blocks preserves
        // collision cells, texture alignment, teleports and relative distances.
        static int Translation(int min,int max){
            if(min>=-8192&&max<=8192)return 0;
            int by=(int)Math.Round(-(min+max)/256.0)*128;
            Bin.Require(min+by>=-8192&&max+by<=8192,"This level spans more than the native coordinate range.");
            return by;
        }
        internal static bool CenterIfNeeded(Map map,List<string> report){
            if(map.Vertices.Count==0)return false;
            int x=Translation(map.Vertices.Min(p=>p.X),map.Vertices.Max(p=>p.X));
            int y=Translation(map.Vertices.Min(p=>p.Y),map.Vertices.Max(p=>p.Y));
            if(x==0&&y==0)return false;
            foreach(var point in map.Vertices){point.X+=x;point.Y+=y;}
            foreach(var thing in map.Things){thing.X+=x;thing.Y+=y;}
            report.Add(map.SourceMarker+" translated all vertices and objects together by ("+x+", "+y+") to fit native coordinates.");
            return true;
        }
        // Some PWAD editors leave deleted rooms in SECTORS, complete with
        // tags and effects. Follow both sides of actual linedefs, including
        // disconnected rooms and control sectors. Orphans must not consume
        // native tag numbers, start tasks, or require materials to be mapped.
        internal static HashSet<int> DetachedSectors(string level,byte[] sectors,byte[] lines,byte[] sides,List<string> report){
            var used=new bool[sectors.Length/26];
            var triggers=new HashSet<int>();
            for(int p=0;p<lines.Length;p+=14){
                int tag=Bin.U16(lines,p+8);
                if(tag!=0&&Bin.U16(lines,p+6)!=0)triggers.Add(tag);
                for(int offset=10;offset<=12;offset+=2){
                    int side=Bin.U16(lines,p+offset);
                    if(offset==12&&side==65535)continue;
                    Bin.Require(side<sides.Length/30,level+" linedef "+p/14+" has an invalid sidedef index.");
                    int sector=Bin.U16(sides,side*30+28);
                    Bin.Require(sector<used.Length,level+" sidedef "+side+" references an invalid sector.");
                    used[sector]=true;
                }
            }
            if(used.All(v=>v))return null;
            var liveTags=new HashSet<int>();
            var detached=new HashSet<int>();
            for(int i=0;i<used.Length;i++){
                if(used[i])liveTags.Add(Bin.U16(sectors,i*26+24));
                else detached.Add(i);
            }
            var marked=new List<int>();
            foreach(int i in detached.OrderBy(id=>id)){
                int tag=Bin.U16(sectors,i*26+24);
                if(tag==0&&Bin.U16(sectors,i*26+22)==0)continue;
                // Do not turn a broken link into an apparently valid map.
                // The normal donut guard in RemoveUnused also checks adjacency.
                if(triggers.Contains(tag)||(level=="E1M8"&&tag==666))
                    Bin.Require(liveTags.Contains(tag),level+" tag "+tag+
                        " targets only unused sectors, including sector "+i+". Reconnect the intended target in the PWAD.");
                marked.Add(i);
            }
            if(marked.Count!=0&&report!=null)report.Add("SUBSTITUTION: "+level+" found "+detached.Count+
                " unused sector records. Ignored stale tags or effects on "+marked.Count+" (source sectors "+
                string.Join(", ",marked)+"). All live targets retained.");
            return detached;
        }

        internal static void RemoveUnused(Map map,List<string> report) {
            var used=new HashSet<int>(map.Faces.Select(f=>f.Near));
            var doors=new HashSet<int>(map.Walls.Where(w=>w.BackFace>=0&&EngineActions.Doors[w.Type]==1)
                .Select(w=>GeometryTools.Far(map,w)));
            int removed=0;
            foreach(var wall in map.Walls.Where(w=>w.BackFace<0&&w.Type==1&&w.Tag==0)){
                int sector=GeometryTools.Near(map,wall);
                if(doors.Contains(sector)&&map.Sectors[sector].Floor==map.Sectors[sector].Ceiling){
                    wall.Type=0;removed++;
                }
            }
            if(removed>0)report.Add("Ignored "+removed+" redundant door actions on solid door tracks. The two-sided manual door controls remain.");
            if(used.Count==map.Sectors.Count)return;
            var ids=new int[map.Sectors.Count];
            int count=0;
            for(int i=0;i<ids.Length;i++){
                var sector=map.Sectors[i];ids[i]=count;
                if(used.Contains(i)){count++;continue;}
                Bin.Require(sector.Tag==0&&sector.Type==0&&sector.Motion==SectorMotion.None&&
                    !(i+1<map.Sectors.Count&&map.Walls.Any(w=>w.Type==9&&w.Tag==map.Sectors[i+1].Tag)),
                    "Unused sector "+i+" has an action or a linked tag. Remove or reconnect it before converting.");
            }
            foreach(var f in map.Faces){
                f.Near=ids[f.Near];
                if(f.Far>=0)f.Far=ids[f.Far];
            }
            map.Sectors=map.Sectors.Where((s,i)=>used.Contains(i)).ToList();
            report.Add("Removed "+(ids.Length-count)+" unused sector records with no sidedefs.");
        }

        // The native teleporter walks tagged sectors in ascending order,
        // then searches each sector's object chain for a destination (DoomFX
        // rlmove7.a, _GTeleport3). The search has no end-of-table check.
        // Preserve that order and the actual spot skill masks when assigning
        // a real tag to a PC tag-zero destination group.
        static Dictionary<int,int> TeleportSpots(Map map){
            var spots=new Dictionary<int,int>();
            var faces=map.Faces.ToDictionary(f=>f.Offset);
            foreach(var thing in map.Things.Where(t=>t.Type==5&&(t.Flags&16)==0)){
                int id=GeometryTools.SectorAt(map,new Point(thing.X,thing.Y),faces);
                if(id<0)continue;
                int skills;
                spots.TryGetValue(id,out skills);
                spots[id]=skills|(thing.Flags&7);
            }
            return spots;
        }
        static bool Teleport(Wall line){return line.Type==39||line.Type==97;}
        static void RequireSpots(Map map,int tag,int mask){
            if(mask==7)return;
            var missing=Enumerable.Range(1,3).Where(skill=>(mask&(1<<(skill-1)))==0).ToArray();
            string label=tag==0?"untagged teleport group":"teleport tag "+tag;
            throw new System.IO.InvalidDataException((map.SourceMarker??map.Name)+" "+label+
                " has no single-player destination on "+(missing.Length==1?"skill ":"skills ")+
                string.Join(", ",missing)+". Check the sector tag and skill flags on teleport destinations (PC thing 14).");
        }
        internal static void ResolveZeroTags(Map map,IEnumerable<int> reserved,List<string> report){
            var teleports=map.Walls.Where(w=>w.Tag==0&&Teleport(w)).ToArray();
            if(teleports.Length!=0){
                var targets=TeleportSpots(map).Where(p=>map.Sectors[p.Key].Tag==0).ToArray();
                RequireSpots(map,0,targets.Aggregate(0,(mask,t)=>mask|t.Value));
                var used=new HashSet<int>(reserved);
                used.UnionWith(map.Sectors.Select(s=>s.Tag));
                used.UnionWith(map.Walls.Select(w=>w.Tag));
                int tag=Enumerable.Range(1,254).FirstOrDefault(n=>!used.Contains(n));
                Bin.Require(tag!=0,map.SourceMarker+" has no free native tag for its unnumbered teleports.");
                foreach(var target in targets)map.Sectors[target.Key].Tag=tag;
                foreach(var line in teleports)line.Tag=tag;
                report.Add("SUBSTITUTION: "+map.SourceMarker+" assigned tag "+tag+" to "+teleports.Length+
                    " tag-zero teleport lines and "+targets.Length+" destination sectors. Kept the original sector search order.");
            }
            // Do not turn an untagged lift call into a call to every
            // untagged sector, or give away a remotely lowered platform.
            // Only drop redundant calls facing a raised platform with a
            // working, separately tagged lower-to-lowest-floor control.
            for(int i=0;i<map.Walls.Count;i++){
                var line=map.Walls[i];
                if(line.Type!=62||line.Tag!=0)continue;
                var face=GeometryTools.Front(map,line);
                if(face.Far<0)continue;
                var far=map.Sectors[face.Far];
                if(far.Tag==0||far.Floor<=map.Sectors[face.Near].Floor)continue;
                int lower=map.Walls.FindIndex(w=>w.Tag==far.Tag&&(w.Type==23||w.Type==38||w.Type==82));
                if(lower<0)continue;
                line.Type=0;
                report.Add("SUBSTITUTION: "+map.SourceMarker+" linedef "+i+
                    " has an untagged lift switch (62). Cleared this switch and kept the wall. Linedef "+
                    lower+" still lowers the platform.");
            }
        }
        internal static void ValidateTeleports(Map map){
            var masks=map.Walls.Where(Teleport).Select(w=>w.Tag).Distinct().ToDictionary(tag=>tag,tag=>0);
            if(masks.Count==0)return;
            foreach(var spot in TeleportSpots(map)){
                int tag=map.Sectors[spot.Key].Tag;
                if(masks.ContainsKey(tag))masks[tag]|=spot.Value;
            }
            foreach(var group in masks)RequireSpots(map,group.Key,group.Value);
        }

        // Keep the native Use activation and write the PC destination
        // height into the floor table. The game reads that height from
        // the map (ripdoom3.asm GetSectorF24/GetSectorLIC, rlfloors.a).
        internal static int PcAction(Wall line) {
            if(line.Type==14&&line.SourceFloorAction==15)return 15;
            if(line.Type==18&&(line.SourceFloorAction==101||line.SourceFloorAction==55))return line.SourceFloorAction;
            return line.Type;
        }
        internal static string FloorMethod(Wall line) {
            if(line.Type==14&&line.SourceFloorAction==15)return "GetSectorF24";
            if(line.Type==18&&line.SourceFloorAction==101)return "GetSectorLIC";
            if(line.Type==18&&line.SourceFloorAction==55)return "GetSectorLIC8";
            return EngineActions.Floors[EngineActions.Index(line)];
        }
        internal static void ValidateFloorSwitches(Map map){
            foreach(var group in map.Walls.Where(w=>(w.Type==14||w.Type==18)&&w.Tag>0)
                         .GroupBy(w=>new{w.Tag,w.Type})){
                Bin.Require(group.Select(FloorMethod).Distinct().Count()==1,
                    "Tag "+group.Key.Tag+" has conflicting targets for floor action "+group.Key.Type+
                    ". The SNES floor table stores one destination per action and tag. Use a separate tag or match the actions.");
            }
        }

        // Reopening an exported ROM must retain the target even when the
        // PC WAD is absent. Only recognize an unambiguous computed height.
        internal static void ReadFloorSwitches(Rom rom,Map map) {
            int p=rom.B(map.Slot,0x36aa),end=rom.B(map.Slot,0x36e0);
            if(end>rom.Bytes.Length||p<0||end<=p)return;
            while(p+3<=end&&rom.Bytes[p]!=255) {
                int tag=rom.Bytes[p++],type=rom.Bytes[p++],count=rom.Bytes[p++];
                if(p+8*count>end)return;
                if((type==14||type==18)&&tag>0&&count>0){
                    bool matches=true,distinct=false;int source=0;
                    for(int i=0;i<count;i++){
                        int offset=p+i*8,s=rom.Bytes[offset],z=Bin.S16(rom.Bytes,offset+1);
                        if(s>=map.Sectors.Count||map.Sectors[s].Tag!=tag){matches=false;break;}
                        var current=map.Sectors[s];
                        if(type==14){
                            if(z!=current.Floor+24){matches=false;break;}
                            distinct=true;continue;
                        }
                        var sides=GeometryTools.Neighbors(map,s).Select(n=>map.Sectors[n]).ToArray();
                        if(sides.Length==0){matches=false;break;}
                        int gap=Math.Min(current.Ceiling,sides.Min(v=>v.Ceiling))-z;
                        int method=gap==0?101:gap==8?55:0;
                        if(method==0||source!=0&&source!=method){matches=false;break;}
                        source=method;
                        if(sides.Where(v=>v.Floor>current.Floor).Select(v=>v.Floor).DefaultIfEmpty(int.MaxValue).Min()!=z)distinct=true;
                    }
                    if(matches&&distinct)foreach(var line in map.Walls.Where(w=>w.Type==type&&w.Tag==tag))
                        line.SourceFloorAction=type==14?15:source;
                }
                p+=8*count;
            }
        }

        // Count signed edges by sector and vertex. A single inverted pair
        // leaves exactly four imbalances of +/-2. Never try to close gaps,
        // change a door's orientation or guess the side of a height change.
        internal static void RepairPortalDirections(Map map,List<string> report) {
            var counts=new Dictionary<long,int>();
            Func<int,int,long> key=(s,v)=>((long)s<<32)|(uint)v;
            Func<int,int,int> balance=(s,v)=>{int n;return counts.TryGetValue(key(s,v),out n)?n:0;};
            Action<int,int,int> add=(s,v,n)=>counts[key(s,v)]=balance(s,v)+n;
            foreach(var wall in map.Walls) {
                var face=GeometryTools.Front(map,wall);
                add(face.Near,wall.Start,1);add(face.Near,wall.End,-1);
                if(face.Far>=0){add(face.Far,wall.Start,-1);add(face.Far,wall.End,1);}
            }
            if(counts.Values.All(n=>n==0))return;
            int repaired=0;
            foreach(var wall in map.Walls) {
                var f=GeometryTools.Front(map,wall);
                int a=f.Near,b=f.Far,u=wall.Start,v=wall.End;
                if(b<0||a==b||EngineActions.Doors[wall.Type]==1||
                   balance(a,u)!=2||balance(a,v)!=-2||balance(b,u)!=-2||balance(b,v)!=2)continue;
                Sector x=map.Sectors[a],y=map.Sectors[b];
                if(x.Floor!=y.Floor||x.Ceiling!=y.Ceiling||x.Type!=y.Type||x.Tag!=y.Tag)continue;
                int temp=wall.Face;wall.Face=wall.BackFace;wall.BackFace=temp;
                add(a,u,-2);add(a,v,2);add(b,u,2);add(b,v,-2);repaired++;
            }
            if(repaired>0)report.Add("Repaired reversed sidedef pairs on "+repaired+" matching portals. Linedef directions, triggers and coordinates preserved.");
        }
    }
}
