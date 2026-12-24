using System;using System.Linq;using System.Collections.Generic;using System.Text;
namespace DoomSNESed {
 // Independent ownership for the shared velocity gate. No Engine setting is
 // exposed here; the full look package will coordinate installation/removal.
 public sealed class NativeLookFreezeAllocation {
  public const int Kind=57,Prefix=16,Size=16+Prefix+NativeLookFreezeCode.Size;
  static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTLFR01"),Header=Encoding.ASCII.GetBytes("DSTENG01");
  public int Address{get;private set;}public int CodeAddress{get{return Address+16+Prefix;}}
  static void AddressRange(int address){Bin.Require(address>=0&&address<=0x200000-Size&&(address&65535)<=65536-Size&&(address+Size<=NativeLookFreezeCode.Hook||address>=NativeLookFreezeCode.Hook+8),"Native look movement ownership crosses a bank or overlaps its hook.");}
  static void Range(byte[] rom,int address){Bin.Require(rom!=null&&rom.Length>=0x200000,"Native look movement ROM is truncated.");AddressRange(address);}
  static void Copy(byte[] target,int address,byte[] bytes){Buffer.BlockCopy(bytes,0,target,address,bytes.Length);}
  public static byte[] Build(int address){AddressRange(address);var bytes=new byte[Prefix+NativeLookFreezeCode.Size];Copy(bytes,0,Tag);Bin.W16(bytes,8,1);Bin.W16(bytes,10,address);Bin.W16(bytes,12,address>>16);Copy(bytes,Prefix,NativeLookFreezeCode.Build(address+16+Prefix));return EngineStorage.Wrap(bytes,Kind,address>>16);}
  static int Self(byte[] bytes){Bin.Require(bytes!=null&&bytes.Length==Size,"Invalid native look movement ownership size.");return Bin.U16(bytes,26)|(Bin.U16(bytes,28)<<16);}
  public static NativeLookFreezeAllocation Read(byte[] rom,int address){Range(rom,address);NativeLookFreezeCode.VerifyContext(rom);Bin.Require(Bin.Matches(rom,address,Build(address))&&Bin.Matches(rom,NativeLookFreezeCode.Hook,NativeLookFreezeCode.Bridge(address+16+Prefix)),"Native look movement metadata, code or hook differs from its owned layout.");return new NativeLookFreezeAllocation{Address=address};}
  public static NativeLookFreezeAllocation Find(byte[] rom){
   int h=NativeLookFreezeCode.Hook;if(rom==null||rom.Length<0x200000||rom[h]!=0xf0||rom[h+3]!=0xa9||rom[h+4]<0x40||rom[h+4]>0x5f||rom[h+5]!=0x3d||rom[h+6]!=0x99||rom[h+7]!=1)return null;
   int address=((rom[h+4]-0x40)<<16)+Bin.U16(rom,h+1)-16-Prefix;if(address<0||address>0x200000-Size)return null;
   if(!Bin.Matches(rom,address+16,Tag)&&!(Bin.Matches(rom,address,Header)&&Bin.U16(rom,address+8)==Kind))return null;return Read(rom,address);
  }
  public EngineBlob Blob(){return new EngineBlob{InitialAddress=Address,RequiredBank=-1,Kind=Kind,Data=Build(Address),Pointers=new[]{NativeLookFreezeCode.Hook+1}};}
  static void Available(byte[] rom,int address,IEnumerable<Section> free,int previous=-1){
   Range(rom,address);var spans=(free??Enumerable.Empty<Section>()).Select(s=>new Section{Start=s.Start,Size=s.Size}).ToList();if(previous>=0)spans.Add(new Section{Start=previous,Size=Size});foreach(var s in spans)Bin.Require(s.Start>=0&&s.Size>0&&(long)s.Start+s.Size<=0x200000,"Invalid native look movement free span.");int end=address;foreach(var s in spans.OrderBy(s=>s.Start)){if(s.Start>end)break;if(s.Start+s.Size>end)end=s.Start+s.Size;if(end>=address+Size)break;}Bin.Require(end>=address+Size,"Native look movement destination is not owned or explicitly free.");
   Bin.Require(!EngineStorage.Owned(rom).Any(b=>b.InitialAddress!=previous&&address<b.InitialAddress+b.Data.Length&&address+Size>b.InitialAddress),"Native look movement destination overlaps another owned allocation.");
  }
  public static NativeLookFreezeAllocation Install(byte[] rom,int address,IEnumerable<Section> free){
   Bin.Require(Find(rom)==null,"Native look movement is already installed.");NativeLookFreezeCode.VerifyRetail(rom);Available(rom,address,free);var staged=(byte[])rom.Clone();Copy(staged,address,Build(address));Copy(staged,NativeLookFreezeCode.Hook,NativeLookFreezeCode.Bridge(address+16+Prefix));var result=Read(staged,address);Copy(rom,0,staged);return result;
  }
  public static NativeLookFreezeAllocation Relocate(byte[] rom,int destination,IEnumerable<Section> free){
   var current=Find(rom);Bin.Require(current!=null,"Missing native look movement ownership.");Available(rom,destination,free,current.Address);var staged=(byte[])rom.Clone();for(int i=0;i<Size;i++)staged[current.Address+i]=255;Copy(staged,destination,Build(destination));Copy(staged,NativeLookFreezeCode.Hook,NativeLookFreezeCode.Bridge(destination+16+Prefix));var result=Read(staged,destination);Copy(rom,0,staged);return result;
  }
  public static void Remove(byte[] rom){var current=Find(rom);Bin.Require(current!=null,"Missing native look movement ownership.");var staged=(byte[])rom.Clone();Copy(staged,NativeLookFreezeCode.Hook,NativeLookFreezeCode.Native);for(int i=0;i<Size;i++)staged[current.Address+i]=255;NativeLookFreezeCode.VerifyRetail(staged);Copy(rom,0,staged);}
  internal static int Rebase(EngineBlob blob,Rom source,byte[] target,int address){
   int self=Self(blob.Data);Bin.Require(blob.Kind==Kind&&blob.Data.SequenceEqual(Build(self)),"Native look movement relocation source is not owned.");Range(target,address);byte[] bytes=Build(address);Copy(blob.Data,0,bytes);Copy(target,address,bytes);byte[] bridge=NativeLookFreezeCode.Bridge(address+16+Prefix);int changed=0;for(int i=0;i<bridge.Length;i++)if(source.Bytes[NativeLookFreezeCode.Hook+i]!=bridge[i])changed++;Copy(target,NativeLookFreezeCode.Hook,bridge);return changed;
  }
 }
}
