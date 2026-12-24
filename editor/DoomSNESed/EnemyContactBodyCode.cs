using System;
namespace DoomSNESed {
 // Read-only physical contact test for the movement-contact router.
 // R12=enemy, R13=player; R7/R8=enemy diameter/height,
 // R9/R10=player diameter/height. Dimensions are native map units.
 // R0=overlap, R1=bottom of their common vertical interval if overlapping.
 // Scratch R0..R6/flags. Preserves R7..R14 and banks; no RAM writes.
 // The router must additionally validate live objects and movement barriers.
 internal static class EnemyContactBodyCode {
  internal const int Size=512,Tolerance=1;
  static void Load(AutomapSectorPolygonCode.Code c,int obj,int offset,int result){c.Emit(0xa0,(byte)offset,(byte)(0xb0+obj),0x50,(byte)(0x10+result),0x40);}
  static void Dimension(AutomapSectorPolygonCode.Code c,int register,bool diameter){c.Word(1,diameter?2:1);c.Emit((byte)(0xb0+register),0x3f,0x61);c.If(12,"no");c.Word(1,diameter?193:129);c.Emit((byte)(0xb0+register),0x3f,0x61);c.If(13,"no");if(diameter){c.Word(1,1);c.Emit((byte)(0xb0+register),0x71);c.If(8,"no");}}
  static void Axis(AutomapSectorPolygonCode.Code c,int offset,int a,int b,string label){Load(c,12,offset,a);Load(c,13,offset,b);c.Emit((byte)(0xb0+a),0x3f,(byte)(0x60+b));c.If(6,label+"positive");c.Emit((byte)(0xb0+b),(byte)(0x10+a),(byte)(0x60+a));c.Jump(label+"ready");c.Mark(label+"positive");c.Emit((byte)(0x20+a),(byte)(0x60+b));c.Mark(label+"ready");c.Emit((byte)(0xb0+a),0x3f,0x66);c.If(13,label+"bound");c.Jump(label+"okay");c.Mark(label+"bound");c.If(8,"no");c.Mark(label+"okay");}
  internal static byte[] Build(int p,bool collision=false){return BuildCore(p,false,collision);}
  internal static byte[] BuildCompact(int p,bool collision=false){return BuildCore(p,true,collision);}
  static byte[] BuildCore(int p,bool compact,bool collision){Bin.Require(p>=0&&p+(compact?1:Size)<=65536,"Enemy contact body helper exceeds native bank.");var c=new AutomapSectorPolygonCode.Code(p,p);
   Dimension(c,7,true);Dimension(c,8,false);Dimension(c,9,true);Dimension(c,10,false);if(collision){c.Word(1,0);c.Emit(0xb5,0x3f,0x61);c.If(8,"vertical");}
   c.Emit(0xb7,0x16,0x59,0x26,0x03);c.Emit(0xd6); // radius=(diameters/2)+one integer-unit collision tolerance
   Axis(c,8,1,2,"x");Axis(c,12,2,3,"y");
   c.Emit(0xb6,0x3d,0x9f,0x23,0xb4,0x26,0xb1,0xb1,0x3d,0x9f,0x25,0xb4,0x26,0xb2,0xb2,0x3d,0x9f,0xb4,0x55);c.If(13,"no");c.Emit(0x3f,0x63);c.If(12,"vertical");c.If(8,"no");
   c.Mark("vertical");Load(c,12,14,1);Load(c,13,14,2);c.Emit(0xb1,0x3f,0x62);c.If(6,"enemyAbove");c.Emit(0xb2,0x60+1,0x3f,0x68);c.If(13,"no");c.Emit(0x21,0xb2);c.Jump("yes");
   c.Mark("enemyAbove");c.Emit(0xb1,0x62,0x3f,0x6a);c.If(13,"no");
   c.Mark("yes");c.Word(0,1);c.Emit(0x9b,1);c.Mark("no");c.Word(0,0);c.Emit(0x9b,1);
   Func<int,int> map;var b=c.FinishCompacted(out map);int used=b.Length;Bin.Require(p+used<=65536&&used<=Size,"Enemy contact body helper exceeds reservation ("+used+").");if(!compact){Array.Resize(ref b,Size);for(int i=used;i<Size;i++)b[i]=1;}return b;
  }
 }
}
