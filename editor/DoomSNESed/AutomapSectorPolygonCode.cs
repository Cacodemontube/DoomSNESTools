using System.Collections.Generic;
namespace DoomSNESed {
 // Development convex screen-space polygon rasterizer, not installed yet.
 // R0=color,R13=RAM vertex pointer,R14=count(3..32),R11=return.
 // Vertex records contain signed16-bit X/Y. Scratch is12 disjoint RAM bytes;
 // caller guarantees a contiguous vertex table and native8bpp bitmap setup.
  // All registers/flags/cache window are scratch except restored R11;
  // program/ROM/RAM banks and POR remain.
 // Uses half-open Y edges and X spans. Shared edges must use identical vertices.
 public static class AutomapSectorPolygonCode {
  public const int Edge=1024,Span=Edge+AutomapSectorEdgeCode.Size,Size=Span+AutomapSectorSpanCode.Size;
  internal sealed class Code {
   public readonly List<byte> Bytes=new List<byte>();readonly Dictionary<string,int> labels=new Dictionary<string,int>();readonly List<KeyValuePair<int,string>> fixups=new List<KeyValuePair<int,string>>();readonly int address;
   sealed class Branch {public int Start,Count,Condition;public string Name;} readonly List<Branch> branches=new List<Branch>();
   public readonly int FixedContext;
   public Code(int address,int fixedContext=-1){this.address=address;FixedContext=fixedContext;}public void Emit(params byte[] bytes){Bytes.AddRange(bytes);}public void Word(int r,int value){Emit((byte)(0xf0+r),(byte)value,(byte)(value>>8));}
   public void Mark(string name){labels.Add(name,Bytes.Count);}void Address(int r,string name){int at=Bytes.Count;Word(r,0);fixups.Add(new KeyValuePair<int,string>(at+1,name));}
   // Fixed-workspace live code can branch directly to a nearby backward label.
   // The dynamic/legacy generators keep their established byte representation.
   bool Near(int condition,string name){int target;if(FixedContext<0||!labels.TryGetValue(name,out target))return false;int delta=target-(Bytes.Count+2);if(delta< -128||delta>127)return false;branches.Add(new Branch{Start=Bytes.Count,Count=3,Condition=condition,Name=name});Emit((byte)condition,(byte)delta,1);return true;}
   public void Jump(string name){if(Near(5,name))return;branches.Add(new Branch{Start=Bytes.Count,Count=4,Condition=5,Name=name});Address(15,name);Emit(1);}public void If(int condition,string name){if(Near(condition,name))return;branches.Add(new Branch{Start=Bytes.Count,Count=7,Condition=condition,Name=name});Emit((byte)(condition^1),5,1);Address(15,name);Emit(1);}
   public void Call(string name,string continuation){Address(11,continuation);Jump(name);Mark(continuation);}
   public void WordLabel(int register,string name){Address(register,name);}
   // Opt-in final branch relaxation. Legacy Finish() output remains unchanged.
   internal byte[] FinishCompacted(out System.Func<int,int> position,int minimum=0,Dictionary<string,int> fixedLabels=null){
    Finish();var compact=new HashSet<Branch>();System.Func<int,int> map=old=>{int value=old;foreach(var b in branches)if(compact.Contains(b)&&b.Count>3&&b.Start+b.Count<=old)value-=b.Count-3;return value;};
    bool changed;do{changed=false;foreach(var b in branches){if(b.Start<minimum||b.Count==3||compact.Contains(b)||fixedLabels!=null&&fixedLabels.ContainsKey(b.Name))continue;int target=map(labels[b.Name]),start=map(b.Start);if(labels[b.Name]>=b.Start+b.Count)target-=b.Count-3;int delta=target-start-2;if(delta>=-128&&delta<=127){compact.Add(b);changed=true;}}}while(changed);
    var result=new List<byte>();for(int i=0;i<Bytes.Count;){Branch selected=null;foreach(var b in branches)if(b.Start==i&&(b.Count==3||compact.Contains(b))){selected=b;break;}if(selected==null){result.Add(Bytes[i++]);continue;}int delta=map(labels[selected.Name])-map(selected.Start)-2;Bin.Require(delta>=-128&&delta<=127,"Relaxed branch exceeds range.");result.Add((byte)selected.Condition);result.Add((byte)delta);result.Add(1);i+=selected.Count;}
    var output=result.ToArray();foreach(var f in fixups){bool removed=false;foreach(var b in compact)if(f.Key>=b.Start&&f.Key<b.Start+b.Count){removed=true;break;}if(!removed){int pinned;Bin.W16(output,map(f.Key),address+(fixedLabels!=null&&fixedLabels.TryGetValue(f.Value,out pinned)?pinned:map(labels[f.Value])));}}position=map;return output;
   }
   public void Finish(){foreach(var fixup in fixups){int value=address+labels[fixup.Value];Bytes[fixup.Key]=(byte)value;Bytes[fixup.Key+1]=(byte)(value>>8);}}
  }
  public static byte[] Build(int address,int scratch){
   Bin.Require(address>=0&&address+Size<=65536&&scratch>=0&&scratch+12<=65536,"Sector polygon helper/scratch exceeds one bank.");var c=new Code(address);
   c.Word(1,scratch+2);c.Emit(0xb0,0x31);c.Word(1,scratch);c.Emit(0xbb,0x31);
   c.Word(4,3);c.Emit(0xbe,0x3f,0x64);c.If(12,"return");c.Word(4,33);c.Emit(0xbe,0x3f,0x64);c.If(13,"return");
   c.Emit(0x21,0xbd,0x22,0xbe);c.Word(7,32767);c.Word(8,32768);c.Word(9,32767);c.Word(10,32768);
   c.Mark("bounds");c.Emit(0x41,0x3f,0x69);c.If(6,"notMinX");c.Emit(0x29,0xb0);c.Mark("notMinX");c.Emit(0xb0,0x3f,0x6a);c.If(7,"notMaxX");c.Emit(0x2a,0xb0);c.Mark("notMaxX");
   c.Emit(0xd1,0xd1,0x41,0x3f,0x67);c.If(6,"notMinY");c.Emit(0x27,0xb0);c.Mark("notMinY");c.Emit(0xb0,0x3f,0x68);c.If(7,"notMaxY");c.Emit(0x28,0xb0);c.Mark("notMaxY");c.Emit(0xd1,0xd1,0xe2);c.If(8,"bounds");
   c.Word(4,0);c.Emit(0xba,0x3f,0x64);c.If(7,"return");c.If(9,"return");c.Word(4,72);c.Emit(0xb9,0x3f,0x64);c.If(6,"return");
   c.Word(4,0);c.Emit(0xb8,0x3f,0x64);c.If(7,"return");c.If(9,"return");c.Word(4,144);c.Emit(0xb7,0x3f,0x64);c.If(6,"return");
   c.Emit(0x2c,0xb7);c.If(10,"startY");c.Word(12,0);c.Mark("startY");c.Emit(0xb8,0x3f,0x64);c.If(7,"endY");c.Emit(0x28,0xb4);c.Mark("endY");c.Word(1,scratch+10);c.Emit(0xb8,0x31);
   c.Mark("row");c.Word(1,scratch+4);c.Word(0,32767);c.Emit(0x31,0xd1,0xd1);c.Word(0,32768);c.Emit(0x31,0x21,0xbd,0x22,0xbe);
   c.Mark("edge");c.Emit(0x17,0x41,0xd1,0xd1,0x41,0xd1,0xd1);c.Word(4,1);c.Emit(0xb2,0x3f,0x64);c.If(8,"nextVertex");c.Emit(0x21,0xbd);c.Mark("nextVertex");c.Emit(0x18,0x41,0xd1,0xd1,0x15,0x41,0xe1,0xe1);c.Word(4,scratch+8);c.Emit(0xb1,0x34);
   c.Emit(0xb0,0x3f,0x65);c.If(9,"nextEdge");c.If(7,"sorted");c.Emit(0x29,0xb0,0x20,0xb5,0x25,0xb9,0x29,0xb7,0x27,0xb8,0x28,0xb9);
   c.Mark("sorted");c.Emit(0xbc,0x3f,0x60);c.If(7,"nextEdge");c.Emit(0xbc,0x3f,0x65);c.If(6,"nextEdge");c.Emit(0xbc,0x14,0x60,0x25,0x60,0xa3,0,0xb8,0x3f,0x67);c.If(6,"positive");c.Emit(0xa3,1,0xb7,0x18,0x68);c.Jump("intersect");c.Mark("positive");c.Emit(0x28,0x67);
   c.Mark("intersect");c.Call("edgeCode","edgeReturn");
   c.Word(1,scratch+4);c.Emit(0x41,0xb9,0x3f,0x60);c.If(6,"keepMin");c.Emit(0xb9,0x31);c.Mark("keepMin");c.Word(1,scratch+6);c.Emit(0x41,0xb9,0x3f,0x60);c.If(7,"keepMax");c.Emit(0xb9,0x31);c.Mark("keepMax");
   c.Mark("nextEdge");c.Word(1,scratch+8);c.Emit(0x11,0x41,0xe2);c.If(8,"edge");
   c.Word(4,scratch+4);c.Emit(0x11,0x44);c.Word(4,scratch+6);c.Emit(0x13,0x44);c.Word(4,scratch+2);c.Emit(0x10,0x44,0x22,0xbc);c.Call("spanCode","spanReturn");
   c.Emit(0xdc);c.Word(4,scratch+10);c.Emit(0x14,0x44,0xbc,0x3f,0x64);c.If(7,"row");
   c.Mark("return");c.Word(4,scratch);c.Emit(0x1b,0x44,0x9b,1);
   Bin.Require(c.Bytes.Count<=Edge,"Sector polygon entry exceeds edge offset.");while(c.Bytes.Count<Edge)c.Emit(1);c.Mark("edgeCode");c.Emit(AutomapSectorEdgeCode.Build(address+Edge,true));c.Mark("spanCode");c.Emit(AutomapSectorSpanCode.Build(true));c.Finish();return c.Bytes.ToArray();
  }
 }
}

