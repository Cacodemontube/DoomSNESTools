using System;
using System.Linq;
using System.Text;
namespace DoomSNESed {
 // Separate vectors belong to the added actor, rather than to its source species.
 // The owner address and table contents are covered by the same checksum.
 internal static class ActorMovementFormat {
  internal const int Kind=37,Prefix=32,Stride=64;
  static readonly byte[] Magic=Encoding.ASCII.GetBytes("DSTMOV01");
  internal static byte[] Build(int owner,byte[][] tables) {
   Bin.Require(owner>=0x1f0000&&owner<0x200000,"Actor movement owner is outside bank5F.");
   Bin.Require(tables!=null&&tables.Length>0&&tables.Length<=186&&tables.All(t=>t!=null&&t.Length==Stride),"Specify one64-byte movement table per added actor.");
   var payload=new byte[Prefix+tables.Length*Stride];
   Buffer.BlockCopy(Magic,0,payload,0,Magic.Length);Bin.W16(payload,8,1);Bin.W16(payload,10,tables.Length);Bin.W16(payload,12,Prefix);Bin.W16(payload,14,payload.Length);
   Bin.W16(payload,16,owner);Bin.W16(payload,18,owner>>16);
   for(int i=0;i<tables.Length;i++)Buffer.BlockCopy(tables[i],0,payload,Prefix+i*Stride,Stride);
   Seal(payload);return EngineStorage.Wrap(payload,Kind,31);
  }
  static void Seal(byte[] payload) {
   uint hash=ActorObjectTables.Hash(payload,0,20);
   // Continue the FNV stream across the reserved bytes and vectors, omitting CRC.
   for(int i=24;i<payload.Length;i++)hash=unchecked((hash^payload[i])*16777619u);
   for(int i=0;i<4;i++)payload[20+i]=(byte)(hash>>(8*i));
  }
  internal static byte[][] Read(byte[] data,int owner,int count) {
   Bin.Require(data!=null&&count>0&&count<=186&&data.Length==16+Prefix+count*Stride,"Actor movement allocation size differs.");
   Bin.Require(Bin.Matches(data,0,Encoding.ASCII.GetBytes("DSTENG01"))&&Bin.U16(data,8)==Kind&&Bin.U16(data,10)==data.Length-16&&Bin.U16(data,12)==31&&Bin.U16(data,14)==1,"Actor movement ownership header differs.");
   int p=16;Bin.Require(Bin.Matches(data,p,Magic)&&Bin.U16(data,p+8)==1&&Bin.U16(data,p+10)==count&&Bin.U16(data,p+12)==Prefix&&Bin.U16(data,p+14)==data.Length-16,"Actor movement format differs.");
   Bin.Require(owner>=0x1f0000&&owner<0x200000&&Bin.U16(data,p+16)==(owner&65535)&&Bin.U16(data,p+18)==(owner>>16),"Actor movement owner differs.");
   Bin.Require(data.Skip(p+24).Take(8).All(b=>b==0),"Actor movement reserved bytes differ.");
   var tables=Enumerable.Range(0,count).Select(i=>Bin.Slice(data,p+Prefix+i*Stride,Stride)).ToArray();
   Bin.Require(Build(owner,tables).SequenceEqual(data),"Actor movement checksum or canonical encoding differs.");return tables;
  }
 }
}
