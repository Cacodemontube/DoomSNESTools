using System;
using System.Collections.Generic;
using System.Linq;
namespace DoomSNESed {
    public static class CampaignStorage {
        // DoomFX rage.a skips absent levels by checking EMNUMVERTEXESTable.
        // Match the complete unused USA record (E1M6, also E2M2 and others).
        // It contains no vertex, line, segment, sector, or object allocation.
        // Any slot, including E1M6, can now hold real geometry. Only copy a
        // complete, verified empty descriptor from an actually unused row.
        static int Size(int table){return table==0x32a8||table==0x3566?4:2;}
        static int At(int table,int slot){return Rom.TableBank+table+slot*Size(table);}
        static readonly byte[] BlankEntry={
            0xad,0x7f,0x40,0,0xe4,0xff,0xad,0xff,0xf7,0x43,0,0,
            0xad,0x7f,0,0,0xa2,0x7f,0xac,0x7f,0,0,0xad,0x7f,0xad,0x7f,
            0xad,0x7f,0x40,0,0,0,0xad,0x7f,0xad,0x7f,0xad,0x7f,
            0xad,0x7f,0xad,0x7f,0xad,0x7f,0xad,0x7f
        };
        internal static bool Empty(byte[] bytes,int slot){
            if(Bin.U16(bytes,At(0x33b6,slot))!=0)return false;
            int k=0;
            foreach(int t in Rom.Tables)for(int j=0;j<Size(t);j++)
                if(bytes[At(t,slot)+j]!=BlankEntry[k++])return false;
            return k==BlankEntry.Length;
        }
        internal static void Omit(Rom rom,byte[] image,int slot){
            // The expansion pass can already have used all five blank rows
            // in the staged image. Read the verified original row instead.
            int template=0;
            while(template<27&&!Empty(rom.Bytes,template))template++;
            Bin.Require(template<27,"This ROM has no verified unused map-table entry. The level list was not changed.");
            foreach(int t in Rom.Tables)Buffer.BlockCopy(rom.Bytes,At(t,template),image,At(t,slot),Size(t));
        }
        internal static bool Routed(byte[] b){
            return b[0x1ffb4e]==255&&b[0x1ffb55]==255;
        }

