using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace DoomSNESed {
    // Mesen's type $17 cartridge exposes $60..6F to both processors.
    // The following MiB is CPU only. $70 and $71 are Super FX RAM.
    // The geometry and game-data bases are independent 24-bit entries.
    // Each group must still fit a single bank. Never widen a game index.
    internal sealed class ExpandedLevelSpace {
        internal const int First=0x200000,Limit=0x300000,Header=16,ObjectsReserve=512;
        internal const int Geometry=1,Data=2;
        static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTLEV01");
        static readonly byte[] JoinedTag=Encoding.ASCII.GetBytes("DSTLEV02");
        readonly List<Section> free;
        Section[] geometry;
        internal bool JoinBanks{get{return geometry!=null;}}
        ExpandedLevelSpace(List<Section> spans){free=spans;}

        internal static int Bank(int bank){
            return ((bank>=0x60&&bank<0x70?bank&63:bank&31)<<16);
        }
        static int At(int slot,int group){return Rom.TableBank+(group==Geometry?0x32a8:0x3566)+slot*4;}
        static string Kind(int group){return group==Geometry?"geometry":"sector, object and collision data";}
        static int Required(NativeBuildInfo info,int group){
            return group==Geometry?info.GeometryBytes:info.DataBytes+ObjectsReserve;
        }
        static int Size(int length){return Header+((length+1)&~1);}
        static bool Eligible(Section span){
            return span.Size>0&&span.Start>=First&&span.Start+span.Size<=Limit&&
                (span.Start>>16)==((span.Start+span.Size-1)>>16);
        }
        internal static ExpandedLevelSpace Planner(Rom rom,int count=0){
            if(!rom.Project.ForceFourMiB||RomLayout.SourceBuilt(rom.Bytes))return null;
            var plan=new ExpandedLevelSpace(ModifiedRom.Expansion(rom.Bytes).Where(Eligible).ToList());
            if(!rom.IsModified&&count>22)plan.geometry=ExpandedCampaign.Geometry(rom);
            return plan;
        }
        static Section Take(List<Section> spans,int bytes){
            int size=Size(bytes);
            var span=spans.Where(s=>s.Size>=size&&Eligible(s)).OrderBy(s=>s.Size).ThenBy(s=>s.Start).FirstOrDefault();
            if(span==null)return null;
            var block=new Section{Start=span.Start+Header,Size=size-Header};
            span.Start+=size;span.Size-=size;
            return block;
        }
        static IEnumerable<int> Groups(int flags){
            if((flags&Geometry)!=0)yield return Geometry;
            if((flags&Data)!=0)yield return Data;
        }
        bool Fits(int flags,NativeBuildInfo info){
            if(flags==0)return true;
            var trial=free.Select(s=>new Section{Start=s.Start,Size=s.Size}).ToList();
            return Groups(flags).All(group=>Take(trial,Required(info,group))!=null);
        }
        internal bool Place(Rom rom,Map map,NativeBuildInfo info,int[] order,bool first){
            Func<int,int> capacity=i=>JoinBanks?geometry[i].Size:rom.GetSection(i,"A").Size;
            var choices=order.OrderBy(i=>first&&i==0&&!JoinBanks?-1:
                (info.GeometryBytes>capacity(i)?Size(info.GeometryBytes):0)+
                (info.DataBytes>rom.GetSection(i,"B").Size?Size(info.DataBytes+ObjectsReserve):0));
            if(JoinBanks)choices=choices.ThenBy(capacity).ThenBy(i=>rom.GetSection(i,"B").Size);
            foreach(int slot in choices){
                int a=capacity(slot),b=rom.GetSection(slot,"B").Size;
                int flags=(info.GeometryBytes>a?Geometry:0)|(info.DataBytes>b?Data:0);
                if(!Fits(flags,info))continue;
                map.Slot=slot;map.SpareDataSlot=map.ExtraGeometrySlot=0;map.ExpandedGroups=flags;
                info.GeometryCapacity=(flags&Geometry)==0?a:Size(info.GeometryBytes)-Header;
                info.DataCapacity=(flags&Data)==0?b:Size(info.DataBytes+ObjectsReserve)-Header;
                return true;
            }
            return false;
        }
        internal void Reserve(Map map,NativeBuildInfo info){
            foreach(int group in Groups(map.ExpandedGroups))
                Bin.Require(Take(free,Required(info,group))!=null,"The expanded campaign's storage changed during planning.");
        }
        static int Check(int address,int bytes,int group,int slot){
            return (0xa5^slot^group^(address>>16)^(address>>8)^address^bytes^(bytes>>8))&255;
        }

        // Projects carry a choice of groups, never trusted file offsets.
        // Re-measure edited maps and claim their banks before staging other
        // assets. An installed map retains its registered in-place section.
        internal static void Prepare(Rom rom,byte[] image,List<Section> spans){
            var project=rom.Project;
            if(project.CampaignSlots==null){
                Bin.Require(!project.Maps.Any(m=>m.ExpandedGroups!=0),"Expanded PWAD storage needs a selected campaign.");
                return;
            }
            ExpandedCampaign.Validate(rom,project);
            bool joined=ExpandedCampaign.Uses(project);
            var active=CampaignStorage.Playable(project);
            // Select expansion banks in the same source order as the planner,
            // regardless of the play order chosen in Arrange maps.
            if(project.Placement!=null)active=active.OrderBy(m=>MapNames.SourceSlot(m.SourceMarker)<0?1:0)
                .ThenBy(m=>m.SourceMarker,StringComparer.Ordinal);
            foreach(Map map in active){
                int slot=map.Slot;
                if(map.ExpandedGroups==0)continue;
                Bin.Require(map.ExpandedGroups>0&&map.ExpandedGroups<=3&&project.ForceFourMiB&&image.Length==0x400000&&
                    map.EditGeometry&&!map.NewRoom&&map.SpareDataSlot==0&&map.ExtraGeometrySlot==0,
                    "This map needs the 4 MiB Super FX setting. Refit the PWAD for a 2 MiB cartridge.");
                var info=NativeCompiler.Measure(rom,map);
                foreach(int group in Groups(map.ExpandedGroups)){
                    int length=Required(info,group);
                    Section area=Take(spans,length);
                    Bin.Require(area!=null,map.Name+" needs "+Size(length)+" bytes in one Super FX expansion bank for "+Kind(group)+". Select fewer maps or simplify the level.");
                    int start=area.Start,header=start-Header;
                    for(int i=header;i<start+area.Size;i++)Bin.Require(image[i]==255,"Expanded map storage would overlap another asset.");
                    Buffer.BlockCopy(joined?JoinedTag:Tag,0,image,header,8);
                    image[header+8]=(byte)slot;image[header+9]=(byte)group;
                    Bin.W16(image,header+10,area.Size);Bin.W16(image,header+12,start);
                    image[header+14]=(byte)(start>>16);
                    image[header+15]=(byte)Check(start,area.Size,group,slot);
                    int entry=At(slot,group);
                    Bin.W16(image,entry,start);image[entry+2]=(byte)(0x40+(start>>16));image[entry+3]=0;
                    rom.Budget.Capacity-=area.Size;
                    // Include alignment and the editable object reserve.
                    // Neither is a free span for an unrelated asset.
                    rom.Budget.Maps+=Header+area.Size-(group==Geometry?info.GeometryBytes:info.DataBytes);
                    rom.Budget.ExpandedMapBytes+=Header+area.Size;
                }
            }
        }
        internal static bool Joined(byte[] image){
            if(image.Length!=0x400000)return false;
            foreach(int slot in Enumerable.Range(0,27)){
                if(Bin.U16(image,Rom.TableBank+0x33b6+slot*2)==0)continue;
                foreach(int group in Groups(3)){
                    int p=At(slot,group),address=Bank(image[p+2])|Bin.U16(image,p);
                    if(address>=First+Header&&address<Limit&&Bin.Matches(image,address-Header,JoinedTag)){
                        Read(image,slot,group);
                        return true;
                    }
                }
            }
            return false;
        }
        static Section Read(byte[] image,int slot,int group){
            int p=At(slot,group),bank=image[p+2],address=Bank(bank)|Bin.U16(image,p);
            int header=address-Header;
            Bin.Require(image.Length==0x400000&&bank>=0x60&&bank<0x70&&image[p+3]==0&&
                (address&65535)>=Header&&(Bin.Matches(image,header,Tag)||Bin.Matches(image,header,JoinedTag)),
                "Missing expanded "+Kind(group)+" allocation.");
            int owner=image[header+8],size=Bin.U16(image,header+10);
            bool alias=slot==0&&owner>0&&owner<27&&new[]{Geometry,Data}.All(g=>
                Bin.U16(image,At(0,g))==Bin.U16(image,At(owner,g))&&image[At(0,g)+2]==image[At(owner,g)+2]);
            Bin.Require((owner==slot||alias)&&image[header+9]==group&&size>=2&&(address&65535)+size<=65536&&
                Bin.U16(image,header+12)==(address&65535)&&image[header+14]==address>>16&&
                image[header+15]==Check(address,size,group,owner),"Invalid expanded "+Kind(group)+" allocation.");
            return new Section{Start=address,Size=size};
        }
        internal static Section Destination(Rom rom,Map map,byte[] image,List<Section> free,int group){
            if(image==null)return new Section{Start=First+Header,Size=65536-Header};
            var block=Read(image,map.Slot,group);
            if(free!=null&&!rom.IsModified){
                // Only return a verified original allocation once. Never
                // assume an edited base ROM's former space is unclaimed.
                Section old=rom.GetSection(map.Slot,group==Geometry?"A":"B");
                if(old.Size==0&&ExpandedCampaign.Uses(rom.Project))return block;
                Bin.Require(old.Size>0&&old.Start>=0&&old.Start+old.Size<=First&&
                    rom.Far(group==Geometry?0x32a8:0x3566,map.Slot)==old.Start&&
                    !free.Any(s=>s.Size>0&&old.Start<s.Start+s.Size&&s.Start<old.Start+old.Size),
                    "The original "+Kind(group)+" allocation is already in use.");
                for(int p=old.Start;p<old.Start+old.Size;p++)image[p]=255;
                free.Add(new Section{Start=old.Start,Size=old.Size});
                rom.Budget.MapBytesReclaimed+=old.Size;rom.Budget.Capacity+=old.Size;
            }
            return block;
        }
        internal static void ValidateTables(Rom rom,int slot,int group,Section block){
            int start=block.Start,end=start+block.Size;
            if(group==Data){
                int n=rom.Word(0x35d2,slot);
                int p=start+n*10;
                bool relocated=MapObjectStorage.Find(rom.Bytes,slot)!=null;
                Bin.Require(n>0&&n<=205&&(relocated||rom.B(slot,0x3608)>=p),"Invalid packed sector table.");
                foreach(int table in new[]{0x3608,0x363e,0x3674,0x36aa,0x36e0,0x3716,0x374c}){
                    if(table==0x3608&&relocated)continue;
                    int next=rom.B(slot,table);
                    // DoorData uses a single $FF byte when no doors are
                    // present. The other action lists use a $FFFF word.
                    int minimum=table==0x3674&&next>=p&&next<end&&rom.Bytes[next]==255?1:2;
                    Bin.Require(next>=p&&next+minimum<=end,"Packed object or action data crosses a bank boundary.");
                    p=next+minimum;
                }
            }else{
                int vertices=(start&0x3f0000)|((rom.Word(0x3380,slot)+Rom.VertexRam)&65535);
                int lines=rom.A(slot,0x33ec),segments=rom.A(slot,0x3458)+11;
                int reject=rom.A(slot,0x34fa),faces=rom.A(slot,0x3530);
                Bin.Require(vertices>=start&&vertices+rom.Word(0x33b6,slot)*4==lines&&
                    lines+rom.Word(0x3422,slot)*12==segments&&segments+rom.Word(0x34c4,slot)*11==reject&&
                    reject<=faces&&faces<end,"Packed geometry is outside its registered bank.");
            }
        }
        internal static void Recognize(Rom rom){
            byte[] image=rom.Bytes;
            if(image.Length!=0x400000)return;
            var occupied=new List<Section>();
            foreach(var section in rom.Sections.Where(s=>s.Name.EndsWith("_A")||s.Name.EndsWith("_B"))){
                int slot=(section.Name[1]-'1')*9+section.Name[3]-'1',group=section.Name.EndsWith("_A")?Geometry:Data;
                if(rom.Word(0x33b6,slot)==0||Bank(image[At(slot,group)+2])<First)continue;
                var area=Read(image,slot,group);
                if(slot==0&&image[area.Start-Header+8]!=0)continue;
                ValidateTables(rom,slot,group,area);
                Bin.Require(!occupied.Any(s=>area.Start-Header<s.Start+s.Size&&s.Start-Header<area.Start+area.Size),
                    "Overlapping Super FX map allocations.");
                occupied.Add(area);
                section.Start=area.Start;section.Size=area.Size;
            }
        }
        // Engine helpers sometimes need a repack even in expanded mode.
        // Preserve only data with live native references, so copying the
        // new lower banks back cannot discard maps or resurrect scratch data.
        internal static byte[] PackedBase(Rom source,byte[] image){
            bool maps=LiveEnd(image)>First;
            bool columns=source.Project.ForceFourMiB&&GraphicsAssets.World(image).Any(asset=>
                Enumerable.Range(0,asset.Width).Any(i=>GraphicsAssets.Address(image,asset.Header+2+i*3)>=First));
            if(!maps&&!columns)return image.Take(First).ToArray();
            var result=new byte[0x400000];
            Buffer.BlockCopy(image,0,result,0,First);
            for(int p=First;p<result.Length;p++)result[p]=255;
            for(int slot=0;slot<27;slot++){
                if(Bin.U16(image,Rom.TableBank+0x33b6+slot*2)==0)continue;
                foreach(int group in Groups(3)){
                    if(Bank(image[At(slot,group)+2])<First)continue;
                    var area=Read(image,slot,group);
                    Buffer.BlockCopy(image,area.Start-Header,result,area.Start-Header,Header+area.Size);
                }
            }
            int table=PwadProjection.Address(image);
            if(table>=First)Buffer.BlockCopy(image,table-Header,result,table-Header,Header+3*Bin.U16(image,table-8));
            // Graphics above $5F stay put when the lower window is packed.
            if(columns)foreach(var asset in GraphicsAssets.World(image))for(int x=0;x<asset.Width;x++){
                int start=GraphicsAssets.Address(image,asset.Header+2+x*3);
                if(start<First)continue;
                int end=GraphicStorage.End(image,asset,start);
                Bin.Require(end<=Limit&&end>start&&(start>>16)==((end-1)>>16),
                    "A wall or sprite column is outside the expanded Super FX banks.");
                Buffer.BlockCopy(image,start,result,start,end-start);
            }
            return result;
        }

        internal static int LiveEnd(byte[] image){
            int high=First;
            if(image.Length!=0x400000)return high;
            for(int slot=0;slot<27;slot++){
                if(Bin.U16(image,Rom.TableBank+0x33b6+slot*2)==0)continue;
                foreach(int group in Groups(3)){
                    if(Bank(image[At(slot,group)+2])<First)continue;
                    var area=Read(image,slot,group);
                    high=Math.Max(high,area.Start+area.Size);
                }
            }
            int table=PwadProjection.Address(image);
            if(table>=First)high=Math.Max(high,table+Bin.U16(image,table-8)*3);
            return high;
        }
    }
}
