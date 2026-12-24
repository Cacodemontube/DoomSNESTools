using System;using System.Linq;using System.Text;using System.Collections.Generic;
namespace DoomSNESed {
 // Private general behavior router; not a registered/exported ROM format yet.
 // R3 sleep flag,R2 previous target,R12 actor,R11 return,ROMBR/PBR5F.
 // Returns R2=native continuation (0 means no attack),R3=target or32767.
 // Scratch R0/R1/R14/flags. R4..R13 and banks preserved; friend mode writes
 // only actor.Target, temporarily holding the return while the selector runs.
 public static class ActorBehaviorProgramCode {
  public const int Selector=512,Modes=832,Targets=1088,Bitmaps=1600;
  static void Return(AutomapSectorPolygonCode.Code code,int continuation){if(continuation<0)code.Emit(0x9b,1);else{code.Word(15,continuation);code.Emit(1);}}
  public static byte[] Build(int address,byte[] modes,byte[][] targets,int continuation=-1,bool distanceInput=false){
   Bin.Require((address>>16)==31&&(address&65535)>=16&&modes!=null&&modes.Length==256&&modes.All(m=>m<=2)&&targets!=null&&targets.Length==256&&targets.All(t=>t!=null&&t.Length==32),"Expected256 valid actor modes and target bitmaps.");
   var unique=new List<byte[]>();int[] offsets=new int[256];for(int i=0;i<256;i++){int index=unique.FindIndex(b=>b.SequenceEqual(targets[i]));if(index<0){index=unique.Count;unique.Add((byte[])targets[i].Clone());}offsets[i]=((address+Bitmaps+127)&~127)-address+index*128;}
   int bitmapStart=((address+Bitmaps+127)&~127)-address;int length=Bitmaps+127+unique.Count*128;Bin.Require((address&65535)+length<=65536,"Actor behavior data exceeds bank5F.");var c=new AutomapSectorPolygonCode.Code(address&65535);
   c.Emit(0xa0,5,0x5c,0x3d,0x40);c.Word(1,address+Modes);c.Emit(0x1e,0x51,0xef,0x20,0xb0);c.If(9,"native");c.Emit(0x23,0xb3);c.If(8,"wake");c.Emit(0xa1,1,0xb0,0x3f,0x61);c.If(9,"docile");
   // Preserve the outer return in the target field while the selector owns R11.
   if(distanceInput){c.Emit(0xa1,34,0x21,0x5c,0x41,0x20,0xb0);c.If(9,"advance");c.Emit(0x22,0xb0);c.Jump("preferred");c.Mark("advance");c.Emit(0xa1,38,0x22,0x51);c.Mark("preferred");}else{c.Emit(0x22,0xb2);c.If(8,"preferred");c.Emit(0xa1,36,0x21,0x5c,0x12,0x41,0xa1,38,0x22,0x51);c.Mark("preferred");}c.Emit(0xa1,34,0x21,0x5c,0xbb,0x31);
   c.Emit(0xa0,5,0x5c,0x3d,0x40,0x50);c.Word(1,address+Targets);c.Emit(0x1e,0x51,0x13,0xef,0xde,0x23,0x3d,0xef);c.Call("selector","selected");
   c.Emit(0x20,0x13,0xa1,34,0x21,0x5c,0x1b,0x41,0xb3,0x31,0x23,0xb3);c.If(9,"none");c.Word(2,0x8f14);Return(c,continuation);
   c.Mark("docile");c.Emit(0xa1,34,0x21,0x5c,0xa0,0,0x31);c.Mark("none");c.Word(3,32767);c.Word(2,0);Return(c,continuation);
   c.Mark("wake");c.Emit(0x22,0x13);c.Word(2,0x8f50);Return(c,continuation);
   c.Mark("native");c.Emit(0x23,0xb3);c.If(8,"sleep");c.Emit(0x22,0x13);c.Word(2,0x8f14);Return(c,continuation);c.Mark("sleep");c.Emit(0x22,0x13);c.Word(2,0x8f46);Return(c,continuation);
   Bin.Require(c.Bytes.Count<=Selector-16,"General actor router overlaps selector.");while(c.Bytes.Count<Selector-16)c.Emit(1);c.Emit(Encoding.ASCII.GetBytes("DSTARB01"));c.Emit(1,0,0,0,0,0,0,0);c.Mark("selector");c.Emit(ActorTargetCursorCode.Build(address+Selector));c.Finish();var result=new byte[length];Buffer.BlockCopy(c.Bytes.ToArray(),0,result,0,c.Bytes.Count);Buffer.BlockCopy(modes,0,result,Modes,256);for(int i=0;i<256;i++)Bin.W16(result,Targets+i*2,address+offsets[i]);for(int i=0;i<unique.Count;i++)Buffer.BlockCopy(unique[i],0,result,bitmapStart+i*128,32);return result;
  }
 }
}




