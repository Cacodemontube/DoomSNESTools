using System.Collections.Generic;
namespace DoomSNESed {
 // Development input primitive, not installed automatically. Entry A/X16,
 // DPR0, DBR00 or7E WRAM mirror. Uses native MenuItem86,MenuJoyOld88
 // and Temp00 (word each).
 // MenuItem: bit15=open,bit14=redraw,low2=selection0..2. Return A action:
 // 0=stay,1=proceed/new game,2=toggle music,3=toggle sounds. X/Y preserved.
 // UI/driver dispatch must consume2/3, not return them to the title BNE.
 public static class TitleMenuInputCode {
  public const int Size=512,State=0x86,Previous=0x88,Joy=0x6b1;
  internal sealed class Code {
   public readonly List<byte> Bytes=new List<byte>();readonly int address;readonly Dictionary<string,int> labels=new Dictionary<string,int>();readonly List<KeyValuePair<int,string>> fix=new List<KeyValuePair<int,string>>();readonly List<KeyValuePair<int,string>> shortFix=new List<KeyValuePair<int,string>>();
   public Code(int address){this.address=address;}public void Emit(params byte[] b){Bytes.AddRange(b);}public void Word(byte op,int value){Emit(op,(byte)value,(byte)(value>>8));}public void Mark(string label){labels.Add(label,Bytes.Count);}public void Label(byte op,string label){Emit(op,0,0);fix.Add(new KeyValuePair<int,string>(Bytes.Count-2,label));}public void Jump(string label){Label(0x4c,label);}public void Call(string label){Label(0x20,label);}public void LoadX(string label){Label(0xbf,label);Emit(0x5f);}public void If(byte op,string label){Emit((byte)(op^0x20),3);Jump(label);}public void ShortIf(byte op,string label){Emit(op,0);shortFix.Add(new KeyValuePair<int,string>(Bytes.Count-1,label));}public void Finish(){foreach(var f in shortFix){int displacement=labels[f.Value]-f.Key-1;Bin.Require(displacement>=-128&&displacement<=127,"Short code branch exceeds its signed byte range.");Bytes[f.Key]=unchecked((byte)displacement);}foreach(var f in fix){int p=address+labels[f.Value];Bytes[f.Key]=(byte)p;Bytes[f.Key+1]=(byte)(p>>8);}}
  }
  internal static int[] Actions(int visibility){Bin.Require((visibility&~7)==0,"Invalid title menu visibility mask.");var actions=new List<int>{1};if((visibility&2)==0)actions.Add(2);if((visibility&4)==0)actions.Add(3);return actions.ToArray();}
  public static byte[] Build(int address,int visibility=0){
   int[] actions=Actions(visibility);
   Bin.Require(address>=0&&address+Size<=65536,"Title menu input exceeds code bank.");var c=new Code(address);
   c.Emit(0xa5,Previous);c.Word(0x49,65535);c.Word(0x2d,Joy);c.Emit(0x85,0);c.Word(0xad,Joy);c.Emit(0x85,Previous,0xa5,0);c.If(0xf0,"none");
   c.Emit(0xa5,State);c.Word(0x89,0x8000);c.If(0xd0,"open");c.Emit(0xa5,0);c.Word(0x29,0xf0ff);c.If(0xf0,"none");c.Word(0x29,0x1000);c.If(0xf0,"start");c.Word(0xa9,0xc000);c.Emit(0x85,State);c.Jump("none");
   c.Mark("open");c.Emit(0xa5,0);c.Word(0x89,0x9000);c.If(0xd0,"close");c.Word(0x89,0x0800);c.If(0xd0,"up");c.Word(0x89,0x0400);c.If(0xd0,"down");c.Word(0x89,0x0080);c.If(0xf0,"none");
   c.Emit(0xa5,State);c.Word(0x29,3);c.If(0xf0,"start");for(int i=1;i<actions.Length;i++){c.Word(0xc9,i);c.If(0xf0,"action"+i);}c.Jump("none");
   for(int i=1;i<actions.Length;i++){c.Mark("action"+i);c.Emit(0xa5,State);c.Word(0x09,0x4000);c.Emit(0x85,State);c.Word(0xa9,actions[i]);c.Emit(0x60);}
   c.Mark("up");c.Emit(0xa5,State);c.Word(0x29,3);c.If(0xf0,"last");c.Emit(0x3a);c.Jump("select");c.Mark("last");c.Word(0xa9,actions.Length-1);c.Jump("select");
   c.Mark("down");c.Emit(0xa5,State);c.Word(0x29,3);c.Emit(0x1a);c.Word(0xc9,actions.Length);c.If(0x90,"select");c.Word(0xa9,0);c.Mark("select");c.Word(0x09,0xc000);c.Emit(0x85,State);c.Jump("none");
   c.Mark("close");c.Word(0xa9,0x4000);c.Emit(0x85,State);c.Jump("none");c.Mark("start");c.Word(0xa9,1);c.Emit(0x60);c.Mark("none");c.Word(0xa9,0);c.Emit(0x60);c.Finish();Bin.Require(c.Bytes.Count<=Size,"Title menu input exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(0xea);return c.Bytes.ToArray();
  }
 }
}
