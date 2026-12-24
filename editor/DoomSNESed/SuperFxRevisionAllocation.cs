using System;
using System.Linq;
using System.Text;
namespace DoomSNESed {
 // Owned normal-renderer producer in a native GSU ROM bank. Rebase regenerates code and caller;
 // the shared setting also selects ordering in the owned high-detail renderer.
 public sealed class SuperFxRevisionAllocation {
  public const int Kind=34,Hook=0x449a,Prefix=32,Size=576;
  static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTGSU01");
  public static readonly byte[] NativeHook={0xf0,4,0xc6,0xa8,0,0x3d,0x98,1};
  public int Address{get;private set;}public bool Legacy{get;private set;}
  static void Range(int address){Bin.Require(address>=0&&address<=0x200000-Size&&(address&65535)<=65536-Size,"GSU revision code must fit one native GSU ROM bank.");}
  public static byte[] Encode(int address,bool legacy){
   Range(address);int codeAddress=address+16+Prefix;
   byte[] code=RendererObjectProducerCode.Build(codeAddress&65535,EngineRamLayout.Retail,false,0xc818,0);
   if(legacy)code=SuperFxRevisionCode.LegacyObjectList(code,codeAddress&65535,0x47e4-RendererObjectProducerCode.RetailHook);
   byte[] data=new byte[Size-16];Buffer.BlockCopy(Tag,0,data,0,Tag.Length);
   Bin.W16(data,8,1);Bin.W16(data,10,legacy?1:0);Bin.W16(data,12,codeAddress);Bin.W16(data,14,code.Length);
   Bin.W16(data,16,Hook);Bin.W16(data,18,address);
   Buffer.BlockCopy(code,0,data,Prefix,code.Length);for(int i=Prefix+code.Length;i<data.Length;i++)data[i]=1;
   return EngineStorage.Wrap(data,Kind,address>>16);
  }
  public static byte[] Bridge(int address){Range(address);int pc=(address+16+Prefix+RendererObjectProducerCode.Entry)&65535;
   return new byte[]{0xf0,(byte)pc,(byte)(pc>>8),0xa8,(byte)(0x40+(address>>16)),0x3d,0x98,1};
  }
  public static SuperFxRevisionAllocation ReadPayload(byte[] bytes,int address){
   Range(address);Bin.Require(bytes!=null&&address+Size<=bytes.Length,"GSU revision allocation outside ROM.");
   int flags=Bin.U16(bytes,address+16+10);Bin.Require(flags<=1,"Unknown GSU revision flags.");
   Bin.Require(Bin.Matches(bytes,address,Encode(address,flags!=0)),"GSU revision metadata or executable differs.");
   return new SuperFxRevisionAllocation{Address=address,Legacy=flags!=0};
  }
  public static SuperFxRevisionAllocation Read(byte[] bytes,int address){var owned=ReadPayload(bytes,address);
   Bin.Require(Bin.Matches(bytes,Hook,Bridge(address)),"GSU revision caller differs.");return owned;
  }
  public static SuperFxRevisionAllocation Find(byte[] bytes){
   if(bytes==null||bytes.Length<0x200000||bytes[Hook]!=0xf0||bytes[Hook+3]!=0xa8||bytes[Hook+4]<0x40||bytes[Hook+4]>0x5f)return null;
   int address=(bytes[Hook+4]-0x40)*65536+Bin.U16(bytes,Hook+1)-16-Prefix-RendererObjectProducerCode.Entry;
   if(address<0||address+Size>0x200000)return null;
   bool tagged=Bin.Matches(bytes,address+16,Tag),header=Bin.Matches(bytes,address,Encoding.ASCII.GetBytes("DSTENG01"))&&Bin.U16(bytes,address+8)==Kind;
   if(!tagged&&!header)return null;
   return Read(bytes,address);
  }
  public static void VerifyContext(byte[] bytes){
   byte[] normalized=(byte[])bytes.Clone();var owned=Find(bytes);
   if(owned!=null)Buffer.BlockCopy(NativeHook,0,normalized,Hook,NativeHook.Length);
   RendererSegmentTexturePositionsCode.VerifyRetail(normalized);RendererObjectProducerCode.VerifyRetail(normalized);
  }
  internal static byte[] NormalizeCaller(byte[] bytes){
   if(Find(bytes)==null)return bytes;var normalized=(byte[])bytes.Clone();
   Buffer.BlockCopy(NativeHook,0,normalized,Hook,NativeHook.Length);return normalized;
  }
  public EngineBlob Blob(){return new EngineBlob{InitialAddress=Address,RequiredBank=-1,Kind=Kind,Data=Encode(Address,Legacy),Pointers=new[]{Hook+1}};}
  internal static int Rebase(EngineBlob blob,Rom source,byte[] target,int address){
   byte[] data=Encode(address,Bin.U16(blob.Data,16+10)!=0);
   Buffer.BlockCopy(data,0,blob.Data,0,data.Length);Buffer.BlockCopy(data,0,target,address,data.Length);
   byte[] bridge=Bridge(address);int changed=0;
   for(int i=0;i<bridge.Length;i++){if(source.Bytes[Hook+i]!=bridge[i])changed++;target[Hook+i]=bridge[i];}return changed;
  }
  public static SuperFxRevisionAllocation InstallPrototype(byte[] bytes,int address,bool legacy){
   Bin.Require(Find(bytes)==null,"GSU revision code is already installed.");VerifyContext(bytes);
   Range(address);Bin.Require(address+Size<=bytes.Length&&Enumerable.Range(address,Size).All(i=>bytes[i]==255),"GSU revision destination is not explicitly free.");
   var staged=(byte[])bytes.Clone();byte[] data=Encode(address,legacy),bridge=Bridge(address);
   Buffer.BlockCopy(data,0,staged,address,data.Length);Buffer.BlockCopy(bridge,0,staged,Hook,bridge.Length);
   var result=Read(staged,address);Buffer.BlockCopy(staged,0,bytes,0,bytes.Length);return result;
  }
  public static SuperFxRevisionAllocation RelocatePrototype(byte[] bytes,int destination){
   var owned=Find(bytes);Bin.Require(owned!=null,"No GSU revision allocation.");VerifyContext(bytes);
   if(destination==owned.Address)return owned;Range(destination);
   Bin.Require(destination+Size<=owned.Address||destination>=owned.Address+Size,"GSU revision allocations overlap.");
   Bin.Require(destination+Size<=bytes.Length&&Enumerable.Range(destination,Size).All(i=>bytes[i]==255),"GSU revision relocation destination is occupied.");
   var staged=(byte[])bytes.Clone();byte[] data=Encode(destination,owned.Legacy),bridge=Bridge(destination);
   Buffer.BlockCopy(data,0,staged,destination,data.Length);Buffer.BlockCopy(bridge,0,staged,Hook,bridge.Length);
   for(int i=0;i<Size;i++)staged[owned.Address+i]=255;
   var result=Read(staged,destination);Buffer.BlockCopy(staged,0,bytes,0,bytes.Length);return result;
  }
  public static SuperFxRevisionAllocation UpdatePrototype(byte[] bytes,bool legacy){
   var owned=Find(bytes);Bin.Require(owned!=null,"No GSU revision allocation.");VerifyContext(bytes);
   var staged=(byte[])bytes.Clone();byte[] data=Encode(owned.Address,legacy);
   Buffer.BlockCopy(data,0,staged,owned.Address,data.Length);
   var result=Read(staged,owned.Address);Buffer.BlockCopy(staged,0,bytes,0,bytes.Length);return result;
  }
  public static void RemovePrototype(byte[] bytes){
   var owned=Find(bytes);Bin.Require(owned!=null,"No GSU revision allocation.");VerifyContext(bytes);
   var staged=(byte[])bytes.Clone();Buffer.BlockCopy(NativeHook,0,staged,Hook,NativeHook.Length);
   for(int i=0;i<Size;i++)staged[owned.Address+i]=255;
   VerifyContext(staged);Bin.Require(Find(staged)==null,"GSU revision caller was not restored.");
   Buffer.BlockCopy(staged,0,bytes,0,bytes.Length);
  }
 }
}
