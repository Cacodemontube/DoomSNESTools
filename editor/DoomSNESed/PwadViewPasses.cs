using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Code=DoomSNESed.AutomapSectorPolygonCode.Code;

namespace DoomSNESed {
    // A crowded view can exhaust _RLVSegList *before* rltrace.a clips the
    // picture into thirds. The final clip can independently run out of plot
    // storage. Rebuild only the affected horizontal interval in either case.
    // The CPU still transfers three 72-pixel buffers per frame. No game tick
    // or object movement runs between two intervals in the same picture.
    internal static class PwadViewPasses {
        const int State=0xd0,Left=0xc6,Right=0xc8,Min=10,Max=12;
        const int Slot=0x39ef,Entry=0x3fce,Header=16;
        static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTPASS1");
        static readonly byte[] Parked=Encoding.ASCII.GetBytes("DSTPASS0");
        static readonly byte[] Start={0xa0,0,0x3e,0xa0,0x68,0xfa,0xc0,0x9a,0xf9,0x80,0x71,0xff,4,0xba,1};
        static readonly byte[] Enter={0xff,0xef,0xb9,1,1,1};
        sealed class Edit {
            internal readonly int Offset;
            internal readonly byte[] Before,After;
            internal Edit(int offset,byte[] before,byte[] after){
                Offset=offset;Before=before;After=after;
                Bin.Require(before.Length==after.Length,"Mismatched renderer hook size.");
            }
        }
        static void Load(Code c,int r,int address){c.Emit(0x3d,(byte)(0xa0+r),(byte)(address/2));}
        static void Save(Code c,int r,int address){c.Emit(0x3e,(byte)(0xa0+r),(byte)(address/2));}
        static void Return(Code c,int pc=-1){
            if(pc>=0)c.Word(0,pc);
            c.Emit(0xa8,0,0x3d,0x98,1);
        }
        static void Unpack(Code c){Load(c,4,State);c.Emit(0xb4,0x13,0xc0,0xb4,0x14,0x9e);}
        static void Pack(Code c){c.Emit(0xb3,0x4d,0xc4);Save(c,0,State);}
        // Hundreds of superimposed steps are a depth problem. Rebuilding
        // a BSP for each of 36 (or 216) narrow intervals can then spend
        // seconds on a single picture. Sum uncut X widths on the first
        // overflow only, while all 168 records still have valid endpoints.
        // More than ~28 layers per column: keep the bounded original trace.
        internal static int DepthThreshold(bool high){return high?6144:3072;}
        internal static void LimitDepth(Code c,bool high,string done){
            c.Word(4,0x7186);c.Emit(0xa3,62);c.Word(12,PwadVisibility.SegmentLimit);
            c.Word(6,DepthThreshold(high));c.WordLabel(13,"widths");
            c.Mark("widths");
            c.Emit(0x15,0x44,0xb5,0xc0,0x26,0x60,0xb5,0x9e,0x26,0x50,0xe6);
            c.Emit(0x24,0x53,0x3c,1,0x26,0xb6);c.If(11,done);
        }
        static void Split(Code c,string end){
            // 36 -> 18 -> 9 -> 3. At three columns 168 records contribute
            // at most 504 crossings. Deep stacks still respect both caps.
            c.Emit(0xb4,0x63,0xa1,3,0x3f,0x61);c.If(9,end);
            c.Emit(0x16,3,12,4,1,0x26,3,0xd6,0xb3,0x14,0x56);
        }
        static byte[] Assemble(int address,List<Edit> edits){
            int pc=address&65535,bank=0x40+(address>>16);
            var c=new Code(pc);
            var entries=new List<Tuple<int,byte[],int>>();
            Action<int,byte[]> entry=(at,old)=>entries.Add(Tuple.Create(at,old,c.Bytes.Count));
            // The first BSP call clears SLV1Angle (only used in the alternate
            // rlsegs2a.a). A replay enters at $B9F4 with the same camera.
            edits.Add(new Edit(Slot,new byte[15],Start));
            edits.Add(new Edit(0x39fe,new byte[]{0xfa,0xc0,0x9a,0xf9,0x80,0x71},Enter));
            entry(Entry,new byte[]{0xa0,0x6c,0x3e,0xa0,0x67,0xf7,0x80,0x71});
            Unpack(c);c.Emit(0x24,0xb4);c.If(8,"partial");
            c.Emit(0xa4,108);
            c.Mark("partial");
            // Pre-cover [0,L) and [R,108]. The right sentinel always ends
            // at 108 so an off-strip wall never follows an invalid link.
            c.Emit(0xb4,0x63);Save(c,0,0xce);
            c.Word(7,0x7180);c.Emit(0xb4,0x4d,0xa5,108,0xc5,0x32,0x23,0xb3);c.If(9,"zones");
            c.Emit(0xe3,0xb3,0x31);Save(c,1,0xca);
            c.Emit(0xd1,0xd1,0xb2,0x31,0xd1,0xd1);Save(c,1,0xcc);
            c.Mark("zones");Return(c,0xbfed);

            // The original projected area list is still valid at this exit.
            // Reuse it for the first retry. Once plots have overwritten it
            // subsequent passes restart at the BSP, never on a stale list.
            entry(0x41ca,new byte[]{0xff,0xdc,0xbf,1,0,0,0,0});
            Load(c,0,0xce);c.Emit(0x20,0xb0);c.If(9,"done");
            Unpack(c);c.Emit(0x24,0xb4);c.If(8,"shrink");
            LimitDepth(c,false,"done");
            c.Emit(0xa3,0,0xa4,36);Save(c,3,Min);Save(c,4,Max);
            c.Jump("retry");
            c.Mark("shrink");Split(c,"done");
            c.Mark("retry");Pack(c);Return(c,0xbfbd);
            c.Mark("done");Return(c,0xbfdc);

            edits.Add(new Edit(0x480e,new byte[]{5,12,1},new byte[]{5,0x25,1}));
            edits.Add(new Edit(0x4815,new byte[]{5,5,1},new byte[]{5,0x1e,1}));
            edits.Add(new Edit(0x4818,new byte[]{0xa3,0,0xa4,36},new byte[]{0xff,0x3d,0xc8,1}));
            entry(0x4835,new byte[8]);
            Save(c,3,Min);Save(c,4,Max);
            Load(c,0,State);c.Emit(0x20,0xb0);c.If(9,"bounds");
            c.Mark("restart");Pack(c);Return(c,0xb9f4);
            entry(0x483d,new byte[8]);
            Unpack(c);c.Emit(0x24,0xb4);c.If(8,"bounds");
            c.Emit(0xa3,0,0xa4,36);Save(c,3,Min);Save(c,4,Max);
            c.Mark("bounds");
            // SLAreaPtrV and SLAreaSegCount are dead after projection.
            // Clip sprites to the same interval. Keep the physical origin
            // used for wall textures, floor spans and object columns.
            Save(c,3,Left);Save(c,4,Right);Load(c,3,Min);Load(c,4,Max);Return(c,0xc81c);
            edits.Add(new Edit(0x525b,new byte[]{0xa0,10,0x14,0x3d,0x40,0xa0,12,0x16,0x3d,0x40},
                new byte[]{0x3d,0xa4,0x63,0x3d,0xa6,0x64,1,1,1,1}));

            entry(0x48ad,new byte[]{0xf0,0xc4,0xc8,0xa8,0,0x3d,0x98,1});
            c.Emit(0x26,0xb6);c.If(10,"trace");
            Load(c,4,0xd6);c.Word(2,0x9a30);c.Emit(0xb4,0x62);c.If(9,"trace");
            Load(c,3,Left);Load(c,4,Right);Split(c,"trace");
            c.WordLabel(15,"restart");c.Emit(1);
            c.Mark("trace");Return(c,0xc8c4);

            // First interval returns to the 65816. Later intervals draw
            // directly, preserving the pixels already written. Restore the
            // normal CMODE before opaque walls and flush before rebuilding.
            entry(0x5097,new byte[]{0x3d,0xa0,0xd1,0xa8,0,0x3d,0x98,1});
            Load(c,3,Left);Load(c,4,Min);c.Emit(0xb3,0x64);c.If(8,"redraw");
            Load(c,1,Right);Load(c,2,Max);c.Emit(0xb1,0x62);c.If(9,"clean");
            c.Emit(0xa0,255);Save(c,0,0x108);
            c.Mark("clean");Load(c,0,0x1a2);Return(c);
            c.Mark("redraw");c.Emit(0xa0,1,0x3d,0x4e,0x24,0xb4);c.If(8,"middle");
            Return(c,0xe15d);
            c.Mark("middle");c.Emit(0xa1,36,0xb4,0x61);c.If(8,"last");
            Return(c,0xe157);c.Mark("last");Return(c,0xe151);
            entry(0x63f7,new byte[]{0x3d,0xa0,9,0xa8,0,0x3d,0x98,1});
            Load(c,4,Right);Load(c,2,Max);c.Emit(0xb4,0x62);c.If(9,"finished");
            c.Emit(0x3d,0x4c);Load(c,3,Left);c.Emit(0xb4,0x63,0x24,0x13,0x24,0x50);
            c.WordLabel(15,"restart");c.Emit(1);
            c.Mark("finished");Load(c,0,18);Return(c);
            Func<int,int> offset;
            byte[] data=c.FinishCompacted(out offset);
            foreach(var item in entries){
                int dest=pc+offset(item.Item3);
                edits.Add(new Edit(item.Item1,item.Item2,new byte[]{0xf0,(byte)dest,(byte)(dest>>8),0xa8,(byte)bank,0x3d,0x98,1}));
            }
            Bin.Require(pc+data.Length<=65536,"Crowded view code crosses a program bank.");
            return data;
        }

