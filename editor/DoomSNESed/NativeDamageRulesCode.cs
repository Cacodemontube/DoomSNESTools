using System;using System.Linq;
namespace DoomSNESed {
 // rlplayer2.a _RLDamagePlayer, after its native invulnerable/dead guards.
 // Only R0/R1/R4/R11 and flags are scratch. All renderer/task/source
 // registers stay intact. ULReturnAddress is the routine's existing save;
 // no extra RAM, movable record or shared bank0 alignment is required.
 public static class NativeDamageRulesCode {
  public const int Hook=0x50f,Window=29,Continuation=0x852c,Size=256;
  public static readonly byte[] Native="3d a0 00 3e ab aa e0 0a 04 b4 14 03 b4 03 3d a1 ea 21 60 0a 05 b1 50 a1 00 b1 90 24 60".Split(' ').Select(s=>Convert.ToByte(s,16)).ToArray();
  public static byte[] Bridge(int address){Bin.Require(address>=0x1e0010&&address+Size<=0x1f0000,"Damage rules must fit native bank5e.");var b=Enumerable.Repeat((byte)1,Window).ToArray();byte[] save=EngineRamLayout.Retail.WordInstruction(true,11,"ULReturnAddress"),jump={0xf0,(byte)address,(byte)(address>>8),0xab,0x5e,0x3d,0x9b,1},relay={0xff,(byte)(Continuation&255),(byte)(Continuation>>8),1};Buffer.BlockCopy(save,0,b,0,3);Buffer.BlockCopy(jump,0,b,3,jump.Length);Buffer.BlockCopy(relay,0,b,12,relay.Length);return b;}
  static void Percent(AutomapSectorPolygonCode.Code c,int percent,string prefix){
   // Input R4 is retained; output R1 is the exact scaled value. R14 need
   // not be borrowed even temporarily by an armor/task caller.
   Bin.Require(percent>=0&&percent<=100,"Damage percentage must be0..100.");if(percent==100){c.Emit(0x21,0xb4);return;}if(percent==0){c.Word(1,0);return;}if(percent==50||percent==25){c.Emit(0xb4,0x11,0x03);if(percent==25)c.Emit(0xb1,0x11,0x03);return;}
   // Exact floor(D*P/100) without a32-bit product or any borrowed registers:
   // (D/100)*P + floor((D%100)*P/100). The only UMULT operands are<100.
   // Full-width damage is never truncated to the GSU's8-bit multiplier.
   c.Emit(0x20,0xb4);c.Word(1,0);c.Word(11,100);
   c.Mark(prefix+"whole");c.Emit(0xb0,0x3f,0x6b);c.If(12,prefix+"remainder");c.Emit(0x20,0x6b);if(percent<=30){int add=percent;while(add>0){int part=Math.Min(15,add);c.Emit(0x21,0x3e,(byte)(0x50+part));add-=part;}}else{c.Word(11,percent);c.Emit(0x21,0x5b);c.Word(11,100);}c.Jump(prefix+"whole");
   c.Mark(prefix+"remainder");c.Word(11,percent);c.Emit(0x20,0x3d,0x8b);c.Word(11,100);
   c.Mark(prefix+"fraction");c.Emit(0xb0,0x3f,0x6b);c.If(12,prefix+"done");c.Emit(0x20,0x6b,0xd1);c.Jump(prefix+"fraction");
   c.Mark(prefix+"done");
  }
  public static byte[] Build(int address,int easy,int armor){Bridge(address);var c=new AutomapSectorPolygonCode.Code(address&65535,address&65535);Bin.Require(easy>=0&&easy<=100&&armor>=0&&armor<=100,"Damage percentages must be0..100.");
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"SkillLevel"));c.Emit(0xe0);c.If(10,"armor");Percent(c,easy,"easy");c.Emit(0x24,0xb1);
   c.Mark("armor");Percent(c,armor,"absorb");c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"PlayerArmor"));c.Emit(0xb1,0x3f,0x60);c.If(12,"enoughArmor");c.Emit(0x21,0xb0);
   c.Mark("enoughArmor");c.Emit(0x20,0x61);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"PlayerArmor"));c.Emit(0x24,0x61,0x21,0xb0);c.Word(0,0x8000+Hook+12);c.Emit(0xab,0,0xb0,0x3d,0x9b,1);
   Func<int,int> map;var b=c.FinishCompacted(out map);int used=b.Length;Bin.Require(used<=Size,"Damage percentage code exceeds its native reservation.");Array.Resize(ref b,Size);for(int i=used;i<Size;i++)b[i]=1;return b;
  }
 }
}
