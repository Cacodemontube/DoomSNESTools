using System;using System.Linq;
namespace DoomSNESed {
 // Gameplay input extension. Native X cycling remains a separate fallback.
 // Bridge saves R8 in dead R4; native continuations immediately replace R1.
 // R9/raw joystick and all unrelated SRAM are preserved. Movement filtering
 // and owned installation are separate from this cycle primitive.
 public static class WeaponChordCode {
  public const int Hook=0x31a,NativeCycle=0x8329,Switch=0x834a,Return=0x8324,Forward=256,Backward=276,Bits=296,Size=336;
  public static readonly byte[] Native={0x29,0x10,0xa1,0x40,0x71,9,0x29,1,0x3d,0xa0,0x15,0x71,8,0x22,1};
  public static byte[] Bridge(int address){Bin.Require(address>=0x1f0010&&address<=0x200000-Size,"Weapon chord must fit native bank5F.");return new byte[]{0x28,0x14,0xf0,(byte)address,(byte)(address>>8),0xa8,0x5f,0x3d,0x98,1,0x24,0x18,0x23,0x1f,1};}
  public static byte[] Build(int address,int[] order,bool legacy=false){
   Bin.Require(address>=0x1f0010&&address<=0x200000-Size&&order!=null&&order.Length>=8&&order.Length<=10&&order[0]==0&&order.All(v=>v>=0&&v<10)&&order.Distinct().Count()==order.Length&&Enumerable.Range(0,8).All(order.Contains),"Choose a complete visible weapon order with Fist first.");
   var c=new AutomapSectorPolygonCode.Code(address&65535);
   c.Word(1,0x30);c.Emit(0xb9,0x71,0x3f,0x61);c.If(8,"native");
   c.Word(3,0x0c00);c.Emit(0xb9,0x73);c.Word(3,0x0800);c.Emit(0xb0,0x3f,0x63);c.If(9,"up");c.Word(3,0x0400);c.Emit(0xb0,0x3f,0x63);c.If(8,"switch");c.Word(5,address+Backward);c.Jump("edge");
   c.Mark("up");c.Word(5,address+Forward);c.Mark("edge");if(legacy){c.Emit(0x3d,0xa0,0x15,0x73);c.If(8,"switch");} // v2 directions are already one-shot pulses.
   c.Emit(0x3d,0xa1,0xec);c.Word(3,0x0100);c.Emit(0x21,0xc3);c.Emit(0x3d,0xa2,0xf2);c.Word(3,20);c.Emit(0xb2,0x3f,0x63);c.If(0x0d,"reset");c.Emit(0xb2,0x3e,0x71);c.If(9,"valid");c.Mark("reset");c.Emit(0xa2,0);c.Mark("valid");
   c.Emit(0xa6,10,0xa0,0x5f,0x3f,0xdf);c.Mark("candidate");c.Emit(0xb2,0x1e,0x55,0x12,0xef);c.Word(0,address+Bits);c.Emit(0xb2,0x1e,0x50,0xef,0xde,0x3d,0xef,0x71);c.If(8,"found");c.Emit(0xe6);c.If(8,"candidate");c.Emit(0xa2,0);c.Mark("found");c.Emit(0x3e,0xa2,0xf2,0xa0,0x5c,0x3f,0xdf);c.Jump("switch");
   c.Mark("native");c.Emit(0x29,0x10,0xa1,0x40,0x71);c.If(9,"switch");c.Emit(0x3d,0xa0,0x15,0x71);c.If(8,"switch");c.Word(0,NativeCycle);c.Jump("return");
   c.Mark("switch");c.Word(0,Switch);c.Mark("return");c.Emit(0x20,0x13);c.Word(0,Return);c.Emit(0xa8,0,0x3d,0x98,1);
   Func<int,int> map;byte[] main=c.FinishCompacted(out map);Bin.Require(main.Length<=Forward,"Weapon chord input exceeds its code reservation.");var result=Enumerable.Repeat((byte)1,Size).ToArray();Buffer.BlockCopy(main,0,result,0,main.Length);
   for(int slot=0;slot<10;slot++){result[Forward+slot*2]=0;result[Forward+slot*2+1]=0;result[Backward+slot*2]=0;result[Backward+slot*2+1]=0;Bin.W16(result,Bits+slot*2,order.Contains(slot)?slot<8?1<<(slot+8):1<<(slot-2):0);}
   for(int i=0;i<order.Length;i++){result[Forward+order[i]*2]=(byte)(order[(i+1)%order.Length]*2);result[Backward+order[i]*2]=(byte)(order[(i+order.Length-1)%order.Length]*2);}return result;
  }
 }
}
