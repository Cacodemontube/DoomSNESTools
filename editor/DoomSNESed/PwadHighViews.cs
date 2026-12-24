using System;
using System.Collections.Generic;
using System.Linq;
using Code=DoomSNESed.AutomapSectorPolygonCode.Code;

namespace DoomSNESed {
    // The high-detail renderer already handles narrower tracing and draws.
    // Rebuild its visibility input only when the 168 records fill before
    // clipping. RLMinPixX2/RLMaxPixX2 keep the physical 72-column origin.
    internal static class PwadHighViews {
        internal const int Bytes=228;
        static readonly EngineRamLayout Ram=EngineRamLayout.HighDetailPrototype;
        static void Load(Code c,int reg,string key){c.Emit(Ram.WordInstruction(false,reg,key));}
        static void Save(Code c,int reg,string key){c.Emit(Ram.WordInstruction(true,reg,key));}
        static void Go(Code c,int pc){c.Word(15,pc);c.Emit(1);}
        static void Hook(byte[] bytes,int index,int pc){
            bytes[index]=0xff;Bin.W16(bytes,index+1,pc);bytes[index+3]=1;
        }
        static void Check(Code c,string name){
            Load(c,0,"SLV1Angle");c.Emit(0x20,0xb0);c.If(8,name);
        }
        internal static List<RendererSessionBlock> Build(RendererSessionProgram program,int pc){
            var result=new List<RendererSessionBlock>();int bank=program.DrawingBank;
            Func<int,int> d=program.DrawingAddress;
            int guard=pc-PwadVisibility.ExtraBytes,adaptive=guard-RendererAdaptiveStrips.Bytes;
            int vis=d(0x1400),clip=d(0x7800);
            var first=program.Blocks.Single(p=>p.Bank==bank&&p.PC==d(0x9300)).Code;
            var bsp=first.Skip(first.Length-8).ToArray();
            Bin.Require(bsp[0]==0xf0&&bsp[3]==0xa8&&bsp[4]==program.GeometryBank&&bsp[5]==0x3d&&bsp[6]==0x98,
                "Unrecognized high-detail geometry entry.");
            var c=new Code(pc);
            int reset=c.Bytes.Count;
            c.Emit(0xa0,0);Save(c,0,"SLV1Angle");c.Emit(bsp);
            // Reuse the current list for ordinary adaptive trace splits.
            // If visibility itself was clipped, each new interval needs
            // fresh geometry. Never read an area list after plotting.
            int advance=c.Bytes.Count;
            Check(c,"build");Go(c,clip);
            c.Mark("build");c.Emit(bsp);

            int zones=c.Bytes.Count;
            Check(c,"partial");c.Emit(0xa3,0);c.Word(4,216);c.Jump("set");
            c.Mark("partial");Load(c,3,"RLMinPixX");Load(c,4,"RLMaxPixX");
            c.Mark("set");
            c.Emit(0xb4,0x63);Save(c,0,"SLClipCount");
            c.Word(7,0x7180);c.Emit(0xb4,0x4d);c.Word(5,216);
            c.Emit(0xc5,0x32,0x23,0xb3);c.If(9,"valid");
            c.Emit(0xe3,0xb3,0x31);Save(c,1,"SLClipZoneStart");
            c.Emit(0xd1,0xd1,0xb2,0x31,0xd1,0xd1);Save(c,1,"SLClipZoneEnd");
            c.Mark("valid");Go(c,vis+49);

            int cap=c.Bytes.Count;
            Load(c,0,"SLClipCount");c.Emit(0x20,0xb0);c.If(9,"done");
            Check(c,"split");
            PwadViewPasses.LimitDepth(c,true,"done");
            c.Emit(0xa3,0,0xa4,72);Save(c,4,"SLV1Angle");
            Save(c,3,"RLMinPixX");Save(c,3,"RLMinPixX2");Save(c,4,"RLMaxPixX2");
            c.Word(5,RendererWorkspaceLayout.HighDetailSessionPrototype.ClipRange);
            Save(c,5,"TRClipRangePtr0");c.Jump("retry");
            c.Mark("split");
            Load(c,3,"RLMinPixX");Load(c,4,"RLMaxPixX");
            c.Emit(0xb4,0x63,0xa1,4,0x3f,0x61);c.If(11,"done");
            c.Emit(0x16,3,12,4,1,0x26,3,0xd6,0xb3,0x14,0x56);
            c.Mark("retry");Save(c,4,"RLMaxPixX");Go(c,vis);
            c.Mark("done");Go(c,vis+32);

            int ready=c.Bytes.Count;
            Check(c,"reuse");c.Emit(0xa3,0,0xa4,72);Go(c,d(0x7b00));
            c.Mark("reuse");Go(c,clip);
            Func<int,int> position;
            var code=c.FinishCompacted(out position);
            Bin.Require(pc+Bytes<=65536&&code.Length<=Bytes,"High-detail visibility replay exceeds its allocation ("+code.Length+" bytes).");
            int changes=0;
            foreach(var block in program.Blocks){
                if(block.Bank!=bank){result.Add(block);continue;}
                Bin.Require(block.PC+block.Length<=pc||block.PC>=pc+Bytes,"High-detail view code overlaps drawing data.");
                var data=block.Code;
                if(block.PC==d(0x9300)){
                    Hook(data,data.Length-8,pc+position(reset));
                }else if(block.PC==vis){
                    Bin.Require(Bin.Matches(data,17,new byte[]{0xf0,216,0,0x3e})&&
                        Bin.Matches(data,49,Ram.WordInstruction(false,0,"SLAreaPtr")),"Unknown visibility prologue.");
                    Hook(data,17,pc+position(zones));
                }else if(block.PC==guard){
                    Bin.Require(Bin.U16(data,data.Length-3)==vis+32,"Unknown visibility exit.");
                    Hook(data,data.Length-4,pc+position(cap));
                }else if(block.PC==adaptive){
                    Bin.Require(data[6]==0xff&&Bin.U16(data,7)==clip,"Unknown adaptive trace entry.");
                    Hook(data,6,pc+position(advance));
                }else if(block.PC==d(0x7a00)){
                    Bin.Require(Bin.Matches(data,0,new byte[]{0xa3,0,0xa4,72}),"Unknown first high-detail strip.");
                    Hook(data,0,pc+position(ready));
                }else{result.Add(block);continue;}
                result.Add(new RendererSessionBlock(bank,block.PC,data));changes++;
            }
            Bin.Require(changes==5,"Incomplete high-detail view passes.");
            result.Add(new RendererSessionBlock(bank,pc,code));
            return result;
        }
    }
}