        // Old tools emitted six-wall safety rooms. A box shape alone never
        // identifies one. Verify each table entry and both compiled sections,
        // including the actual wall texture in that ROM.
        static NativeBuildInfo LegacyRoom(Rom rom,Map map,byte[] current){
            if(map.Walls.Count!=6||map.Sectors.Count!=1||map.Things.Count!=1||map.Things[0].Type!=0)return null;
            var a=rom.GetSection(map.Slot,"A");var b=rom.GetSection(map.Slot,"B");
            var wall=map.Faces.FirstOrDefault(f=>f.Solid);
            if(wall==null||a.Size<=0||b.Size<=0||rom.Far(0x32a8,map.Slot)!=a.Start||rom.Far(0x3566,map.Slot)!=b.Start)return null;
            var old=new Map{Slot=map.Slot,Name=map.Name,NewRoom=true,RoomWidth=256,RoomHeight=256,RoomTexture=wall.Upper};
            old.Sectors.Add(new Sector{Floor=0,Ceiling=128,Darkness=32,NeighborDarkness=32,FloorTexture=map.Sectors[0].FloorTexture,CeilingTexture=map.Sectors[0].CeilingTexture});
            old.Things.Add(new Thing{Type=0,Flags=0xef,Angle=0,X=0,Y=0});
            RoomCompiler.Layout(old);GeometryTools.Enable(old,old.RoomTexture);
            var probe=(byte[])rom.Bytes.Clone();NativeBuildInfo info;
            try{info=NativeCompiler.Build(rom,probe,old);}catch(System.IO.InvalidDataException){return null;}
            Func<int,int,bool> exact=(at,n)=>Bin.Matches(rom.Bytes,at,Bin.Slice(probe,at,n))&&Bin.Matches(current,at,Bin.Slice(probe,at,n));
            if(!Rom.Tables.All(t=>exact(At(t,map.Slot),Size(t)))||!exact(a.Start,info.GeometryBytes)||!exact(b.Start,info.DataBytes))return null;
            return info;
        }
        // ApplyCampaign mirrors every table of a nonzero starting level
        // into slot zero. It still owns a single editable object list.
        internal static bool MirrorsStart(byte[] image,int slot){
            if(slot<1||slot>=27||!Routed(image))return false;
            foreach(int t in Rom.Tables)for(int j=0;j<Size(t);j++)
                if(image[At(t,0)+j]!=image[At(t,slot)+j])return false;
            return true;
        }
        internal static bool HasOmittedMaps(byte[] image){
            if(image==null||image.Length<0x200000||RomLayout.SourceBuilt(image)||!Routed(image))return false;
            for(int i=0;i<27;i++)
                if(Empty(image,i))return true;
            return false;
        }
        internal static void Recognize(Rom rom){
            Bin.Require(rom.Project.Maps.Count!=0,"This ROM has no playable Doom maps.");
            if(!rom.IsModified||RomLayout.SourceBuilt(rom.Bytes)||!Routed(rom.Bytes))return;
            if(CampaignRoute.Recover(rom))return;
            int[] slots=XbandRoulette.Slots(rom);
            if(slots.Length==0||rom.Bytes[0x1ffbc6+(slots.Length==1?0:slots.Last())]!=27)return;
            int previous=0;
            foreach(int slot in slots.Skip(1)){
                if(rom.Bytes[0x1ffbc6+previous]!=slot)return;
                previous=slot;
            }
            bool alias=slots[0]!=0&&rom.Far(0x32a8,0)==rom.Far(0x32a8,slots[0])&&rom.Far(0x3566,0)==rom.Far(0x3566,slots[0]);
            foreach(var m in rom.Project.Maps.Where(m=>!slots.Contains(m.Slot))){
                if(alias&&m.Slot==0)continue;
                if(LegacyRoom(rom,m,rom.Bytes)==null)return;
            }
            rom.Project.CampaignSlots=slots;
        }
        internal static IEnumerable<Map> Playable(Project project){
            if(project.CampaignSlots==null)return project.Maps;
            return project.CampaignSlots.Select(slot=>project.Maps.Single(m=>m.Slot==slot));
        }

        static bool Blank(byte[] bytes,int p,int size){
            for(int i=0;i<size;i++)if(bytes[p+i]!=255)return false;
            return true;
        }
        static bool Referenced(byte[] image,Section section,int ignore){
            for(int slot=0;slot<27;slot++){
                if(slot==ignore||Bin.U16(image,At(0x33b6,slot))==0)continue;
                foreach(int table in new[]{0x32a8,0x3566}){
                    int at=At(table,slot);
                    int p=Bin.U16(image,at)+ExpandedLevelSpace.Bank(image[at+2]);
                    if(p>=section.Start&&p<section.Start+section.Size)return true;
                }
            }
            return false;
        }
        // On reopen, only trust the matching route and map descriptors plus an
        // entirely blank free span in both snapshots. ProtectSections has already
        // shortened the physical ranges at any live engine or asset data.
        internal static List<Section> ReusableFallbackTails(Rom rom,byte[] current=null){
            var result=new List<Section>();
            if(!rom.IsModified||RomLayout.SourceBuilt(rom.Bytes))return result;
            current=current??rom.Bytes;
            if(Routed(rom.Bytes)&&Routed(current)){
                foreach(var s in rom.Sections.Where(s=>s.Size>0&&(s.Name.EndsWith("_A")||s.Name.EndsWith("_B")))){
                    int slot=(s.Name[1]-'1')*9+s.Name[3]-'1';
                    if(!Empty(rom.Bytes,slot)||!Empty(current,slot)||Referenced(rom.Bytes,s,-1)||Referenced(current,s,-1))continue;
                    if(Blank(rom.Bytes,s.Start,s.Size)&&Blank(current,s.Start,s.Size))result.Add(new Section{Start=s.Start,Size=s.Size});
                }
            }
            foreach(var map in rom.Project.Maps){
                var info=LegacyRoom(rom,map,current);if(info==null)continue;
                var a=rom.GetSection(map.Slot,"A");var b=rom.GetSection(map.Slot,"B");
                foreach(var tail in new[]{new Section{Start=a.Start+info.GeometryBytes,Size=a.Size-info.GeometryBytes},new Section{Start=b.Start+info.DataBytes,Size=b.Size-info.DataBytes}})
                    if(tail.Size>0&&Blank(rom.Bytes,tail.Start,tail.Size)&&Blank(current,tail.Start,tail.Size))result.Add(tail);
            }
            return result;
        }

