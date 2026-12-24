using System;using System.Linq;using System.Text;using System.Collections.Generic;
namespace DoomSNESed {
 // Compiler-only data owner. No absolute executable/predecessor addresses.
 // It survives snapshots and relocation until the final loader graph exists.
 public static class NativeDemoReservation {
  public const int Kind=61,Prefix=32;static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTDMP01"),Header=Encoding.ASCII.GetBytes("DSTENG01");
  internal static bool IsList(byte[] bytes,int address){return Bin.U16(bytes,address+24)==2;}
  static byte[] ListHeader(NativeDemoProject project,bool mouse){
   var entries=project.Entries();
   int size=NativeDemoAllocation.CodeSize(project,mouse);
   var data=Enumerable.Repeat((byte)255,size-16).ToArray();
   Array.Clear(data,0,Prefix);Tag.CopyTo(data,0);Bin.W16(data,8,2);
   Bin.W16(data,10,project.Enabled?1:0);Bin.W16(data,12,entries.Count);
   Bin.W16(data,14,mouse?1:0);Bin.W16(data,16,project.Shuffle?1:0);
   for(int i=0;i<entries.Count;i++)NativeDemoStreams.Describe(data,Prefix+i*8,entries[i]);
   return EngineStorage.Wrap(data,Kind,31);
  }
  public static byte[] Encode(NativeDemoProject project,bool mouse){project.Validate();if(project.UsesPlaylist())return ListHeader(project,mouse);var recording=project.Read();int size=NativeDemoAllocation.SizeFor(recording.Bytes.Length,mouse);var payload=Enumerable.Repeat((byte)255,size-16).ToArray();Array.Clear(payload,0,Prefix);Buffer.BlockCopy(Tag,0,payload,0,8);Bin.W16(payload,8,1);Bin.W16(payload,10,project.Enabled?1:0);Bin.W16(payload,12,recording.Bytes.Length);Bin.W16(payload,14,mouse?1:0);uint hash=NativeDemoStreams.Hash(recording.Bytes);Bin.W16(payload,16,(int)hash);Bin.W16(payload,18,(int)(hash>>16));Buffer.BlockCopy(recording.Bytes,0,payload,Prefix,recording.Bytes.Length);return EngineStorage.Wrap(payload,Kind,31);}
  public static NativeDemoProject Project(byte[] rom,int address){int[] unused;return Project(rom,address,out unused);}
  internal static NativeDemoProject Project(byte[] rom,int address,out int[] streams){
   streams=new int[0];
   Bin.Require(rom!=null&&address>=0&&address+48<=rom.Length&&Bin.Matches(rom,address,Header)&&Bin.U16(rom,address+8)==Kind&&Bin.U16(rom,address+12)==31&&Bin.U16(rom,address+14)==1&&Bin.Matches(rom,address+16,Tag),"Invalid native demo staging owner.");int p=address+16;
   if(IsList(rom,address)){
    Bin.Require(Bin.U16(rom,p+10)<=1&&Bin.U16(rom,p+14)<=1&&Bin.U16(rom,p+16)<=1,"Invalid staged demo list flags.");
    var list=NativeDemoStreams.Pending(rom,Bin.U16(rom,p+12),Bin.U16(rom,p+10)!=0,Bin.U16(rom,p+16)!=0,out streams);
    byte[] data=Encode(list,Bin.U16(rom,p+14)!=0);
    Bin.Require(address+data.Length<=rom.Length&&Bin.Matches(rom,address,data),"Staged demo directory differs.");
    NativeDemoStreams.CheckRanges(address,data.Length,streams,list);
    return list;
   }
   Bin.Require(Bin.U16(rom,p+8)==1&&Bin.U16(rom,p+10)<=1&&Bin.U16(rom,p+14)<=1,"Invalid native demo staging metadata.");int length=Bin.U16(rom,p+12);Bin.Require(length>=4&&length<=4096&&length%4==0&&p+Prefix+length<=rom.Length,"Invalid staged native demo recording length.");
   var value=new NativeDemoProject{Enabled=Bin.U16(rom,p+10)!=0,Name="Staged demo recording",Data=Bin.Slice(rom,p+Prefix,length)};byte[] expected=Encode(value,Bin.U16(rom,p+14)!=0);Bin.Require(address+expected.Length<=rom.Length&&Bin.Matches(rom,address,expected),"Native demo staging data differs.");return value;
  }
  public static EngineBlob Read(byte[] rom,int address){var project=Project(rom,address);return new EngineBlob{Kind=Kind,RequiredBank=31,InitialAddress=address,Data=Encode(project,Bin.U16(rom,address+30)!=0),Pointers=new int[0]};}
  public static IEnumerable<EngineBlob> Expanded(byte[] rom){
   int position=0x200000;while(position+48<=rom.Length){position=Array.IndexOf(rom,Header[0],position);if(position<0||position+48>rom.Length)yield break;
    if(Bin.Matches(rom,position,Header)&&Bin.U16(rom,position+8)==Kind){var owner=Read(rom,position);yield return owner;position+=owner.Data.Length;}else position++;
   }
  }
 }
}
