using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace DoomSNESed {
    // rlsegs3.a indexes RLSCNPixScale with view depth * 1.25, without
    // clipping distant walls. The USA table ends at entry 8738, directly
    // before unrelated data. Those bytes can project a far wall across the
    // foreground. Keep the existing table and put a longer copy in a whole
    // unused level allocation. No new instructions run in the frame loop.
    internal static class PwadProjection {
        const int Retail=0x198655,Entries=0x6669/3,Header=16;
        static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTPIX01");
        const int Segments=RendererSegmentProjectionCode.RetailHook,
            Objects=RendererObjectProducerCode.RetailHook,Walls=RendererPreWallsCode.RetailHook;

        internal static int Count(Map map){
            if(map.Vertices.Count==0)return 0;
            double dx=map.Vertices.Max(p=>p.X)-map.Vertices.Min(p=>p.X);
            double dy=map.Vertices.Max(p=>p.Y)-map.Vertices.Min(p=>p.Y);
            int depth=(int)Math.Ceiling(Math.Sqrt(dx*dx+dy*dy))+32;
            int last=depth*5/4;
            if(last<Entries)return 0;
            // rlvobjs.a caps depth at 7167 before aspect adjustment.
            // rltracew.a inverts quantized 1/depth before rltracew2.a
            // indexes the unadjusted table. Allow for rounding downward.
            int inverse=32768/Math.Max(1,32768/depth);
            return 1+Math.Max(8960,Math.Max(last,inverse));
        }
        static int Bank(int address){return 0x40+(address>>16);}
        static bool Room(int table,int count){
            return table>=Header&&count>Entries&&count<=(65536-Header)/3&&
                table+3*count<=ExpandedLevelSpace.Limit&&((table-Header)>>16)==((table+3*count-1)>>16);
        }
        // Derive ownership from the actual operand, never by scanning a
        // modified cartridge for a run of empty bytes or a tag alone.
        internal static int Address(byte[] rom){
            if(rom==null||rom.Length<0x200000)return 0;
            int table=((rom[0x3dac]-0x40)<<16)+Bin.U16(rom,0x3ef0);
            if(table==Retail||table<Header||table>=Math.Min(rom.Length,ExpandedLevelSpace.Limit)||!Bin.Matches(rom,table-Header,Tag))return 0;
            int n=Bin.U16(rom,table-8);
            Bin.Require(Room(table,n)&&table+3*n<=rom.Length&&Bin.U16(rom,table-6)==(n^65535)&&
                Bin.U16(rom,table-4)==(table&65535)&&Bin.U16(rom,table-2)==Bank(table),
                "Damaged long-distance level projection header.");
            return table;
        }
        static void SetBank(byte[] code,int p,int address){
            Bin.Require(Bin.Matches(code,p,new byte[]{0xa0,0x59,0x3f,0xdf}),"Unknown projection table bank instruction.");
            code[p+1]=(byte)Bank(address);
        }
        internal static byte[] ClipSuffix(byte[] rom){
            // The first bank select follows the clip loop. A fitted campaign
            // may own a different projection bank, verified by Address().
            var tail=new byte[]{0x3d,0xaa,0x86,0xa0,0x59,0x3f,0xdf};
            int address=Address(rom);
            if(address!=0)SetBank(tail,3,address);
            return tail;
        }
        static void SetPointer(byte[] code,int p,int address,int instruction){
            Bin.Require(code[p]==instruction&&Bin.U16(code,p+1)==(Retail&65535),"Unknown projection table address instruction.");
            Bin.W16(code,p+1,address);
        }
        // Operate on owned relative operands only. The optional look
        // renderer expands two horizon instructions before the last one.
        internal static void Bind(byte[] code,int start,int block,int address){
            int offset=start-block;
            if(block==Segments){
                SetBank(code,offset+0x3dab,address);
                SetBank(code,offset+0x3ed9,address);
                SetPointer(code,offset+0x3eef,address,0xf0);
                SetPointer(code,offset+0x3f4c,address,0xf0);
            }else if(block==Objects){
                SetBank(code,offset+0x46f8,address);
                SetPointer(code,offset+0x46fc,address,0xf0);
            }else{
                Bin.Require(block==Walls,"Unknown map projection block.");
                SetBank(code,offset+0x4977,address);
                int p=offset+0x4a6d;
                if(code[start+0x5a]==0x3d&&code[start+0x89]==0x3d)p+=2;
                SetPointer(code,p,address,0xf4);
            }
        }
        internal static bool Matches(byte[] rom,int block,byte[] original){
            int address=Address(rom);
            if(address==0)return PwadViewSafety.Matches(rom,block,original);
            var expected=(byte[])original.Clone();
            Bind(expected,0,block,address);
            return PwadViewSafety.Matches(rom,block,expected);
        }
        internal static byte[] Inline(byte[] rom,RendererSessionBlock block){
            byte[] data=block.Code;
            if(block.PC==RendererPreWallsCode.RetailPC){
                int address=Address(rom);
                if(address!=0)Bind(data,0,Walls,address);
            }
            return PwadViewSafety.Expected(rom,block.PC-0x8000,data);
        }
        internal static void Verify(byte[] rom,int table){
            Bin.Require(table!=0&&Address(rom)==table,"The extended level projection table was moved without its renderer.");
            int count=Bin.U16(rom,table-8);
            for(int i=0;i<Entries*3;i++)Bin.Require(rom[table+i]==rom[Retail+i],"The original projection values changed during placement.");
            for(int i=Entries;i<count;i++){
                int p=table+i*3;
                Bin.Require(Bin.U16(rom,p)==4194304/i&&rom[p+2]==0,"Invalid far-wall scale factor.");
            }
            int wall=0x4a6e+(rom[Walls+0x5a]==0x3d&&rom[Walls+0x89]==0x3d?2:0);
            Bin.Require(new[]{0x3dac,0x3eda,0x46f9,0x4978}.All(p=>rom[p]==Bank(table))&&
                new[]{0x3ef0,0x3f4d,0x46fd,wall}.All(p=>Bin.U16(rom,p)==(table&65535)),
                "Another engine option replaced the long-distance projection address.");
        }
        internal static void Install(Rom rom,byte[] image,List<Section> free){
            int count=CampaignStorage.Playable(rom.Project).Where(m=>m.ExtendedProjection)
                .Select(Count).DefaultIfEmpty().Max();
            if(count==0)return;
            var budget=rom.Budget;
            int size=Header+3*count;
            var disabled=rom.Project.CampaignSlots;
            Section area=PwadBankLayout.Uses(rom.Project)?PwadBankLayout.ScaleBlock(free,size):null;
            if(area==null&&rom.Project.ForceFourMiB&&size<=65536){
                area=free.Where(s=>s.Start>=ExpandedLevelSpace.First&&s.Size>=size&&Room(s.Start+Header,count))
                    .OrderBy(s=>s.Size).ThenBy(s=>s.Start).FirstOrDefault();
            }
            if(area==null&&!rom.IsModified&&disabled!=null&&size<=65536&&!PwadBankLayout.Uses(rom.Project)){
                // Use only whole released geometry blocks. A full roster
                // can also release a stock A block when that map moved to
                // an expansion bank. Destination already checked its old
                // owner. Verify that the live pointer now leads upstairs.
                var candidates=rom.Project.Maps.Where(m=>!disabled.Contains(m.Slot)?CampaignStorage.Empty(image,m.Slot):
                    (m.ExpandedGroups&ExpandedLevelSpace.Geometry)!=0&&
                    ExpandedLevelSpace.Bank(image[Rom.TableBank+0x32a8+m.Slot*4+2])>=ExpandedLevelSpace.First)
                    .Select(m=>rom.GetSection(m.Slot,"A")).Where(s=>s.Size>=size&&Room(s.Start+Header,count));
                area=candidates.Select(s=>free.FirstOrDefault(q=>q.Start==s.Start&&q.Size==s.Size))
                    .Where(s=>s!=null).OrderBy(s=>s.Size).ThenBy(s=>s.Start).FirstOrDefault();
            }
            if(area==null){
                budget.ProjectionWarning="Long sight lines may show distorted walls. The extended scale table needs "+
                    size+" bytes in a single unused 64 KiB bank. Reduce map extents or select fewer maps.";
                return;
            }
            Bin.Require(free.Count(s=>s.Start<area.Start+size&&area.Start<s.Start+s.Size)==1,
                "Overlapping map storage for the projection table.");
            for(int p=area.Start;p<area.Start+size;p++)
                Bin.Require(image[p]==255,"The level projection table would overwrite another asset.");
            int table=area.Start+Header;
            Buffer.BlockCopy(Tag,0,image,area.Start,Tag.Length);
            Bin.W16(image,table-8,count);
            Bin.W16(image,table-6,count^65535);
            Bin.W16(image,table-4,table);
            Bin.W16(image,table-2,Bank(table));
            Buffer.BlockCopy(image,Retail,image,table,3*Entries);
            // mkrlpixscale.c packs 128/index as an integer byte followed
            // logically by a 15-bit fraction. At this distance integer=0.
            for(int i=Entries;i<count;i++){
                Bin.W16(image,table+3*i,4194304/i);
                image[table+3*i+2]=0;
            }
            foreach(int block in new[]{Segments,Objects,Walls})Bind(image,block,block,table);
            Verify(image,table);
            free.Remove(area);
            if(area.Size>size)free.Add(new Section{Start=area.Start+size,Size=area.Size-size});
            budget.Maps+=size;budget.ProjectionBytes=size;
            if(table>=ExpandedLevelSpace.First)budget.ExpandedMapBytes+=size;
        }
    }
}