        public static bool Strip(Rom rom,byte[] target,Map original,List<Section> free){
            int slot=original.Slot;
            Bin.Require(rom.Project.CampaignSlots!=null&&!rom.Project.CampaignSlots.Contains(slot),"Cannot omit an enabled level.");
            Section a=rom.GetSection(slot,"A"),b=rom.GetSection(slot,"B");
            bool owned=rom.Far(0x32a8,slot)==a.Start&&rom.Far(0x3566,slot)==b.Start;
            var legacy=rom.IsModified&&owned?LegacyRoom(rom,original,target):null;
            Omit(rom,target,slot);rom.Budget.DisabledMaps++;
            if(!owned)return false; // e.g. an alias of the live first level
            foreach(var s in new[]{a,b}){
                if(s.Size<=0||Referenced(target,s,slot))continue;
                int size=s.Size;
                if(legacy!=null){
                    int room=s==a?legacy.GeometryBytes:legacy.DataBytes;
                    if(!Blank(target,s.Start+room,size-room))size=room;
                }
                for(int p=s.Start;p<s.Start+size;p++)target[p]=255;
                rom.Budget.Capacity+=size;rom.Budget.MapBytesReclaimed+=size;
                free.Add(new Section{Start=s.Start,Size=size});
            }
            return true;
        }
        // Once the native compiler has written a replacement group, no
        // live pointer uses the remainder of that exact stock allocation.
        // Mark it free in the image as well as in the allocator. Otherwise
        // the title/XBAND installer can see stale bytes from the old level
        // and reject a block the planner said was available.
        internal static void ReleaseTail(Rom rom,byte[] image,List<Section> free,Section area,int used){
            if(area.Start>=ExpandedLevelSpace.First||used==area.Size)return;
            Bin.Require(!rom.IsModified&&used>=0&&used<area.Size&&area.Start>=0&&
                area.Start+area.Size<=ExpandedLevelSpace.First,"Invalid native level tail.");
            var tail=new Section{Start=area.Start+used,Size=area.Size-used};
            if(rom.Project.Placement!=null)for(int p=tail.Start;p<tail.Start+tail.Size;p++)image[p]=255;
            free.Add(tail);
        }
        internal static void OmitInactive(Rom rom,byte[] target,List<Section> free){
            var slots=rom.Project.CampaignSlots;
            if(slots==null)return;
            foreach(var map in rom.Project.Maps.Where(m=>!slots.Contains(m.Slot)))Strip(rom,target,map,free);
        }
        public static string Report(StorageSummary budget){
            if(budget==null)return "";
            string report=budget.DisabledMaps==0?"":"Campaign storage left "+budget.DisabledMaps+
                " original level slots unused and reclaimed "+budget.MapBytesReclaimed.ToString("N0")+" bytes. No placeholder rooms were compiled.\r\n";
            if(budget.ExpandedMapBytes>0)report+="Expanded Super FX banks hold "+budget.ExpandedMapBytes.ToString("N0")+" bytes of level data and allocation headers.\r\n";
            if(budget.ProjectionBytes>0)report+="Long-distance rendering uses "+budget.ProjectionBytes.ToString("N0")+
                " bytes for one shared, extended wall and sprite scale table.\r\n";
            if(budget.ProjectionWarning!=null)report+="WARNING: "+budget.ProjectionWarning+"\r\n";
            if(budget.ViewStorageReport!=null)report+=budget.ViewStorageReport+"\r\n";
            return report+(budget.MapReport??"");
        }
    }
}