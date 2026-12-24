using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // EM geometry and sector/object data have independent 24-bit base
    // pointers. The offsets within each group must stay in a single bank.
    // A selected map can use a *whole* omitted geometry allocation for its
    // second group. No unverified empty bytes or expanded banks are assumed.
    internal static class CampaignDataSpace {
        static int At(int slot){return Rom.TableBank+0x3566+4*slot;}
        static bool BankLocal(Section s){
            return s.Size>0&&s.Start>=0&&s.Start+s.Size<=0x200000&&
                (s.Start>>16)==((s.Start+s.Size-1)>>16);
        }
        // Preserve the rare pairs that can store a large contiguous map.
        // Spending the small tail on an early object list can otherwise make
        // a later map impossible even if many other tables are still free.
        internal static HashSet<int> Pairs(Rom rom,List<int> available){
            var paired=new HashSet<int>();
            if(!rom.IsModified)foreach(int i in available){
                var a=rom.GetSection(i,"A");
                foreach(int j in available){
                    var next=rom.GetSection(j,"A");
                    if(i!=j&&a.Start+a.Size==next.Start&&Combined(a,next)!=null){
                        paired.Add(i);paired.Add(j);
                    }
                }
            }
            return paired;
        }
        internal static int Find(Rom rom,IEnumerable<int> available,int slot,int needed,HashSet<int> paired){
            if(rom.IsModified)return 0;
            return available.Where(i=>i>0&&i!=slot).Where(i=>{
                var s=rom.GetSection(i,"A");
                return BankLocal(s)&&s.Size>=needed&&s.Start==rom.Far(0x32a8,i);
            }).OrderBy(i=>paired.Contains(i)).ThenBy(i=>rom.GetSection(i,"A").Size).ThenBy(i=>i).FirstOrDefault();
        }
        static Section Combined(Section a,Section b) {
            var joined=new Section{Name=a.Name,Start=a.Start,Size=a.Size+b.Size};
            return a.Start+a.Size==b.Start&&BankLocal(joined)?joined:null;
        }
        // Zero in a saved project means "no extra geometry". During physical
        // planning only, -1 identifies block 0. Arrange always translates it
        // to an unused, positive logical slot before saving or compiling.
        const int BlockZero=-1;
        internal static int Block(int entry){return entry==BlockZero?0:entry;}
        internal static int Extension(Rom rom,IEnumerable<int> available,int slot,int needed){
            if(rom.IsModified)return 0;
            Section own=rom.GetSection(slot,"A");
            if(own.Size>=needed||rom.Far(0x32a8,slot)!=own.Start)return 0;
            foreach(int i in available.Where(s=>s!=slot)){
                Section next=rom.GetSection(i,"A");
                var joined=Combined(own,next);
                if(joined!=null&&joined.Size>=needed&&rom.Far(0x32a8,i)==next.Start)return i==0?BlockZero:i;
            }
            return 0;
        }
        static void ValidateDonor(Rom rom,Map map,byte[] image,int donor){
            var slots=rom.Project.CampaignSlots;
            Bin.Require(!rom.IsModified&&slots!=null&&slots.Contains(map.Slot)&&!slots.Contains(donor)&&
                donor>0&&donor<27&&rom.Project.Maps.Any(v=>v.Slot==donor)&&
                // The planner measures the project before the omitted
                // slots are cleared. Writes must see an actual empty slot.
                (image==null||CampaignStorage.Empty(image,donor))&&
                CampaignStorage.Playable(rom.Project).Sum(v=>(v.SpareDataSlot==donor?1:0)+(v.ExtraGeometrySlot==donor?1:0))==1,
                "Invalid or shared map allocation. Reconvert the selected campaign from the base ROM.");
        }
        static void Claim(Section area,List<Section> free){
            var owned=free.Where(s=>s.Start<area.Start+area.Size&&area.Start<s.Start+s.Size).ToList();
            Bin.Require(owned.Count==1&&owned[0].Start==area.Start&&owned[0].Size==area.Size,
                "Another asset needs this level's reserved space. Rebuild with fewer maps or assets.");
            free.Remove(owned[0]);
        }
        internal static Section Geometry(Rom rom,Map map,byte[] image,List<Section> free=null){
            if(PwadBankLayout.Uses(rom.Project))return PwadBankLayout.Read(image,map.Slot,1);
            if((map.ExpandedGroups&ExpandedLevelSpace.Geometry)!=0)
                return ExpandedLevelSpace.Destination(rom,map,image,free,ExpandedLevelSpace.Geometry);
            var a=rom.GetSection(map.Slot,"A");
            if(map.ExtraGeometrySlot==0)return a;
            ValidateDonor(rom,map,image,map.ExtraGeometrySlot);
            var next=rom.GetSection(map.ExtraGeometrySlot,"A");
            var joined=Combined(a,next);
            Bin.Require(joined!=null&&rom.Far(0x32a8,map.Slot)==a.Start&&rom.Far(0x32a8,map.ExtraGeometrySlot)==next.Start,
                "The additional geometry space is outside this map's bank.");
            if(free!=null){
                Claim(next,free);
                rom.Budget.MapBytesReclaimed-=next.Size;
                rom.Budget.Capacity-=next.Size;
            }
            return joined;
        }
        internal static void RecognizeGeometry(Rom rom){
            if(!CampaignStorage.HasOmittedMaps(rom.Bytes))return;
            foreach(var map in rom.Project.Maps){
                var a=rom.GetSection(map.Slot,"A");
                if(rom.Far(0x32a8,map.Slot)!=a.Start||map.Faces.Count==0)continue;
                int end=rom.A(map.Slot,0x3530)+map.Faces.Max(f=>f.Offset+(f.Solid?2:4));
                if(end<=a.Start+a.Size)continue;
                // Only join an immediately following unused registered
                // geometry block, and only if live faces actually reach it.
                var next=rom.Sections.FirstOrDefault(q=>q.Size>0&&q.Start==a.Start+a.Size&&q.Name.EndsWith("_A"));
                if(next==null)continue;
                int slot=(next.Name[1]-'1')*9+next.Name[3]-'1';
                if(slot==0||!CampaignStorage.Empty(rom.Bytes,slot))continue;
                var joined=Combined(a,next);
                Bin.Require(joined!=null&&end<=joined.Start+joined.Size&&
                    !rom.Project.Maps.Any(m=>rom.Far(0x3566,m.Slot)==next.Start),
                    "A campaign's geometry overlaps another allocation.");
                a.Size=joined.Size;next.Size=0;
            }
        }
        internal static Section Destination(Rom rom,Map map,byte[] image){
            if((map.ExpandedGroups&ExpandedLevelSpace.Data)!=0)
                return ExpandedLevelSpace.Destination(rom,map,image,null,ExpandedLevelSpace.Data);
            if(PwadBankLayout.Uses(rom.Project))return PwadBankLayout.Read(image,map.Slot,2);
            var original=rom.GetSection(map.Slot,"B");
            int donor=map.SpareDataSlot;
            if(donor==0)return original;
            ValidateDonor(rom,map,image,donor);
            var area=rom.GetSection(donor,"A");
            Bin.Require(BankLocal(area)&&rom.Far(0x32a8,donor)==area.Start&&
                rom.Far(0x3566,map.Slot)==original.Start,"The alternate map data bank is not available.");
            return area;
        }
        internal static Section Reserve(Rom rom,byte[] image,Map map,List<Section> free){
            if((map.ExpandedGroups&ExpandedLevelSpace.Data)!=0)
                return ExpandedLevelSpace.Destination(rom,map,image,free,ExpandedLevelSpace.Data);
            var area=Destination(rom,map,image);
            if(map.SpareDataSlot==0)return area;
            var old=rom.GetSection(map.Slot,"B");
            Claim(area,free);
            for(int i=old.Start;i<old.Start+old.Size;i++)image[i]=255;
            free.Add(new Section{Start=old.Start,Size=old.Size});
            int difference=old.Size-area.Size;
            rom.Budget.MapBytesReclaimed+=difference;rom.Budget.Capacity+=difference;
            int p=At(map.Slot);
            Bin.W16(image,p,area.Start);image[p+2]=(byte)(0x40+(area.Start>>16));image[p+3]=0;
            return area;
        }
        internal static void Recognize(Rom rom){
            // Reconstruct allocation ownership from the ROM alone. Never
            // follow a project path or accept arbitrary offsets as free space.
            byte[] data=rom.Bytes;
            if(PwadBankLayout.Recognize(rom))return;
            CampaignPlacement.RestoreSections(rom);
            ExpandedLevelSpace.Recognize(rom);
            if(!CampaignStorage.HasOmittedMaps(data))return;
            var swaps=new List<Tuple<Section,Section>>();
            foreach(var geom in rom.Sections.Where(s=>s.Size>0&&s.Name.EndsWith("_A"))){
                int slot=(geom.Name[1]-'1')*9+geom.Name[3]-'1';
                if(rom.Word(0x33b6,slot)==0||rom.Far(0x32a8,slot)!=geom.Start)continue;
                int address=rom.Far(0x3566,slot);
                var own=rom.GetSection(slot,"B");
                if(address==own.Start)continue;
                var area=rom.Sections.FirstOrDefault(q=>q.Start==address&&BankLocal(q)&&q.Name.EndsWith("_A"));
                if(area==null)continue;
                int donor=(area.Name[1]-'1')*9+area.Name[3]-'1';
                if(donor==0||!CampaignStorage.Empty(data,donor))continue;
                Bin.Require(!swaps.Any(x=>x.Item2==area),"Two live maps reference the same alternate data bank.");
                Bin.Require(data[At(slot)+2]==0x40+(address>>16)&&data[At(slot)+3]==0&&
                    rom.Word(0x35d2,slot)>0&&rom.Word(0x35d2,slot)<=205&&
                    rom.B(slot,0x3608)>=address+rom.Word(0x35d2,slot)*10+2&&
                    new[]{0x363e,0x3674,0x36aa,0x36e0,0x3716,0x374c}.All(k=>
                        rom.B(slot,k)>=address&&rom.B(slot,k)+2<=address+area.Size),
                    "The alternate map data pointers are outside the reserved section.");
                swaps.Add(Tuple.Create(own,area));
            }
            foreach(var pair in swaps){
                Section own=pair.Item1,area=pair.Item2;
                int start=own.Start,size=own.Size;
                own.Start=area.Start;own.Size=area.Size;
                area.Start=start;area.Size=size;
            }
        }
    }
}
