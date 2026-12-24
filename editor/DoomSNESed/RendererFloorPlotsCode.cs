using System;
namespace DoomSNESed {
 // rltracef2.a: native dithered floor-span builder. Profile remains unregistered.
 public static class RendererFloorPlotsCode {
  public const int RetailHook=0x4f77,RetailPC=0xcf77,Entry=15;
  static readonly byte[] native=Convert.FromBase64String("AWA9Oj6qi/CB0KgAPZgB+Iyd/lCdPaqCAqBWKFA9oHhoCd0+qHy4GT5UGEhJEp4pPlS6OcAcYtyyUj5UKVC5XFyh/7EwSROeFsCzXrYRY9GyPTDhCPrQ2dnSsxVethdeSdAIBODwkJARwJ6xP2MHBbY/YAYMsx1m7SET07MVBQResR1msxRgCRgBCwkB4+WyPTUF8+Q9RZT/X9Cz09UF59QtvQkYAQsJAdbXsj03BfPtPUeU/1/QtubnBefd7Akd0knQCQvZ4BbAE54FjdnS2ewJCtlJ0An24P++zxM9qHy4Plq6MP+QzxFNIVCyYD062tqxOtrauAM/WDram9o=");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,RendererWorkspaceLayout workspace,EngineRamLayout symbols,int nextPC,int nextBank){
   Bin.Require(workspace!=null&&symbols!=null&&pc>=0&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid floor plot graph layout.");int delta=workspace.HighDetail?1:0;Bin.Require(pc+native.Length+delta<=65536,"Floor plot graph crosses code bank.");var code=new byte[native.Length+delta];int stride=0x4f90-RetailHook;
   Buffer.BlockCopy(native,0,code,0,stride);code[stride]=(byte)(delta==0?0xa0:0xf0);if(delta==0)code[stride+1]=(byte)workspace.FloorRecordBytes;else Bin.W16(code,stride+1,workspace.FloorRecordBytes);Buffer.BlockCopy(native,stride+2,code,stride+2+delta,native.Length-stride-2);
   Func<int,int> moved=old=>old+(old>=stride+2?delta:0);
   for(int p=0;p<native.Length;){int op=native[p],size=Length(op),at=moved(p);Bin.Require(p+size<=native.Length,"Partial floor plot instruction.");if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=0&&target<native.Length,"Floor plot branch escapes graph.");int d=moved(target)-at-2;Bin.Require(d>=-128&&d<=127,"Floor plot branch exceeds range.");code[at+1]=(byte)d;}else if(op==0xff){int target=Bin.U16(native,p+1)-RetailPC;Bin.Require(target>=0&&target<native.Length,"Unknown floor plot jump.");Bin.W16(code,at+1,pc+moved(target));}p+=size;}
   Action<int,bool,int,string> bind=(raw,store,reg,name)=>symbols.RemapWordInstruction(code,moved(raw-RetailHook),EngineRamLayout.Retail,store,reg,name);
   bind(0x4f7b,true,10,"TRFloorPlotPtr");bind(0x4f8c,false,10,"TRObjPlotPtr");bind(0x4f94,false,0,"TRFloorsEnd");bind(0x4f9a,true,8,"TRFloorsPtr0");bind(0x5054,false,8,"TRFloorsPtr0");
   Bin.Require(Bin.Matches(code,Entry,new byte[]{0xf8,0x8c,0x9d,0xfe,0x50,0x9d}),"Unmapped floor plot workspace initialization.");Bin.W16(code,Entry+1,workspace.Floors-workspace.FloorRecordBytes);Bin.W16(code,Entry+4,workspace.FloorStart);
   Bin.Require(Bin.Matches(code,7,new byte[]{0xf0,0x81,0xd0,0xa8,0,0x3d,0x98,1}),"Unmapped floor plot continuation.");Bin.W16(code,8,nextPC);code[11]=(byte)nextBank;return code;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(RetailPC,RendererWorkspaceLayout.Retail,EngineRamLayout.Retail,0xd081,0)),"Unmapped complete floor plot graph.");}
 }
}
