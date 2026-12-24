using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace DoomSNESed {
    // EM geometry and object/collision tables have independent far pointers.
    // Group ONLY the original map allocations. Ranges stop at every bank
    // boundary and at every non-map byte, even if it happens to contain FF.
    internal static class PwadBankLayout {
        internal const int Header=16,ObjectsReserve=64;
        const int Geometry=1,Data=2,Scale=3,Renderer=4;
        const string ScaleSpace="PWAD shared projection";
        static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTLEV03");
        internal static bool Uses(Project project){return project.Placement!=null&&project.Placement.PoolBanks;}
        internal static bool CanPlan(Rom rom,ConversionOptions options,int count){
            return count>1&&options.BestFit&&!rom.IsModified&&!rom.Project.ForceFourMiB&&!RomLayout.SourceBuilt(rom.Bytes);
        }
        static int At(int slot,int group){return Rom.TableBank+(group==Geometry?0x32a8:0x3566)+slot*4;}
        static int Slot(Section s){return (s.Name[1]-'1')*9+s.Name[3]-'1';}
        static IEnumerable<Section> Registered(Rom rom){
            return rom.Sections.Where(s=>s.Name.Length==6&&s.Name[0]=='E'&&s.Name[2]=='M'&&
                (s.Name.EndsWith("_A")||s.Name.EndsWith("_B")));
        }
        internal static Section[] Pool(Rom rom,bool verify=true){
            var areas=new List<Section>();
            foreach(var s in Registered(rom).Where(q=>q.Size>0).OrderBy(q=>q.Start)){
                int slot=Slot(s),entry=At(slot,s.Name.EndsWith("_A")?Geometry:Data);
                Bin.Require(s.Start>=0&&s.Start<0x200000&&s.Size<=65536-(s.Start&65535)&&
                    (!verify||(Bin.U16(rom.Bytes,entry)==(s.Start&65535)&&rom.Bytes[entry+2]==0x40+(s.Start>>16))),
                    "A map block is outside its registered USA allocation.");
                var prev=areas.LastOrDefault();
                Bin.Require(prev==null||prev.Start+prev.Size<=s.Start,"Overlapping map blocks.");
                if(prev!=null&&prev.Start+prev.Size==s.Start&&(prev.Start>>16)==(s.Start>>16))prev.Size+=s.Size;
                else areas.Add(new Section{Start=s.Start,Size=s.Size});
            }
            return areas.OrderBy(x=>x.Size).ThenBy(x=>x.Start).ToArray();
        }
        internal static int Bytes(int length){return Header+((length+1)&~1);}
        internal sealed class Row {
            internal Map Level;
            internal int GeometryBytes,DataBytes,ScaleBytes,Total;
            internal Row(Map level,NativeBuildInfo measured){
                Level=level;GeometryBytes=Bytes(measured.GeometryBytes);
                DataBytes=Bytes(measured.DataBytes+ObjectsReserve);
                int depth=level.ExtendedProjection?PwadProjection.Count(level):0;
                ScaleBytes=depth==0||depth>(65536-Header)/3?0:Header+depth*3;
                Total=GeometryBytes+DataBytes;
            }
        }
        internal sealed class Block {
            internal int Slot,Group,Length,Start;
        }
        // Try the closest hole first. Keep a bounded alternative search for
        // layouts where the best local fit strands a later object table.
        sealed class Search {
            internal Block[] Blocks;
            internal Section[] Pool;
            internal int[] Left;
            internal int Work;
            internal CancellationToken Stop;
            internal bool Assign(int i){
                if(i==Blocks.Length)return true;
                if(--Work<=0)return false;
                if((Work&255)==0)Stop.ThrowIfCancellationRequested();
                var block=Blocks[i];
                int floor=block.Length-1;
                while(Work>0){
                    int best=-1;
                    for(int j=0;j<Left.Length;j++)
                        if(Left[j]>floor&&(best<0||Left[j]<Left[best]))best=j;
                    if(best<0)return false;
                    floor=Left[best];
                    block.Start=Pool[best].Start+Pool[best].Size-floor;
                    Left[best]-=block.Length;
                    if(Assign(i+1))return true;
                    Left[best]+=block.Length;
                    // If it filled a hole exactly, moving it can only
                    // displace items that would fit back in the same hole.
                    if(floor==block.Length)return false;
                }
                return false;
            }
        }
        // The high-detail drawing and geometry helpers each need one
        // contiguous span. Plan these with the maps before restoring extra
        // detail, then release the exact spans to the existing installer.
        internal static int[] DrawingSpace(Rom rom,ConversionOptions options=null){
            if(rom.IsModified||!RendererSettings.Get(rom.Project.Engine,rom.Bytes))return new int[0];
            bool guards=options!=null?options.Has(PwadRomFixes.DrawingLimits):PwadViewSafety.Enabled(rom);
            bool redraw=options!=null?options.Has(PwadRomFixes.Redraw):rom.Project.FastCrowdedViews!=true;
            bool look=NativeLookSettings.Get(rom.Project.Engine,rom.Bytes,NativeLookSettings.RunKey)||
                NativeLookSettings.Get(rom.Project.Engine,rom.Bytes,NativeLookSettings.MouseKey);
            return new[]{
                (look?RendererAllocation.RequiredLookDrawingBytes:RendererAllocation.RequiredDrawingBytes)+
                    RendererAllocation.ProtectionSize(guards,guards,guards&&redraw)+2,
                (look?RendererAllocation.RequiredLookGeometryBytes:RendererAllocation.RequiredGeometryBytes)+2
            };
        }
        internal static Block[] Pack(Section[] pool,IEnumerable<Row> rows,int work,CancellationToken cancel,bool reserveScale=true,int[] drawing=null){
            var blocks=new List<Block>();
            int scale=0,bytes=0;
            foreach(var r in rows){
                blocks.Add(new Block{Slot=r.Level.Slot,Length=r.GeometryBytes,Group=Geometry});
                blocks.Add(new Block{Slot=r.Level.Slot,Length=r.DataBytes,Group=Data});
                bytes+=r.Total;
                if(reserveScale)scale=Math.Max(scale,r.ScaleBytes);
            }
            if(drawing!=null)foreach(int length in drawing){
                blocks.Add(new Block{Length=length,Group=Renderer});bytes+=length;
            }
            if(bytes+scale>pool.Sum(s=>s.Size))return null;
            if(scale>0)blocks.Add(new Block{Length=scale,Group=Scale});
            var search=new Search{Pool=pool,Left=pool.Select(s=>s.Size).ToArray(),Work=work,Stop=cancel,
                Blocks=blocks.OrderByDescending(g=>g.Length).ThenBy(g=>g.Group).ThenBy(g=>g.Slot).ToArray()};
            // No two chunks each larger than half the largest bank can
            // share it. This cheap bound avoids unproductive backtracking.
            int half=pool.Last().Size/2,index=pool.Length;
            foreach(var block in search.Blocks){
                if(block.Length<=half)break;
                if(--index<0||block.Length>pool[index].Size)return null;
            }
            return search.Assign(0)?search.Blocks:null;
        }
        internal static void Validate(Rom rom,Project p){
            if(!Uses(p))return;
            Bin.Require(!rom.IsModified&&!p.Placement.JoinBanks&&p.CampaignSlots!=null&&p.CampaignSlots.Length>0&&
                CampaignStorage.Playable(p).All(m=>m.EditGeometry&&!m.NewRoom&&m.ExtraGeometrySlot==0&&
                    m.SpareDataSlot==0&&m.ExpandedGroups==0),"This packed PWAD project needs its original USA ROM and complete native maps.");
        }
        static int Check(int address,int bytes,int group,int slot){
            return (0x72^slot^group^(address>>16)^(address>>8)^address^bytes^(bytes>>8))&255;
        }
        static void Register(byte[] image,Block block){
            int header=block.Start,start=header+Header,size=block.Length-Header;
            Buffer.BlockCopy(Tag,0,image,header,8);
            image[header+8]=(byte)block.Slot;image[header+9]=(byte)block.Group;
            Bin.W16(image,header+10,size);Bin.W16(image,header+12,start);
            image[header+14]=(byte)(start>>16);
            image[header+15]=(byte)Check(start,size,block.Group,block.Slot);
            int entry=At(block.Slot,block.Group);
            Bin.W16(image,entry,start);image[entry+2]=(byte)(0x40+(start>>16));image[entry+3]=0;
        }
        internal static void Prepare(Rom rom,byte[] image,List<Section> free){
            var project=rom.Project;
            Validate(rom,project);
            var active=CampaignStorage.Playable(project).ToArray();
            var pool=Pool(rom);
            var rows=active.Select(m=>new Row(m,NativeCompiler.Measure(rom,m))).ToArray();
            var drawing=DrawingSpace(rom);
            var blocks=Pack(pool,rows,120000,CancellationToken.None,true,drawing);
            if(blocks==null&&drawing.Length>0)blocks=Pack(pool,rows,120000,CancellationToken.None);
            // A projection extension is optional on maps with extreme
            // extents. Keep the existing warning visible if none will fit.
            if(blocks==null)blocks=Pack(pool,rows,120000,CancellationToken.None,false);
            Bin.Require(blocks!=null,"The selected maps cannot share the available ROM banks. Use Simple or Enhanced optimization to try smaller selections, or choose 4 MiB.");
            foreach(var s in pool){
                Bin.Require(!free.Any(t=>s.Start<t.Start+t.Size&&t.Start<s.Start+s.Size),"Map storage was already claimed.");
                for(int p=s.Start;p<s.Start+s.Size;p++){
                    Bin.Require(image[p]==rom.Bytes[p],"A native modification overlaps a map allocation.");
                    image[p]=255;
                }
            }
            foreach(var m in project.Maps.Where(m=>!project.CampaignSlots.Contains(m.Slot))){
                CampaignStorage.Omit(rom,image,m.Slot);rom.Budget.DisabledMaps++;
            }
            int freed=0;
            foreach(var block in blocks){
                if(block.Group==Renderer){
                    free.Add(new Section{Start=block.Start,Size=block.Length});freed+=block.Length;continue;
                }
                if(block.Group==Scale){
                    free.Add(new Section{Name=ScaleSpace,Start=block.Start,Size=block.Length});
                    freed+=block.Length;continue;
                }
                Register(image,block);
                rom.Budget.Maps+=Header;
                rom.Budget.Capacity+=Header;
            }
            foreach(var span in pool){
                int end=span.Start+span.Size;
                int tail=blocks.Where(g=>span.Start<=g.Start&&g.Start<end)
                    .Select(g=>g.Start+g.Length).DefaultIfEmpty(span.Start).Max();
                if(tail>=end)continue;
                free.Add(new Section{Start=tail,Size=end-tail});freed+=end-tail;
            }
            rom.Budget.MapBytesReclaimed+=freed;rom.Budget.Capacity+=freed;
        }
        internal static Section ScaleBlock(IEnumerable<Section> free,int size){
            return free.SingleOrDefault(s=>s.Name==ScaleSpace&&s.Size==size);
        }
        static int Address(byte[] image,int slot,int group){
            int p=At(slot,group);
            return ExpandedLevelSpace.Bank(image[p+2])|Bin.U16(image,p);
        }
        internal static Section Read(byte[] image,int slot,int group){
            if(image==null)return new Section{Start=Header,Size=65536-Header};
            int p=At(slot,group),address=Address(image,slot,group),header=address-Header;
            Bin.Require(image[p+2]>=0x40&&image[p+2]<0x60&&image[p+3]==0&&(address&65535)>=Header&&
                Bin.Matches(image,header,Tag),"Missing packed PWAD allocation at "+MapNames.Slot(slot)+".");
            int size=Bin.U16(image,header+10);
            Bin.Require(image[header+8]==slot&&image[header+9]==group&&size>=2&&(address&65535)+size<=65536&&
                Bin.U16(image,header+12)==(address&65535)&&image[header+14]==address>>16&&
                image[header+15]==Check(address,size,group,slot),"Invalid packed PWAD allocation at "+MapNames.Slot(slot)+".");
            return new Section{Start=address,Size=size};
        }
        // Reopening a standalone ROM trusts neither a table pointer alone
        // nor a project-supplied offset. Validate all active ranges together.
        internal static bool Recognize(Rom rom){
            byte[] image=rom.Bytes;
            if(!CampaignStorage.Routed(image))return false;
            var slots=Enumerable.Range(0,27).Where(i=>rom.Word(0x33b6,i)>0).ToList();
            if(!slots.Any(i=>new[]{Geometry,Data}.Any(g=>{
                int address=Address(image,i,g);
                return address>=Header&&address<0x200000&&Bin.Matches(image,address-Header,Tag);
            })))return false;
            if(slots.Count>1&&slots[0]==0&&CampaignStorage.MirrorsStart(image,slots[1]))slots.Remove(0);
            var pool=Pool(rom,false);var blocks=new Dictionary<Section,Section>();
            foreach(var section in Registered(rom)){
                int slot=Slot(section);
                if(!slots.Contains(slot))continue;
                int group=section.Name.EndsWith("_A")?Geometry:Data;
                var area=Read(image,slot,group);
                int start=area.Start-Header,end=area.Start+area.Size;
                Bin.Require(pool.Any(s=>s.Start<=start&&s.Start+s.Size>=end)&&
                    !blocks.Values.Any(s=>start<s.Start+s.Size&&s.Start-Header<end),
                    "A packed level overlaps another allocation or leaves registered level space.");
                ExpandedLevelSpace.ValidateTables(rom,slot,group,area);
                if(group==Geometry){
                    int sectors=rom.Word(0x35d2,slot);
                    int length=PwadSectorGroups.Installed(image)?sectors:(sectors*sectors+7)/8;
                    Bin.Require(sectors>0&&sectors<=205&&rom.A(slot,0x3530)-rom.A(slot,0x34fa)==length,
                        "The packed sight table and enemy visibility code disagree at "+MapNames.Slot(slot)+".");
                }
                blocks.Add(section,area);
            }
            Bin.Require(blocks.Count==2*slots.Count,"Packed levels have incomplete bank registrations.");
            foreach(var s in Registered(rom)){
                Section a;
                if(blocks.TryGetValue(s,out a)){s.Start=a.Start;s.Size=a.Size;}
                else s.Size=0;
            }
            return true;
        }
    }
}
