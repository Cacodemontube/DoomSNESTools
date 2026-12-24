using System;using System.Text;
namespace DoomSNESed {
 // The older-revision instruction order fits the source-verified 25-byte
 // alignment tail. EngineStorage owns it and RomCompactor pins its address.
 public static class SuperFxCompactRevision {
  public const int Kind=35,Address=0x3fa4,Size=25,Hook=0x47d7,Branch=0x47bb;
  static readonly byte[] Native={0x3d,0xa4,0x6d,0xa1,0,0x44,0x69,6,8,0x24,0x11,0xd4,0xd4,0x14,5,0xf5,0x44};
  static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTSFXC1");
  public static byte[] Code(){return new byte[]{0x3d,0xa4,0x6d,0xa1,0,0x44,0x69,6,9,0x24,0x11,0xd4,0xd4,0x14,0x44,5,0xf4,1,0xff,0xe8,0xc7,1,0,0,0};}
  public static byte[] Entry(){
   var bytes=new byte[Native.Length];bytes[0]=1;bytes[1]=0xff;Bin.W16(bytes,2,Address+0x8000);bytes[4]=1;
   Buffer.BlockCopy(Tag,0,bytes,5,8);Bin.W16(bytes,13,Address);bytes[15]=1;
   byte hash=0;foreach(byte b in Code())hash^=b;bytes[16]=hash;return bytes;
  }
  public static bool Find(byte[] bytes){
   if(bytes==null||bytes.Length<0x200000)return false;
   if(!Bin.Matches(bytes,Hook+5,Tag)&&!Bin.Matches(bytes,Hook,new byte[]{1,0xff,0xa4,0xbf,1}))return false;
   Read(bytes);return true;
  }
  public static void Read(byte[] bytes){
   Bin.Require(bytes!=null&&bytes.Length>=0x200000&&bytes[Branch]==0x1b&&Bin.Matches(bytes,Hook,Entry())&&Bin.Matches(bytes,Address,Code()),"Compact GSU compatibility code/metadata/caller differs.");
  }
  public static void InstallPrototype(byte[] bytes){
   Bin.Require(!Find(bytes)&&SuperFxRevisionAllocation.Find(bytes)==null,"GSU compatibility already installed.");
   RendererSegmentProjectionCode.VerifyRetail(bytes);RendererObjectProducerCode.VerifyRetail(bytes);
   Bin.Require(bytes[Branch]==0x1c&&Bin.Matches(bytes,Hook,Native)&&Bin.Matches(bytes,Address,new byte[Size]),"Compact GSU alignment tail or caller is occupied.");
   var staged=(byte[])bytes.Clone();byte[] code=Code(),entry=Entry();
   Buffer.BlockCopy(code,0,staged,Address,code.Length);Buffer.BlockCopy(entry,0,staged,Hook,entry.Length);
   // The old BLT executes ALT1 in its delay slot, then entered after the
   // original ALT1 prefix. Enter our NOP instead to consume that prefix.
   staged[Branch]=0x1b;Read(staged);Buffer.BlockCopy(staged,0,bytes,0,bytes.Length);
  }
  public static void RemovePrototype(byte[] bytes){
   Read(bytes);var staged=(byte[])bytes.Clone();Buffer.BlockCopy(Native,0,staged,Hook,Native.Length);
   staged[Branch]=0x1c;Array.Clear(staged,Address,Size);
   RendererSegmentProjectionCode.VerifyRetail(staged);RendererObjectProducerCode.VerifyRetail(staged);
   Buffer.BlockCopy(staged,0,bytes,0,bytes.Length);
  }
  internal static byte[] Normalize(byte[] bytes){
   if(!Find(bytes))return bytes;var normalized=(byte[])bytes.Clone();RemovePrototype(normalized);return normalized;
  }
  public static EngineBlob Blob(byte[] bytes){Read(bytes);return new EngineBlob{InitialAddress=Address,RequiredBank=0,Kind=Kind,Data=Code(),Pointers=new[]{Hook+2}};}
 }
}
