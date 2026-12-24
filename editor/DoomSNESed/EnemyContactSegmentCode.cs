using System;
namespace DoomSNESed {
 // Inclusive segment intersection for the movement barrier check.
 // R13 points to eight signed16-bit coordinates A,B,C,D in RAM.
 // R0=intersection. All registers scratch except restored R11; banks remain.
 // Caller supplies8 disjoint scratch bytes and the exact orientation helper.
 internal static class EnemyContactSegmentCode {
  internal const int Size=1024,ScratchBytes=8;
  static void Store(AutomapSectorPolygonCode.Code c,int at,int reg){c.Word(1,at);c.Emit((byte)(0xb0+reg),0x31);}
  static void Read(AutomapSectorPolygonCode.Code c,int at,int reg){c.Word(0,at);c.Emit((byte)(0x10+reg),0x40);}
  static void Point(AutomapSectorPolygonCode.Code c,int index,int register){c.Word(0,index*2);c.Emit(0xbd,0x50,(byte)(0x10+register),0x40);}
  static void Orientation(AutomapSectorPolygonCode.Code c,int scratch,int helper,int[] points,string label){Read(c,scratch+2,13);int[] regs={7,8,9,10,12,13};for(int i=0;i<6;i++)Point(c,points[i],regs[i]);c.WordLabel(11,label);c.Word(15,helper);c.Emit(1);c.Mark(label);}
  static void Pair(AutomapSectorPolygonCode.Code c,int scratch,string label){Store(c,scratch+6,0);Read(c,scratch+4,2);c.Word(1,0);c.Emit(0xb2,0x3f,0x61);c.If(9,label);Read(c,scratch+6,3);c.Emit(0xb3,0x3f,0x61);c.If(9,label);c.Emit(0xb2,0x3f,0x63);c.If(9,"no");c.Mark(label);}
  static void Bounds(AutomapSectorPolygonCode.Code c,int axis,string label){Point(c,axis,1);Point(c,axis+2,2);c.Emit(0xb1,0x3f,0x62);c.If(6,label+"swapA");c.Emit(0x23,0xb1,0x24,0xb2);c.Jump(label+"a");c.Mark(label+"swapA");c.Emit(0x23,0xb2,0x24,0xb1);c.Mark(label+"a");Point(c,axis+4,1);Point(c,axis+6,2);c.Emit(0xb1,0x3f,0x62);c.If(6,label+"swapB");c.Emit(0x25,0xb1,0x26,0xb2);c.Jump(label+"b");c.Mark(label+"swapB");c.Emit(0x25,0xb2,0x26,0xb1);c.Mark(label+"b");c.Emit(0xb4,0x3f,0x65);c.If(7,"no");c.Emit(0xb6,0x3f,0x63);c.If(7,"no");}
  internal static byte[] Build(int p,int orientation,int scratch){return BuildCore(p,orientation,scratch,false);}
  internal static byte[] BuildCompact(int p,int orientation,int scratch){return BuildCore(p,orientation,scratch,true);}
  static byte[] BuildCore(int p,int orientation,int scratch,bool compact){Bin.Require(p>=0&&p+(compact?1:Size)<=65536&&orientation>=0&&orientation<65536&&scratch>=0&&scratch+ScratchBytes<=65536&&(scratch&1)==0,"Invalid contact segment code/scratch.");var c=new AutomapSectorPolygonCode.Code(p,p);Store(c,scratch,11);c.Word(1,65521);c.Emit(0xbd,0x3f,0x61);c.If(13,"no");c.Word(1,1);c.Emit(0xbd,0x71);c.If(8,"no");Store(c,scratch+2,13);
   Orientation(c,scratch,orientation,new[]{0,1,2,3,4,5},"first");Store(c,scratch+4,0);Orientation(c,scratch,orientation,new[]{0,1,2,3,6,7},"second");Pair(c,scratch,"ab");
   Orientation(c,scratch,orientation,new[]{4,5,6,7,0,1},"third");Store(c,scratch+4,0);Orientation(c,scratch,orientation,new[]{4,5,6,7,2,3},"fourth");Pair(c,scratch,"cd");
   Read(c,scratch+2,13);Bounds(c,0,"x");Bounds(c,1,"y");c.Word(0,1);c.Jump("return");c.Mark("no");c.Word(0,0);c.Mark("return");c.Emit(0x22,0xb0);Read(c,scratch,11);c.Emit(0x20,0xb2,0x9b,1);
   Func<int,int> map;var b=c.FinishCompacted(out map);int used=b.Length;Bin.Require(p+used<=65536&&used<=Size,"Contact segment code exceeds reservation ("+used+").");if(!compact){Array.Resize(ref b,Size);for(int i=used;i<Size;i++)b[i]=1;}return b;
  }
 }
}
