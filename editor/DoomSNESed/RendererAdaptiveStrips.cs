using System;
using System.Collections.Generic;

namespace DoomSNESed {
    // At 216 pixels the stock three transfers still cover 72 columns each.
    // In a crowded strip the growing wall list can catch the descending,
    // still unread pre-wall list even when the floor list itself fits.
    // Partition the trace before either list is emitted. Each pass keeps
    // the same projection, physical framebuffer, and three CPU transfers.
    internal static class RendererAdaptiveStrips {
        internal const int Bytes=132;
        // Conservative subdivision threshold on the sum of clipped segment
        // widths, not a byte limit. One column can emit both upper and lower
        // wall plots. Each full trace also shares RAM with sprites and floors.
        internal const int CrossingBudget=340;
        static readonly EngineRamLayout Ram=EngineRamLayout.HighDetailPrototype;
        static readonly int Range=RendererWorkspaceLayout.HighDetailSessionPrototype.ClipRange;

        static void To(AutomapSectorPolygonCode.Code code,int pc){
            code.Word(15,pc);code.Emit(1);
        }
        static byte[] Assemble(int pc,Func<int,int> address,bool guarded,out int next,out int after,out int check){
            var c=new AutomapSectorPolygonCode.Code(pc);
            // rltrace.a uses RLMinPixX and RLMaxPixX as the active bounds.
            // Their X2 counterparts retain the physical origin for plots.
            // TRClipRangePtr0 is the unused base word next to the live cursor.
            c.Word(5,Range);
            c.Mark("start");
            c.Emit(Ram.WordInstruction(true,5,"TRClipRangePtr0"));
            To(c,address(0x7800));

            // End of sprite drawing. Finish the CPU transfer only after
            // every group of columns in this strip has reached the bitmap.
            int atNext=c.Bytes.Count;
            c.Emit(0x3d,0x4c);
            c.Emit(Ram.WordInstruction(false,3,"RLMaxPixX"));
            c.Emit(Ram.WordInstruction(false,4,"RLMaxPixX2"));
            c.Emit(0xb3,0x3f,0x64);c.If(9,"finish");
            c.Emit(Ram.WordInstruction(false,4,"RLMinPixX"));
            c.Emit(0xb3,0x64); // R0 = width of the previous pass
            c.Emit(Ram.WordInstruction(true,3,"RLMinPixX"));
            c.Emit(0x23,0x50);
            c.Emit(Ram.WordInstruction(true,3,"RLMaxPixX"));
            c.Emit(Ram.WordInstruction(false,5,"TRClipRangePtr0"));
            c.Emit(0x25,0x50,0x25,0x50);
            c.WordLabel(15,"start");c.Emit(1);

            // The first pass yields to the normal draw phase and clears the
            // framebuffer. Subsequent passes retain columns already drawn.
            int atAfter=c.Bytes.Count;
            c.Emit(Ram.WordInstruction(false,3,"RLMinPixX"));
            c.Emit(Ram.WordInstruction(false,4,"RLMinPixX2"));
            c.Emit(0xb3,0x3f,0x64);c.If(9,"finish");
            c.Emit(0xa0,1,0x3d,0x4e);
            To(c,address(0x5000));
            c.Mark("finish");To(c,address(0x4000));

            // Same stride and clipped XsT byte as _RLBuildTraceWalls.
            // The -1 marker denotes a clipped segment. Reclip the original
            // endpoints at half width if the visible columns are too dense.
            int atCheck=c.Bytes.Count;
            c.Word(4,0x7143);
            c.Emit(Ram.WordInstruction(false,5,"VSegListEnd"));
            c.Emit(0xd5,0xa1,62);c.Word(6,CrossingBudget);
            c.Mark("count");
            c.Emit(0x24,0x51,0xb4,0x65);c.If(9,"trace");
            c.Emit(0x3d,0x44,0x95);c.If(11,"count");
            c.Emit(0x26,0x60);c.If(10,"count");
            c.Emit(Ram.WordInstruction(false,3,"RLMaxPixX"));
            c.Emit(Ram.WordInstruction(false,4,"RLMinPixX"));
            c.Emit(0xb3,0x64,0x16,3);
            if(guarded){
                // LSR set carry for an odd width. Halve even strips. For
                // widths 9 and 3, halve again and round up to get 3 and 1.
                // All passes divide the previous width exactly. At width
                // one, the 168-segment limit guarantees a bounded trace.
                c.Emit(12,4,1,0x26,3,0xd6); // bcc +4 / nop / with r6 / lsr / inc r6
            }else{
                c.Emit(0xb6,0x3e,0x69);
                c.If(11,"trace"); // retain the earlier 9-column minimum
            }
            c.Emit(0x24,0x56);
            c.Emit(Ram.WordInstruction(true,4,"RLMaxPixX"));
            To(c,address(0x7800));
            c.Mark("trace");To(c,address(0x600f));
            Func<int,int> offset;
            var bytes=c.FinishCompacted(out offset);
            Bin.Require(bytes.Length==Bytes-1&&pc>=0&&pc+Bytes<=65536,"Adaptive trace exceeds its owned drawing block.");
            next=pc+offset(atNext);after=pc+offset(atAfter);check=pc+offset(atCheck);
            return bytes;
        }

