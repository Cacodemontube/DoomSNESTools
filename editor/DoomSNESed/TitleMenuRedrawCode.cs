using System.Text;
namespace DoomSNESed {
 // Development title-only VRAM writer. Entry/return A/X16, caller A/X/Y/P
 // preserved. Dirty menu state waits for normal title NMI before VRAM writes.
 // Hardware uses long bank00 addresses even when DBR is the7E WRAM mirror.
 public static class TitleMenuRedrawCode {
  public const int Size=1536;
  static void Hardware(TitleMenuInputCode.Code c,int port){c.Emit(0x8f,(byte)port,(byte)(port>>8),0);}
  static void Position(TitleMenuInputCode.Code c,int row,int column){c.Word(0xa9,0x7000+row*32+column);Hardware(c,0x2116);}
  static void Text(TitleMenuInputCode.Code c,string text){foreach(byte ch in Encoding.ASCII.GetBytes(text)){c.Word(0xa9,0x3c00|ch);Hardware(c,0x2118);}}
  public static byte[] Build(int address,bool highContrast=false,int visibility=0){
   Bin.Require(address>=0&&address+Size<=65536,"Title redraw exceeds code bank.");int[] actions=TitleMenuInputCode.Actions(visibility);var c=new TitleMenuInputCode.Code(address);c.Emit(0x08,0x48,0xda,0x5a,0xa5,0x86);c.Word(0x89,0x4000);c.If(0xf0,"done");c.Emit(0xcb,0xe2,0x20,0xa9,0x80);Hardware(c,0x2115);c.Emit(0xc2,0x20);
   if(highContrast)for(int i=0;i<2;i++){c.Emit(0xe2,0x20,0xa9,(byte)(i==0?119:123));Hardware(c,0x2121);c.Emit(0xc2,0x20,0xa5,0x86);c.Word(0x89,0x8000);c.If(0xf0,"originalColor"+i);c.Word(0xa9,i==0?0:0x7fff);c.Jump("color"+i);c.Mark("originalColor"+i);c.Emit(0xa5,(byte)(0x82+i*2));c.Mark("color"+i);c.Emit(0xe2,0x20);Hardware(c,0x2122);c.Emit(0xeb);Hardware(c,0x2122);c.Emit(0xc2,0x20);}
   foreach(int row in new[]{10,12,14,16}){Position(c,row,8);for(int i=0;i<16;i++){c.Word(0xa9,0x2020);Hardware(c,0x2118);}}
   c.Emit(0xa5,0x86);c.Word(0x29,0xbfff);c.Emit(0x85,0x86);c.Word(0x89,0x8000);c.If(0xf0,"done");Position(c,10,13);Text(c,"PAUSED");
   for(int row=0;row<actions.Length;row++){
    Position(c,12+row*2,10);c.Emit(0xa5,0x86);c.Word(0x29,3);c.Word(0xc9,row);c.If(0xf0,"selected"+row);c.Word(0xa9,0x3c20);c.Jump("marker"+row);c.Mark("selected"+row);c.Word(0xa9,0x3c3e);c.Mark("marker"+row);Hardware(c,0x2118);Text(c,actions[row]==1?" NEW GAME":actions[row]==2?" MUSIC ":" SOUNDS ");
    if(row!=0){c.Word(0xad,actions[row]==2?TitleMenuActionCode.Music:TitleMenuActionCode.Sounds);c.If(0xf0,"off"+row);Text(c,"ON ");c.Jump("next"+row);c.Mark("off"+row);Text(c,"OFF");c.Mark("next"+row);}
   }
   c.Mark("done");c.Emit(0x7a,0xfa,0x68,0x28,0x60);c.Finish();Bin.Require(c.Bytes.Count<=Size,"Title redraw exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(0xea);return c.Bytes.ToArray();
  }
 }
}

