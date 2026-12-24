using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // rlsegs4.a runs before rltracef.a. Its three lists are independent of
    // floor records. Only the renderer sees the temporary solid bit. The
    // original linedefs, action targets, line flags and collision stay live.
    internal static class PwadVisibility {
        internal const int SegmentLimit=168,SectorLimit=63,ZoneLimit=36;
        const int Origin=RendererVisibleSegmentsCode.RetailPC;
        const int Hook=RendererVisibleSegmentsCode.RetailHook;
        const int List=0x7180,Stride=62,End=List+Stride*SegmentLimit;
        // Eight small blocks fit the verified alignment tails in the retail
        // renderer. Relocated high-detail code owns an equivalent suffix.
        static readonly int[] Holes={0x4cb2,0x4e06,0x45ea,0x42fe,0x43e5,0x537e,0x4f69,0x41c6};
        static readonly int[] Sizes={19,22,17,13,13,11,14,8};
        internal const int ExtraBytes=130;
        internal const string PortalDescription="Closed doors block the view. Scenery stays visible over low sky edges.";
        internal const string Description=PortalDescription+" Empty sectors skip the sprite list. " +
            "Extreme views can omit distant walls or sprites at 168 visible segments or 63 occupied sectors.";

        static byte[] Join(params byte[][] pieces){
            return pieces.SelectMany(q=>q).ToArray();
        }
        static byte[] Jump(int pc){
            Bin.Require(pc>=0&&pc<=65535,"Visibility helper leaves its program bank.");
            return new byte[]{0xff,(byte)pc,(byte)(pc>>8),1};
        }
        static void Set(byte[] code,int at,byte[] before,byte[] after){
            Bin.Require(before.Length==after.Length&&Bin.Matches(code,at,before),"Unrecognized visible segment instruction.");
            Buffer.BlockCopy(after,0,code,at,after.Length);
        }
        static byte[] Native(){
            return RendererVisibleSegmentsCode.Build(Origin,EngineRamLayout.Retail,false,0xc1dc,0);
        }
        // rlsegs4.a rolls the native flags left by one. Bit 0 is temporary
        // solid (including a closed door), bit 1 is solid and bit 2 is SKY.
        // rlvsegs2.a skips the upper face between two sky ceilings. Even if
        // the far sector is zero-height, the scenery behind it must still
        // fill the top of the strip. Clipping it leaves the last strip there.
        const byte BranchCarry=13,BranchNonzero=8;
        static int Head(bool high){
            return high?1+(EngineRamLayout.HighDetailPrototype.Address("EMBSP")+2>127?1:0):0;
        }
        static byte[] FlagTest(int target,bool legacy){
            // FROM R5, ALT2, AND #7, IWT R15, NOP. The jump and its delay
            // slot preserve Z for BNE. Leave R5 itself and native clipping alone.
            return legacy?Join(new byte[]{0xb5,3},Jump(target),new byte[]{1}):
                Join(new byte[]{0xb5,0x3e,0x77},Jump(target));
        }
        internal static bool LegacyBranch(byte[] image,int helper){
            return image[helper]==BranchCarry;
        }
        sealed class Layout {
            internal readonly byte[] Body;
            internal readonly List<byte[]> Helpers=new List<byte[]>();
            internal Layout(byte[] code,int pc,int suffix,bool high,bool legacySky=false){
                Body=code;
                var ram=high?EngineRamLayout.HighDetailPrototype:EngineRamLayout.Retail;
                int[] addr=new int[Sizes.Length];
                for(int i=0;i<addr.Length;i++){
                    addr[i]=high?suffix:0x8000+Holes[i];
                    suffix+=Sizes[i];
                }
                // Two physical-width loads and the moved BSP bank operand
                // grow the high-detail graph. All jump targets are local.
                int head=Head(high);
                int tail=head+(high?1:0);
                int clamp=0xc086-Origin+head,sector=0xc043-Origin+head;
                int zone=0xc0d0-Origin+tail,limit=0xc1b9-Origin+tail;
                int done=pc+(0xbfdc-Origin)+(high?1:0);
                // The last byte of each inline look module occupies part of
                // the adjacent alignment tail. Keep both bytes untouched.
                Set(code,clamp,new byte[]{0x2d,0xbd,10,3,1,0xad,0},FlagTest(addr[0],legacySky));
                // R5 holds the shifted flags. A solid side has no far sector.
                // Otherwise follow SEG+7 -> EMFACES -> far sector index. Read
                // the *current* floor and ceiling, including platforms, every
                // frame. The first face itself still draws normally.
                Helpers.Add(Join(new byte[]{legacySky?BranchCarry:BranchNonzero,13,0xb8,0x1e,0x3e,0x57},
                    ram.WordInstruction(false,9,"EMFACES"),new byte[]{0xef,0xde},Jump(addr[1]),Jump(addr[2]+6)));
                Helpers.Add(Join(new byte[]{0x3d,0xef,0x1e,0x59,0xde,0xf9,0x82,0x30,0xef,0x3f,0x8e,0x29,0x50,0x11,0x49,0xd9,0xd9,0x49},Jump(addr[2])));
                Helpers.Add(Join(new byte[]{0xb1,0x60,11,2,1,0xd5,0x2d,0xbd,10,3,1,0xad,0},Jump(pc+clamp+7)));

                // _RLVSectors lives in the 128 unused bytes following one
                // column of screen tiles. The last word is the terminator.
                // rlsdObjects is the head of the sector's actual object list.
                Set(code,sector,new byte[]{0xb2,0x31,0xd1,0xd1},Jump(addr[3]));
                Helpers.Add(Join(new byte[]{0xb2,0x3e,0x5c,0x40,0x20,0xb0,0xf0,0xfe,0x0d},Jump(addr[4])));
                Helpers.Add(Join(new byte[]{9,7,0x61,9,4,0xb2,0x31,0xd1,0xd1},Jump(pc+sector+4)));

                // If no clip node remains, emit the span as non-occluding.
                // Never follow a list entry copied over a live BSP area.
                int zoneEnd=End+4*ZoneLimit*(high?2:1);
                var load=ram.WordInstruction(false,1,"SLClipZoneEnd");
                Set(code,zone,Join(load,new byte[]{0x20,0xb3}),Join(Jump(addr[5]),new byte[]{1}));
                Helpers.Add(Join(load,new byte[]{0xf0,(byte)zoneEnd,(byte)(zoneEnd>>8),0x61},Jump(addr[6])));
                Helpers.Add(Join(new byte[]{9,7,1,0x20,0xb3},Jump(pc+zone+5),new byte[]{0xe5},Jump(pc+zone+30)));

                // At the normal return from _RLAddVSeg, R7 already points to
                // the next 62-byte record. At capacity terminate through the
                // engine's usual end-of-visibility path, before the next write.
                var decrement=Join(ram.WordInstruction(false,0,"SLClipCount"),new byte[]{0x6e});
                var last=Join(decrement,new byte[]{9,3,0x90,0x9b,1},Jump(done));
                var check=Join(new byte[]{0xf0,(byte)(End&255),(byte)(End>>8),0x3f,0x67,9,3,1,0x9b,1},Jump(done));
                var guarded=Join(decrement,new byte[]{9,11,0x90},check);
                if(high){
                    // Both return paths (solid and non-solid) enter a block
                    // in the same relocated bank, outside the original graph.
                    Set(code,limit,last,Join(Jump(addr[7]),new byte[]{1,1,1},Jump(addr[7]+7),new byte[]{1,1}));
                    Helpers.Add(guarded);
                }else{
                    Set(code,limit,last,guarded.Take(last.Length).ToArray());
                    Helpers.Add(guarded.Skip(last.Length).ToArray());
                }
                for(int i=0;i<Helpers.Count;i++)
                    Bin.Require(Helpers[i].Length==(high&&i==7?21:Sizes[i]),"Invalid visibility code size.");
            }
        }
        static class Retail {
            internal static readonly byte[] Original=Native();
            internal static readonly Layout Safe=new Layout(Native(),Origin,0,false);
            internal static readonly Layout Legacy=new Layout(Native(),Origin,0,false,true);
        }
        internal static bool Uses(int start){return Array.IndexOf(Holes,start)>=0||start==0x4cb1||start==0x537d;}
        static Layout Identify(byte[] image){
            image=PwadViewPasses.Normalize(image);
            if(image==null||image.Length<=Holes[0])return null;
            var layout=LegacyBranch(image,Holes[0])?Retail.Legacy:Retail.Safe;
            if(!Bin.Matches(image,Hook,layout.Body))return null;
            for(int i=0;i<Holes.Length;i++)if(!Bin.Matches(image,Holes[i],layout.Helpers[i]))return null;
            return layout;
        }
        internal static bool Installed(byte[] image){return Identify(image)!=null;}
        // Called only after matching the complete old graph. Update just the
        // flag test and branch, preserving redraw hooks and floor overlays.
        static void Upgrade(Rom rom,byte[] image,int entry,int helper,bool high){
            int at=entry+(0xc086-Origin)+Head(high);
            int target=high?(helper&65535):0x8000+helper;
            var before=FlagTest(target,true);
            var after=FlagTest(target,false);
            Bin.Require(LegacyBranch(image,helper),"Unrecognized sky visibility branch.");
            Set(image,at,before,after);
            image[helper]=BranchNonzero;
            rom.Budget.EnginePatched++;
            for(int i=0;i<before.Length;i++)if(before[i]!=after[i])rom.Budget.EnginePatched++;
            WadConverter.Checksum(image);
        }
        internal static void UpgradeHigh(Rom rom,byte[] image,RendererAllocation owner){
            int entry=((owner.Program.DrawingBank-0x40)<<16)+owner.Program.DrawingAddress(0x1400);
            Upgrade(rom,image,entry,owner.LegacySkyHelper,true);
            var check=RendererAllocation.Find(image);
            Bin.Require(check!=null&&check.VisibilityGuard&&check.LegacySkyHelper<0,"Incomplete high-detail sky correction.");
        }
        internal static bool Apply(Rom rom,byte[] image){
            var installed=Identify(image);
            if(installed==Retail.Safe)return true;
            if(installed==Retail.Legacy){
                Upgrade(rom,image,Hook,Holes[0],false);
                Bin.Require(Identify(image)==Retail.Safe,"Incomplete sky correction.");
                return true;
            }
            if(RomLayout.SourceBuilt(image)||!Bin.Matches(image,Hook,Retail.Original))return false;
            for(int i=0;i<Holes.Length;i++)if(!Bin.Matches(image,Holes[i],new byte[Sizes[i]]))return false;
            var layout=Retail.Safe;
            Action<int,byte[]> write=(start,data)=>{
                for(int i=0;i<data.Length;i++)if(image[start+i]!=data[i]){
                    image[start+i]=data[i];rom.Budget.EnginePatched++;
                }
            };
            write(Hook,layout.Body);
            for(int i=0;i<Holes.Length;i++)write(Holes[i],layout.Helpers[i]);
            Bin.Require(Installed(image),"Incomplete visible segment protection.");
            WadConverter.Checksum(image);
            return true;
        }
        internal static List<RendererSessionBlock> High(RendererSessionProgram program,int pc,bool legacySky){
            var blocks=new List<RendererSessionBlock>();
            int entry=program.DrawingAddress(0x1400);
            bool found=false;
            foreach(var block in program.Blocks){
                if(block.Bank!=program.DrawingBank){blocks.Add(block);continue;}
                Bin.Require(block.PC+block.Length<=pc||block.PC>=pc+ExtraBytes,"Visibility helper overlaps a renderer block.");
                if(block.PC!=entry){blocks.Add(block);continue;}
                var layout=new Layout(block.Code,entry,pc,true,legacySky);
                blocks.Add(new RendererSessionBlock(block.Bank,entry,layout.Body));
                var bytes=layout.Helpers.SelectMany(h=>h).ToArray();
                Bin.Require(bytes.Length==ExtraBytes,"High-detail visibility suffix is the wrong length.");
                blocks.Add(new RendererSessionBlock(block.Bank,pc,bytes));
                found=true;
            }
            Bin.Require(found,"Missing high-detail visible segment graph.");
            return blocks;
        }
    }
}