        static int Locate(byte[] block,params byte[] pattern){
            int found=-1;
            for(int i=0;i+pattern.Length<=block.Length;i++){
                if(!Bin.Matches(block,i,pattern))continue;
                Bin.Require(found==-1,"Ambiguous adaptive projection instruction.");
                found=i;
            }
            Bin.Require(found>=0,"Missing adaptive projection instruction.");
            return found;
        }
        static void Redirect(byte[] block,int index,int expected,int target){
            Bin.Require(Bin.U16(block,index)==expected,"Unknown adaptive drawing continuation.");
            Bin.W16(block,index,target);
        }
        internal static List<RendererSessionBlock> Build(RendererSessionProgram program,int pc,bool guarded=false){
            int bank=program.DrawingBank;
            Func<int,int> d=program.DrawingAddress;
            int next,after,check;
            var helper=Assemble(pc,d,guarded,out next,out after,out check);
            var result=new List<RendererSessionBlock>();
            int changed=0;
            foreach(var block in program.Blocks){
                if(block.Bank!=bank){result.Add(block);continue;}
                Bin.Require(block.PC+block.Length<=pc||block.PC>=pc+Bytes,"Adaptive trace overlaps drawing code.");
                var data=block.Code;
                if(block.PC==d(0x7b00)){
                    Redirect(data,17,d(0x7800),pc);
                }else if(block.PC==d(0x7800)){
                    Redirect(data,0x55,d(0x600f),check);
                    int at=Locate(data,0x3d,0xaa,9,0x3d,0xa9,8);
                    data[at+2]=Ram.ShortWord("RLMaxPixX");data[at+5]=Ram.ShortWord("RLMinPixX");
                    at=Locate(data,0xf5,(byte)Range,(byte)(Range>>8));
                    Buffer.BlockCopy(Ram.WordInstruction(false,5,"TRClipRangePtr0"),0,data,at,3);
                }else if(block.PC==d(0x7000)){
                    int at=Locate(data,0xa0,16,0x14,0x3d,0x40,0xa0,18,0x16,0x3d,0x40);
                    data[at+1]=(byte)Ram.Address("RLMinPixX");data[at+6]=(byte)Ram.Address("RLMaxPixX");
                }else if(block.PC==d(0x6b00)){
                    int at=Locate(data,0x50,0xc0,0x3d,0xa4,6,0x54,0x51);
                    data[at+4]=Ram.ShortWord("RLMinPixX2");
                }else if(block.PC==d(0x7500)){
                    Bin.Require(Bin.Matches(data,6,Ram.WordInstruction(false,0,"RLNextCode")),"Unknown object draw continuation.");
                    data[6]=0xf0;Bin.W16(data,7,next);
                }else if(block.PC==d(0x3000)){
                    Redirect(data,1,d(0x4000),after);
                }else{result.Add(block);continue;}
                changed++;
                result.Add(new RendererSessionBlock(bank,block.PC,data));
            }
            Bin.Require(changed==6,"Adaptive trace requires the compact high-detail renderer.");
            result.Add(new RendererSessionBlock(bank,pc,helper));
            return result;
        }
    }
}
