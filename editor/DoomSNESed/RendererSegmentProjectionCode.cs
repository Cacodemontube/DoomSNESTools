using System;
namespace DoomSNESed {
 // rlsegs3.a: facing/near-plane clipping, perspective and valid-area filtering.
 // Unregistered prototype. Physical outputs require matching visible/depth stages.
 public static class RendererSegmentProjectionCode {
  public const int RetailHook=0x3d91,RetailPC=0xbd91,Entry=13,Size=531;
  static readonly byte[] native=Convert.FromBase64String("PaFjYDHwvb+oAD2YAfDCAD6gY6UAo2w+oGKgWT/fAj2rYuULCAE9oGO7kLswSz6gYiuwCcsrPmqlACs+XksgsAn5K+AJ2bs+UhFAHEHR0RdB0NARQB1B0dEZQbwRPlS5FmchPZ8kEicQvRZsPZ8iZCE9YAoFYDv/y70gvApkAaA0P9+9EGwRUPAAgB5R4eHv3hI97yxP3LkWZyYaCgMmT9YsPZ8kVCwEJAMiFrQSPZ8kGLw9nyhYIgS0HFIgP1AhwAkSKMC8EZ4hTSjBLMBNHMwoWCwEILoKAyxP3CdcrAAFZiC9CmYBoDQ/37wQbRFQ8ACAHlHh4e/eEj3vLU/duRZnJhgKAyZP1i09nyRULQQkAyIWtBI9nyQavT2fKloiBLQdUiA/UCHACRIqwL0RniFNKsEtwE0dzSpaLQQguAoDLU/dKW2tAKBZP9+gBLwYUL0aUPYAQLifWBFQIVDwVYYeUScW7949796fFwS3wJXAlRHvIT2fJ1Q9USdTP1C3FFcECSe3CmTQCBHg8ADgZwcfJ5YnlihYKAUWWJYnlyhY0Aj44JYnlygFBlgDYwY9YPYAQLqfWhFQIVDwVYYeUSkW7949796fGQS5wJXAlRHvIT2fKVQ9USlTP1ALDbkUWQQJDrv5/38FCLsgYDv/zL0rET5WtzHR0ScU1CSWKQO5MblkB+bR0bgx0dHVujH/zL0r");
  public static byte[] Build(int pc,EngineRamLayout symbols,bool physical,int nextPC,int nextBank){
   Bin.Require(symbols!=null&&pc>=0&&pc+Size<=65536&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid segment projection layout.");Bin.Require(!physical||symbols.Kind==EngineRamLayoutKind.HighDetailPrototype,"Physical projection requires high-detail layout.");Bin.Require(native.Length==Size,"Invalid segment projection template.");var b=(byte[])native.Clone();
   int[] refs={0x3d91,0x3da1,0x3da8,0x3db0,0x3db7,0x3dbf};string[] names={"SLAreaPtrV","SLAreaPtrV","SLAreaPtrP","SLAreaPtrP","SLAreaPtrV","SLAreaPtrP"};for(int i=0;i<refs.Length;i++){int at=refs[i]-RetailHook;symbols.RemapWordInstruction(b,at,EngineRamLayout.Retail,native[at]==0x3e,native[at+1]&15,names[i]);}
   int root=0x3d9e-RetailHook;Bin.Require(b[root]==0xf0&&Bin.U16(b,root+1)==EngineRamLayout.Retail.Address("SLAreaPtr"),"Unmapped projection root address.");Bin.W16(b,root+1,symbols.Address("SLAreaPtr"));
   foreach(int address in new[]{0x3e08,0x3f7f,0x3fa0}){int at=address-RetailHook;Bin.Require(b[at]==0xff,"Unmapped projection jump.");int target=Bin.U16(b,at+1)-RetailPC;Bin.Require(target>=Entry&&target<Size,"Projection jump escapes graph.");Bin.W16(b,at+1,pc+target);}
   if(physical){b[0x3f8c-RetailHook]=1;b[0x3f8e-RetailHook]=0xb4;b[0x3f90-RetailHook]=0xb9;}
   Bin.W16(b,0x3d97-RetailHook,nextPC);b[0x3d9a-RetailHook]=(byte)nextBank;return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(PwadProjection.Matches(rom,RetailHook,native)&&PwadProjection.Matches(rom,RetailHook,Build(RetailPC,EngineRamLayout.Retail,false,0xbfbd,0)),"Unmapped segment projection graph.");}
 }
}