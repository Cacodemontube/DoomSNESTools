using System;
namespace DoomSNESed {
 // rltraceo2.a object palette pass. Native player callback remains symbolic.
 // Unregistered renderer primitive; callback/profile mapping is not enabled.
 public static class RendererObjectColoursCode {
  public const int RetailHook=0x538b,Entry=8,Size=214;
  static readonly byte[] native=Convert.FromBase64String("8HjUqAA9mAH72QCgWz/fPaALUFCicHKhQD9hBwKyYBxQPa0gAttLK7AJ1RI+VKEWURlA0NAaQLlqCerbEUKxPlU9QD+F8Zv+HlHgIQoFYT2v1wGgGCFQoBBSsTDvcQkOsiA/eCUIA2UsFSUFLxc+XBhA2Bc9SKBnPUAnYAoEt6cAtwMUA1QVV7XACQQB9f8AtRZnEkra2hM9SurquWopCYM+V+0LBt2g/gUkPbKfBLMUPYZUtWC2EQMhA1E/ZQcCILU/ZwYCILcDAwOh3lE9OSk+UwXIuQ==");
  public static byte[] Build(int pc,EngineRamLayout symbols,int nextPC,int nextBank){
   Bin.Require(pc>=0&&pc+Size<=65536&&symbols!=null&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid object colour graph layout.");Bin.Require(native.Length==Size&&Bin.Matches(native,Size-3,new byte[]{5,0xc8,0xb9}),"Missing object colour branch delay slot.");var b=(byte[])native.Clone();Bin.Require(Bin.Matches(b,Entry,new byte[]{0xfb,0xd9,0,0xa0,0x5b,0x3f,0xdf}),"Unmapped object colour list initializer.");Bin.W16(b,Entry+1,symbols.Address("VObjListStart")-1);
   symbols.RemapWordInstruction(b,0x539a-RetailHook,EngineRamLayout.Retail,false,0,"RLFrame");symbols.RemapWordInstruction(b,0x53ac-RetailHook,EngineRamLayout.Retail,false,13,"InvulnerableCount");symbols.RemapWordInstruction(b,0x53da-RetailHook,EngineRamLayout.Retail,false,15,"PTTRO2SPlayer");
   int light=0x5401-RetailHook;Bin.Require(Bin.Matches(b,light,new byte[]{0xa0,0x67}),"Unmapped object light adjustment.");int address=symbols.Address("LightAdjust");Bin.Require(address>=0&&address<=127,"Object light adjustment exceeds IBT.");b[light+1]=(byte)address;
   Bin.Require(Bin.Matches(b,0,new byte[]{0xf0,0x78,0xd4,0xa8,0,0x3d,0x98,1}),"Unmapped object colour continuation.");Bin.W16(b,1,nextPC);b[4]=(byte)nextBank;return b;
  }
  internal static byte[] WithObjectDefinitions(byte[] code,int objects){
   Bin.Require(objects==ActorObjectTables.NativeObjects||objects>=0x1f0000&&objects<=0x200000-ActorObjectTables.NativeCount*5,"Object colour table exceeds its supported bank.");
   int field=0x53d0-RetailHook;Bin.Require(code!=null&&code.Length==Size&&code[Entry+3]==0xa0&&code[Entry+5]==0x3f&&code[Entry+6]==0xdf&&code[field]==0xf1,"Unmapped object colour definition lookup.");
   var result=(byte[])code.Clone();result[Entry+4]=GraphicsAssets.CpuBank(objects);Bin.W16(result,field+1,objects+1);return result;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(0xd38b,EngineRamLayout.Retail,0xd478,0)),"Unmapped object colour graph.");}
 }
}
