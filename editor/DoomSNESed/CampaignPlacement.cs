using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // EM numbers are visible to the engine. A and B sections are only storage.
    // Keep a full permutation, including unused rows, so donor checks and
    // reclamation still have exactly one owner for every original section.
    public sealed class CampaignPlacement {
        public int[] Storage;
        public int BaronTag;
        public bool LinearExits,JoinBanks,PoolBanks;
        public Dictionary<string,string> Titles;

        internal static int Physical(Project project,int slot){
            return project.Placement==null?slot:project.Placement.Storage[slot];
        }
        internal static void Validate(Project project){
            var layout=project.Placement;
            if(layout==null)return;
            Bin.Require(project.CampaignSlots!=null&&layout.Storage!=null&&
                layout.Storage.OrderBy(i=>i).SequenceEqual(Enumerable.Range(0,27)),
                "Invalid PWAD map storage assignment. Reopen the original project.");
            Bin.Require(layout.BaronTag>=0&&layout.BaronTag<=255,"Invalid PWAD boss floor tag.");
            MapNames.OverrideSnapshot(layout.Titles);
        }
        internal static Dictionary<string,int> Copy(Dictionary<string,int> assignments){
            var copy=new Dictionary<string,int>(StringComparer.Ordinal);
            if(assignments!=null)foreach(var pair in assignments){
                Bin.Require(MapNames.SourceMarker(pair.Key)&&pair.Value>=0&&pair.Value<27,
                    "Choose a destination between E1M1 and E3M9 for each PWAD map.");
                copy.Add(pair.Key,pair.Value);
            }
            return copy;
        }
        // Explicit choices win, followed by the original E#M# marker. Maps
        // beyond E3 and displaced maps only use genuinely unassigned positions.
        internal static Dictionary<string,int> Targets(IEnumerable<string> selected,Dictionary<string,int> assignments){
            var levels=selected.Distinct().OrderBy(x=>x,StringComparer.Ordinal).ToArray();
            var manual=Copy(assignments);
            var result=new Dictionary<string,int>();
            var free=new SortedSet<int>(Enumerable.Range(0,27));
            foreach(string name in levels){
                int slot;
                if(!manual.TryGetValue(name,out slot))continue;
                Bin.Require(free.Remove(slot),"Two PWAD maps are assigned to "+MapNames.Slot(slot)+". Use Arrange maps to choose different destinations.");
                result.Add(name,slot);
            }
            foreach(string name in levels){
                int slot=MapNames.SourceSlot(name);
                if(slot>=0&&!result.ContainsKey(name)&&free.Remove(slot))result.Add(name,slot);
            }
            foreach(string name in levels.Where(n=>!result.ContainsKey(n))){
                // Planning may consider more than 27 markers. Only assigned
                // maps can be staged, with at most 27 actual positions.
                int slot=free.Count>0?free.Min:27+result.Count;
                result.Add(name,slot);free.Remove(slot);
            }
            return result;
        }
        internal static string[] Order(IEnumerable<string> selected,Dictionary<string,int> assignments){
            var levels=selected.ToArray();
            var targets=Targets(levels,assignments);
            return levels.OrderBy(n=>targets[n]).ToArray();
        }
        internal static void Arrange(Project project,WadFile wad,Dictionary<string,int> assignments,bool joinBanks=false){
            Validate(project);
            var maps=CampaignStorage.Playable(project).ToArray();
            Bin.Require(maps.Length>0&&maps.Length<=27&&maps.All(m=>MapNames.SourceMarker(m.SourceMarker))&&
                maps.Select(m=>m.SourceMarker).Distinct().Count()==maps.Length,"PWAD maps need unique source markers.");
            var targets=Targets(maps.Select(m=>m.SourceMarker),assignments);
            var storage=Enumerable.Repeat(-1,27).ToArray();
            var remaining=new SortedSet<int>(Enumerable.Range(0,27));
            var donors=new HashSet<int>();
            foreach(var map in maps){
                int logical=targets[map.SourceMarker],physical=Physical(project,map.Slot);
                Bin.Require(remaining.Remove(physical),"PWAD maps share one storage slot.");
                storage[logical]=physical;
                if(map.SpareDataSlot!=0)donors.Add(Physical(project,map.SpareDataSlot));
                if(map.ExtraGeometrySlot!=0)donors.Add(Physical(project,CampaignDataSpace.Block(map.ExtraGeometrySlot)));
            }
            // Zero is the project's 'no donor' sentinel and the engine's
            // start alias when a campaign doesn't include E1M1.
            if(storage[0]<0){
                int free=remaining.First(i=>!donors.Contains(i));
                storage[0]=free;remaining.Remove(free);
            }
            for(int i=1;i<27;i++)if(storage[i]<0&&remaining.Remove(i))storage[i]=i;
            for(int i=1;i<27;i++)if(storage[i]<0){storage[i]=remaining.Min;remaining.Remove(storage[i]);}
            int[] logicalOf=Enumerable.Range(0,27).Select(i=>Array.IndexOf(storage,Physical(project,i))).ToArray();
            foreach(var m in project.Maps){
                string old=MapNames.Slot(m.Slot);
                m.Slot=logicalOf[m.Slot];
                if(m.SourceMarker!=null&&(m.Name==m.SourceMarker+" (SNES)"||m.Name==old+" (from "+m.SourceMarker+")")){
                    string dest=MapNames.Slot(m.Slot);
                    m.Name=dest==m.SourceMarker?dest+" (SNES)":dest+" (from "+m.SourceMarker+")";
                }
                if(m.ExtraGeometrySlot!=0)m.ExtraGeometrySlot=logicalOf[CampaignDataSpace.Block(m.ExtraGeometrySlot)];
                if(m.SpareDataSlot!=0)m.SpareDataSlot=logicalOf[m.SpareDataSlot];
            }
            var titles=wad!=null?wad.Titles:project.Placement==null?null:project.Placement.Titles;
            int bossTag=wad==null?(project.Placement==null?0:project.Placement.BaronTag):
                maps.Any(m=>m.SourceMarker=="E1M8")?PwadBoss.MapTag(wad):0;
            project.Placement=new CampaignPlacement{Storage=storage,Titles=MapNames.OverrideSnapshot(titles),
                BaronTag=bossTag,JoinBanks=joinBanks||ExpandedCampaign.Uses(project),PoolBanks=PwadBankLayout.Uses(project)};
            project.Maps.Sort((a,b)=>a.Slot.CompareTo(b.Slot));
            project.CampaignSlots=maps.Select(m=>m.Slot).OrderBy(i=>i).ToArray();
        }
        // A standalone .sfc has no project file. Rebind the registered ranges
        // using exact starts from its native 24-bit table. Never infer free
        // bytes from a pointer into a range, or inflate an allocation.
        internal static void RestoreSections(Rom rom){
            if(!CampaignStorage.Routed(rom.Bytes))return;
            int[] all=Enumerable.Range(0,27).ToArray();
            var active=all.Where(i=>rom.Word(0x33b6,i)>0).ToArray();
            var a=all.Select(i=>rom.GetSection(i,"A")).ToArray();
            var b=all.Select(i=>rom.GetSection(i,"B")).ToArray();
            bool joined=ExpandedLevelSpace.Joined(rom.Bytes);
            var geometryAreas=joined?ExpandedCampaign.Geometry(a):a;
            var storage=Enumerable.Repeat(-1,27).ToArray();
            var remaining=new SortedSet<int>(all);
            bool alias=active.Contains(0)&&active.Any(i=>i>0&&rom.Far(0x32a8,i)==rom.Far(0x32a8,0)&&
                rom.Far(0x3566,i)==rom.Far(0x3566,0));
            foreach(int slot in active){
                if(slot==0&&alias)continue;
                int geometry=rom.Far(0x32a8,slot),data=rom.Far(0x3566,slot);
                int physical=geometry<ExpandedLevelSpace.First?
                    Array.FindIndex(geometryAreas,s=>s.Size>0&&s.Start==geometry):
                    Array.FindIndex(b,s=>s.Size>0&&s.Start==data);
                // Both groups can be in independently checked expansion banks.
                if(geometry>=ExpandedLevelSpace.First&&data>=ExpandedLevelSpace.First)continue;
                if(physical<0||!remaining.Remove(physical)){
                    Bin.Require(!joined,"Invalid or duplicate map storage in this expanded campaign.");
                    return;
                }
                if(joined)Bin.Require(data>=ExpandedLevelSpace.First||data==b[physical].Start,
                    "Unexpected map data in this expanded campaign.");
                storage[slot]=physical;
            }
            if(alias){
                // Slot zero mirrors the first level. Own each allocation once.
                int blank=remaining.Where(i=>a[i].Size==0&&b[i].Size==0).DefaultIfEmpty(-1).First();
                if(blank<0)return;
                storage[0]=blank;remaining.Remove(blank);
            }
            foreach(int slot in active.Where(i=>storage[i]<0)){
                // Do not hide a used donor or a geometry extension under a
                // wholly expanded map. Both starts are verified below by
                // ExpandedLevelSpace before any map can be opened.
                int spare=remaining.OrderBy(i=>a[i].Size==0?0:1).ThenBy(i=>i).First();
                storage[slot]=spare;remaining.Remove(spare);
            }
            foreach(int i in all)if(storage[i]<0&&remaining.Remove(i))storage[i]=i;
            foreach(int i in all)if(storage[i]<0){storage[i]=remaining.Min;remaining.Remove(storage[i]);}
            var ac=geometryAreas.Select(s=>new Section{Start=s.Start,Size=s.Size}).ToArray();
            var bc=b.Select(s=>new Section{Start=s.Start,Size=s.Size}).ToArray();
            foreach(int slot in all){
                int source=storage[slot];
                a[slot].Start=ac[source].Start;a[slot].Size=ac[source].Size;
                b[slot].Start=bc[source].Start;b[slot].Size=bc[source].Size;
            }
        }
        internal static void WriteTables(Rom rom,byte[] image){
            var project=rom.Project;
            if(project.Placement==null)return;
            Validate(project);
            foreach(int table in Rom.Tables){
                int size=table==0x32a8||table==0x3566?4:2;
                int start=Rom.TableBank+table;
                for(int slot=0;slot<27;slot++)
                    Buffer.BlockCopy(rom.Bytes,start+size*Physical(project,slot),image,start+size*slot,size);
            }
        }
    }
}