        static readonly int Payload=Assemble(0,new List<Edit>()).Length;
        internal static int Size{get{return Header+Payload;}}
        static byte[] Marker(int address){
            var bytes=new byte[Start.Length];
            Parked.CopyTo(bytes,0);Bin.W16(bytes,8,address);bytes[10]=(byte)(address>>16);
            Bin.W16(bytes,11,Size);Bin.W16(bytes,13,Size^65535);return bytes;
        }
        static byte[] Block(int address,List<Edit> edits){
            Bin.Require(address>=0x8000&&address<=0x200000-Size&&
                (address>>16)==((address+Size-1)>>16),"Invalid crowded view program address.");
            var bytes=new byte[Size];
            Tag.CopyTo(bytes,0);Bin.W16(bytes,8,Payload);Bin.W16(bytes,10,Payload^65535);
            Bin.W16(bytes,12,address);Bin.W16(bytes,14,address>>16);
            Assemble(address+Header,edits).CopyTo(bytes,Header);
            return bytes;
        }
        // Native vertical look regenerates rltraceo with a one-byte
        // change before _TROS2300. Claim only its exact bound loads.
        static void AlignObjects(byte[] image,List<Edit> edits){
            if(image[0x525b]!=0xda)return;
            int index=edits.FindIndex(p=>p.Offset==0x525b);var edit=edits[index];
            edits[index]=new Edit(0x525c,edit.Before,edit.After);
        }
        static int SlotAddress(byte[] image){
            if(!Bin.Matches(image,Slot,Parked))return 0;
            int at=Bin.U16(image,Slot+8)+(image[Slot+10]<<16);
            Bin.Require(Bin.Matches(image,Slot,Marker(at))&&Bin.Matches(image,at,Block(at,new List<Edit>())),
                "Damaged reserved crowded view program.");
            return at;
        }
        internal static bool PrefersFast(byte[] image){
            if(Installed(image))return false;
            if(!Bin.Matches(image,Slot,Parked)&&
               !(PwadViewSafety.Installed(image)&&PwadVisibility.Installed(image)))return false;
            // A high-detail build can own the active passes and retain
            // this parked copy for switching back to standard detail.
            var owner=RendererAllocation.Find(image);
            return owner==null||!owner.Enabled||!owner.RedrawViews;
        }
        internal static bool Installed(byte[] image){
            return image!=null&&image.Length>=0x200000&&Bin.Matches(image,Slot,Start)&&Bin.Matches(image,0x39fe,Enter);
        }
        // The disabled high-detail gate even intercepts standard frames,
        // sharing six of our entry points. Keep its verified address in
        // the program header while the standard renderer uses them.
        static byte[] Detached(int address){
            return new byte[]{(byte)'D',(byte)'S',(byte)'T',(byte)'H',
                (byte)address,(byte)(address>>8),(byte)(address>>16),
                (byte)(0x6a^address^(address>>8)^(address>>16))};
        }
        // Normalize only after proving the whole program matches the
        // encoded address. Keep its ownership for high/low toggles. The
        // original Cartridge and project source fingerprint stay intact.
        internal static byte[] Normalize(byte[] image){
            if(image==null||image.Length<0x200000)return image;
            bool start=Bin.Matches(image,Slot,Start),enter=Bin.Matches(image,0x39fe,Enter);
            if(!start&&!enter)return image;
            Bin.Require(start&&enter,"Incomplete crowded view entry hooks. Rebuild the PWAD from a clean ROM.");
            int at=((image[Entry+4]-0x40)<<16)+Bin.U16(image,Entry+1)-Header;
            var edits=new List<Edit>();
            var program=Block(at,edits);AlignObjects(image,edits);
            int high=-1;
            if(image[at+3]=='H'){
                high=Bin.U16(image,at+4)+(image[at+6]<<16);
                Detached(high).CopyTo(program,0);
            }
            Bin.Require(Bin.Matches(image,at,program)&&edits.All(p=>Bin.Matches(image,p.Offset,p.After)),
                "Damaged crowded view program or hooks. Rebuild the PWAD from a clean ROM.");
            var staged=(byte[])image.Clone();
            foreach(var p in edits)p.Before.CopyTo(staged,p.Offset);
            if(high>=0){
                Tag.CopyTo(staged,at);
                RendererAllocation.RestoreDisabled(staged,high);
            }
            Marker(at).CopyTo(staged,Slot);WadConverter.Checksum(staged);
            return staged;
        }
        internal static void Protect(byte[] image,List<Section> sections){
            int at=SlotAddress(image);if(at==0)return;
            foreach(var s in sections)if(s.Start<at+Size&&s.Start+s.Size>at)s.Size=Math.Max(0,at-s.Start);
        }
        internal static void Reserve(Rom rom,byte[] image,List<Section> free){
            if(rom.IsModified||rom.Project.FastCrowdedViews==true||!PwadViewSafety.Enabled(rom)||
                RendererSettings.Get(rom.Project.Engine,rom.Bytes)||!Bin.Matches(image,Slot,new byte[15])||
                !Bin.Matches(image,Slot-4,new byte[]{0xef,0x9f,0x9b,0x56})||
                !Bin.Matches(image,Slot+15,new byte[]{0xfa,0xc0,0x9a,0xf9,0x80,0x71}))return;
            // Allocate only from released lower-bank map space. Never move
            // an extra map or change ROM size to fit this optional program.
            var pools=PwadBankLayout.Pool(rom,false);
            var blank=Enumerable.Repeat((byte)255,Size).ToArray();
            var area=free.Where(s=>s.Start>=0x8000&&s.Start+s.Size<=0x200000&&s.Size>=Size&&
                pools.Any(p=>s.Start>=p.Start&&s.Start+s.Size<=p.Start+p.Size))
                .OrderBy(s=>s.Size).ThenBy(s=>s.Start)
                .FirstOrDefault(s=>Bin.Matches(image,s.Start+s.Size-Size,blank));
            if(area==null)return;
            int at=area.Start+area.Size-Size;
            Bin.Require(free.Count(s=>s.Start<at+Size&&s.Start+s.Size>at)==1,"Overlapping level or view storage.");
            Block(at,new List<Edit>()).CopyTo(image,at);Marker(at).CopyTo(image,Slot);
            free.Remove(area);
            if(area.Size>Size)free.Add(new Section{Start=area.Start,Size=area.Size-Size});
            rom.Budget.Maps+=Size;
        }
        internal static void Finish(Rom rom,byte[] image){
            if(RomLayout.SourceBuilt(image))return;
            int at=SlotAddress(image);
            if(at==0&&SlotAddress(rom.Bytes)!=0)throw new System.IO.InvalidDataException("A renderer edit overwrote the reserved view hook.");
            var renderer=at==0?null:RendererAllocation.Find(image);
            if(renderer!=null&&renderer.Enabled)return;
            if(!PwadViewSafety.Installed(image)||!PwadVisibility.Installed(image)||!PwadStripGuard.Installed(image))return;
            var budget=rom.Budget;
            if(rom.Project.FastCrowdedViews==true){
                budget.ViewStorageReport+=" Faster rendering selected. Crowded views can have dark gaps.";
                return;
            }
            if(at==0){
                budget.ViewStorageReport+=" Extra drawing passes unavailable. A clean conversion needs "+Size+
                    " bytes in released level space. Very crowded views can have dark gaps.";
                return;
            }
            if(renderer!=null){
                foreach(var hook in RendererPhaseHooks.Original())hook.Code.CopyTo(image,hook.PC&32767);
                Detached(renderer.DrawingAddress).CopyTo(image,at);
            }
            var edits=new List<Edit>();Block(at,edits);AlignObjects(image,edits);
            Bin.Require(edits.All(p=>p.Offset==Slot||Bin.Matches(image,p.Offset,p.Before)),
                "Another renderer change owns a crowded view hook. Use the faster view setting or rebuild from the base ROM.");
            foreach(var edit in edits){
                for(int i=0;i<edit.After.Length;i++)if(image[edit.Offset+i]!=edit.After[i])budget.EnginePatched++;
                edit.After.CopyTo(image,edit.Offset);
            }
            Bin.Require(Installed(image),"Incomplete crowded view installation.");
            budget.ViewStorageReport="Adaptive visibility: the renderer retries a crowded view in smaller sections down to 3 columns. "+
                PwadVisibility.PortalDescription+" Floor records share drawing memory with walls. "+
                "The extra passes can slow down busy rooms. At the smallest width, 168 visible segments or 63 occupied sectors "+
                "can still hide distant surfaces or actors. Reserved "+Size+" bytes in the original ROM window.";
            WadConverter.Checksum(image);
        }
    }
}
