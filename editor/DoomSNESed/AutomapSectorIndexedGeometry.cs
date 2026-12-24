using System;using System.Collections.Generic;using System.IO;
namespace DoomSNESed {
 // Candidate for the indexed driver only. The installed literal format is
 // unchanged until ownership, workspace lifetime and runtime routing are ready.
 internal sealed class AutomapSectorIndexedGeometry {
  internal const string TooLarge="Indexed automap geometry does not fit one native bank allocation.";
  internal int Slot,OriginalBytes,References,LiteralCorners;internal byte[] Data;
  static int Key(int x,int y){return (x&65535)|((y&65535)<<16);}
  internal static AutomapSectorIndexedGeometry Build(byte[] bytes,int slot){
   var literal=AutomapSectorGeometry.Build(bytes,slot);int table=Rom.TableBank;
   int pointer=table+0x32a8+slot*4,bank=ExpandedLevelSpace.Bank(bytes[pointer+2]);
   int count=Bin.U16(bytes,table+0x33b6+slot*2),start=bank|((Bin.U16(bytes,table+0x3380+slot*2)+Rom.VertexRam)&65535);
   Bin.Require(count>0&&count<=1056&&start>=0&&start<=bytes.Length-count*4&&(start&65535)+count*4<=65536,"Indexed automap vertex table exceeds its native bank.");
   var vertices=new Dictionary<int,int>();for(int i=0;i<count;i++){int key=Key(Bin.S16(bytes,start+i*4),Bin.S16(bytes,start+i*4+2));if(!vertices.ContainsKey(key))vertices.Add(key,i);}
   var result=new AutomapSectorIndexedGeometry{Slot=slot,OriginalBytes=literal.Data.Length};
   using(var input=new BinaryReader(new MemoryStream(literal.Data)))using(var stream=new MemoryStream())using(var output=new BinaryWriter(stream)){
    while(true){int n=input.ReadByte();output.Write((byte)n);if(n==0)break;output.Write(input.ReadByte());for(int i=0;i<n;i++){short x=input.ReadInt16(),y=input.ReadInt16();int index;if(vertices.TryGetValue(Key(x,y),out index)){output.Write((ushort)index);result.References++;}else{output.Write((ushort)65535);output.Write(x);output.Write(y);result.LiteralCorners++;}}}
    Bin.Require(input.BaseStream.Position==input.BaseStream.Length,"Literal automap geometry has trailing data.");output.Flush();Bin.Require(stream.Length<=65519,TooLarge);result.Data=stream.ToArray();
   }return result;
  }
 }
}
