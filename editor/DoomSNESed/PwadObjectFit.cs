using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // Only the explicit oversize-map option may thin a population. Keep the
    // real skill masks. The 84 placed mobiles leave 16 slots for projectiles.
    internal static class PwadObjectFit {
        internal const int Mobile=84,Fixed=180;
        internal static bool Protected(int type) {
            return type<6||(type>=12&&type<=27)||(type>=40&&type<=48)||type>=64;
        }
        static int Priority(int type) {
            if(type>=6&&type<=11)return type>=10?16:12;
            if(type==28||type==30||type==32||type==34||type==36)return 12;
            if(type>=29&&type<=37)return 16;
            if(type==49)return 7;
            if(type>=50)return 3;
            return 5;
        }
        static int Cell(Thing t){
            return ((t.X+32768)/640)*128+((t.Y+32768)/640);
        }
        static bool Active(Thing t,int skill,bool moving){
            return (t.Flags&(skill|0x50))==(skill|(moving?0x40:0));
        }

        internal static int Peak(Map map,bool moving){
            return new[]{1,2,4}.Max(skill=>map.Things.Count(t=>Active(t,skill,moving)));
        }
        static void FitPool(Map m,int bit,bool moving,List<string> report) {
            int limit=moving?Mobile:Fixed;
            var active=m.Things.Where(t=>Active(t,bit,moving)).ToList();
            if(active.Count<=limit)return;
            var options=active.Where(t=>!Protected(t.Type)).ToList();
            int need=active.Count-limit;
            Bin.Require(need<=options.Count,"Protected starts, destinations, weapons, keys, power-ups and bosses exceed the "+(moving?"moving":"fixed")+" object pool. Edit the map to choose what to keep.");
            var kept=new HashSet<Thing>();
            // Competing groups take turns. Prefer a new part of the level
            // and a different species over yet another object in a cluster.
            // Priority ties follow original WAD order. Keep shared placements
            // across skill levels where possible.
            var typeCount=new int[64];
            var regions=new Dictionary<int,int>();
            var cellTypes=new Dictionary<int,int>();
            while(kept.Count<options.Count-need) {
                Thing best=null;double top=-1;
                foreach(var t in options) {
                    if(kept.Contains(t))continue;
                    int cell=Cell(t),near,similar;
                    regions.TryGetValue(cell,out near);cellTypes.TryGetValue(cell*64+t.Type,out similar);
                    double score=Priority(t.Type)*(typeCount[t.Type]==0?2.0:1.0)*((t.Flags&(bit-1))!=0?1.12:1.0)
                        /((1.0+near*.23)*(1.0+similar));
                    if(score>top){top=score;best=t;}
                }
                kept.Add(best);typeCount[best.Type]++;
                int area=Cell(best),key=area*64+best.Type,n;
                regions.TryGetValue(area,out n);regions[area]=n+1;
                cellTypes.TryGetValue(key,out n);cellTypes[key]=n+1;
            }
            var drop=options.Where(t=>!kept.Contains(t)).ToList();
            foreach(var t in drop)t.Flags&=~bit;
            int skill=bit==1?1:bit==2?2:3;
            string detail=moving?(need==1?"non-boss enemy":"non-boss enemies"):string.Join(", ",drop.GroupBy(t=>t.Type==49?"barrels":t.Type>=50?"scenery":t.Type>=38?"bonuses":"ammo or health")
                .Select(g=>g.Count()+" "+(g.Count()!=1?g.Key:g.Key=="barrels"?"barrel":g.Key=="bonuses"?"bonus":g.Key)));
            report.Add("FIT skill "+skill+" "+(moving?"moving":"fixed")+" objects "+active.Count+" -> "+limit+". Removed "+(moving?need+" ":"")+detail+" for this skill.");
        }
        internal static void Apply(Map map,List<string> report){
            foreach(int bit in new[]{1,2,4}){
                FitPool(map,bit,true,report);
                FitPool(map,bit,false,report);
            }
            map.Things.RemoveAll(t=>(t.Flags&7)==0);
        }
    }
}
