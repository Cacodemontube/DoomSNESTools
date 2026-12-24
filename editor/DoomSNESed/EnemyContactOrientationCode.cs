using System;
namespace DoomSNESed {
 // Exact orientation of three signed16-bit world points, including their
 // seventeen-bit differences and up to33-bit cross products. A truncated
 // sixteen-bit difference could otherwise permit contact through a wall.
 // Inputs A=(R7,R8), B=(R9,R10), C=(R12,R13). R0=-1/0/+1.
 // All registers/flags scratch except R11. No RAM writes or bank changes.
 internal static class EnemyContactOrientationCode {
  internal const int Size=768;
  static void Difference(AutomapSectorPolygonCode.Code c,int a,int b,int bit,string label){c.Emit((byte)(0xb0+b),0x3f,(byte)(0x60+a));c.If(6,label);c.Emit(0x2e,0x3e,(byte)(0xc0+bit));c.Emit((byte)(0xb0+a),(byte)(0x10+b),(byte)(0x60+b));c.Jump(label+"done");c.Mark(label);c.Emit((byte)(0x20+b),(byte)(0x60+a));c.Mark(label+"done");}
  static void Product(AutomapSectorPolygonCode.Code c,int a,int b,string label){c.Emit(0x26,(byte)(0xb0+a),1,(byte)(0xb0+b),0x3d,0x9f,0x25,0xb0,1);c.Emit((byte)(0xb0+a),(byte)(0xc0+a));c.If(10,label+"a");c.Emit(0x25,(byte)(0x50+b));c.Mark(label+"a");c.Emit((byte)(0xb0+b),(byte)(0xc0+b));c.If(10,label+"b");c.Emit(0x25,(byte)(0x50+a));c.Mark(label+"b");}
  internal static byte[] Build(int p){return BuildCore(p,false);}
  internal static byte[] BuildCompact(int p){return BuildCore(p,true);}
  static byte[] BuildCore(int p,bool compact){Bin.Require(p>=0&&p+(compact?1:Size)<=65536,"Contact orientation helper exceeds native bank.");var c=new AutomapSectorPolygonCode.Code(p,p);c.Word(14,0);
   Difference(c,7,9,1,"dx1");Difference(c,8,10,2,"dy1");Difference(c,7,12,4,"dx2");Difference(c,8,13,8,"dy2");
   Product(c,9,13,"p1");c.Emit(0x27,0xb4,1,0x28,0xb5,1);Product(c,10,12,"p2");
   c.Emit(0xb7,0xc8,0xc4,0xc5);c.If(9,"zero");c.Word(3,1);
   c.Emit(0xbe,0x73,0x21,0xb0,1,0xbe,0x03,0x03,0x03,0x73,0x3d,0xc1,0x21,0xb0,1);
   c.Emit(0xbe,0x03,0x73,0x22,0xb0,1,0xbe,0x03,0x03,0x73,0x3d,0xc2,0x22,0xb0,1);
   c.Emit(0xb1,0x3f,0x62);c.If(8,"greater");c.Emit(0xb8,0x3f,0x65);c.If(12,"less");c.If(8,"greater");c.Emit(0xb7,0x3f,0x64);c.If(12,"less");c.If(9,"zero");
   c.Mark("greater");c.Emit(0xb1,0xc1);c.If(8,"negative");c.Jump("positive");c.Mark("less");c.Emit(0xb1,0xc1);c.If(9,"negative");
   c.Mark("positive");c.Word(0,1);c.Emit(0x9b,1);c.Mark("negative");c.Word(0,65535);c.Emit(0x9b,1);c.Mark("zero");c.Word(0,0);c.Emit(0x9b,1);
   Func<int,int> map;var b=c.FinishCompacted(out map);int used=b.Length;Bin.Require(p+used<=65536&&used<=Size,"Contact orientation code exceeds reservation ("+used+").");if(!compact){Array.Resize(ref b,Size);for(int i=used;i<Size;i++)b[i]=1;}return b;
  }
 }
}
