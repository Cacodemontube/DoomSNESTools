using System;
namespace DoomSNESed {
 // rltracef3.a: floor/ceiling/sky colour pass, unregistered renderer primitive.
 public static class RendererFloorColoursCode {
  public const int RetailHook=0x5081,RetailPC=0xd081;
  static readonly byte[] native=Convert.FromBase64String("+4ydPax4PaMgoFk/3wUPAT2pgj2qiz2g0agAPZgBAqRWK1S7bAnpuz5aGkDg4BlA4OASQBZLthgD2Bc9SKBnPUAnYAoEt6cAtxVXJT5Y8PcAP2UGAiAV6D1IUMAYdrlqCb24AwwMKT5RYD05KT5VBe654wsF06D+BVK5PlM9QFDxAAJRFkAgsgoDAU/QPZ8DJJeeJMBNxPEAHD9hBwMBIRARUFHxV4YeUe/u4AoWtRZnPe/uPu+fBLVgP2UHAiC1P2cGAiC3AwMDod5RKT5RPTkpPlX/4NC5");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,RendererWorkspaceLayout workspace,EngineRamLayout symbols,int doneBank,int donePC=-1){
   Bin.Require(workspace!=null&&symbols!=null&&pc>=0&&doneBank>=0&&doneBank<=127,"Invalid floor colour graph layout.");int delta=workspace.HighDetail?1:0;Bin.Require(pc+native.Length+delta<=65536,"Floor colour graph crosses code bank.");var code=new byte[native.Length+delta];int stride=0x50a0-RetailHook;Bin.Require(Bin.Matches(native,stride,new byte[]{0xa4,0x56}),"Unmapped floor colour stride.");Buffer.BlockCopy(native,0,code,0,stride);code[stride]=(byte)(delta==0?0xa4:0xf4);if(delta==0)code[stride+1]=(byte)workspace.FloorRecordBytes;else Bin.W16(code,stride+1,workspace.FloorRecordBytes);Buffer.BlockCopy(native,stride+2,code,stride+2+delta,native.Length-stride-2);
   Func<int,int> moved=old=>old+(old>=stride+2?delta:0);
   for(int p=0;p<native.Length;){int op=native[p],size=Length(op),at=moved(p);Bin.Require(p+size<=native.Length,"Partial floor colour instruction.");if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=0&&target<native.Length,"Floor colour branch escapes graph.");int d=moved(target)-at-2;Bin.Require(d>=-128&&d<=127,"Floor colour branch exceeds range.");code[at+1]=(byte)d;}else if(op==0xff){int target=Bin.U16(native,p+1)-RetailPC;Bin.Require(target>=0&&target<native.Length,"Unknown floor colour jump.");Bin.W16(code,at+1,pc+moved(target));}p+=size;}
   Action<int,bool,int,string> bind=(raw,store,reg,name)=>symbols.RemapWordInstruction(code,moved(raw-RetailHook),EngineRamLayout.Retail,store,reg,name);
   bind(0x5084,false,12,"TRFloorsEnd");bind(0x5087,false,3,"InvulnerableCount");bind(0x5091,false,9,"TRObjPlotPtr");bind(0x5094,false,10,"TRFloorPlotPtr");bind(0x5097,false,0,"PTRLBuildDone");
   if(donePC>=0){Bin.Require(donePC<=65535,"Invalid fixed floor colour continuation.");int done=moved(0x5097-RetailHook);code[done]=0xf0;Bin.W16(code,done+1,donePC);for(int i=moved(0x5091-RetailHook);i<done;i++)code[i]=1;int end=moved(0x60);Bin.Require(code[end]==9,"Unknown single-floor completion branch.");code[end+1]=(byte)(sbyte)(moved(0x16)-end-2);}
   int light=moved(0x50be-RetailHook);Bin.Require(Bin.Matches(code,light,new byte[]{0xa0,0x67}),"Unmapped floor lighting adjustment.");int lightAddress=symbols.Address("LightAdjust");Bin.Require(lightAddress>=0&&lightAddress<=127,"Floor light adjustment exceeds IBT.");code[light+1]=(byte)lightAddress;
   Bin.Require(Bin.Matches(code,0,new byte[]{0xfb,0x8c,0x9d}),"Unmapped floor colour workspace.");Bin.W16(code,1,workspace.Floors-workspace.FloorRecordBytes);Bin.Require(Bin.Matches(code,25,new byte[]{0xa8,0,0x3d,0x98,1}),"Unmapped floor colour task bank.");code[26]=(byte)doneBank;if(donePC>=0){code[14]=(byte)(moved(0x27)-15);return CompactSingle(code,pc,moved(0x27));}return code;
  }
  static byte[] CompactSingle(byte[] source,int pc,int body){
   System.Func<int,bool> removed=p=>p<6||p>=16&&p<22||p>=30&&p<body;
   System.Func<int,int> moved=old=>{int n=0;for(int p=0;p<old;p++)if(!removed(p))n++;return n;};
   var result=new System.Collections.Generic.List<byte>();for(int p=0;p<source.Length;p++)if(!removed(p))result.Add(source[p]);var code=result.ToArray();
   for(int p=0;p<source.Length;){int op=source[p],size=Length(op);if(!removed(p)){if(op>=5&&op<=15){int target=p+2+(sbyte)source[p+1];Bin.Require(target>=0&&target<source.Length&&!removed(target),"Single-floor branch enters removed code.");int delta=moved(target)-moved(p)-2;Bin.Require(delta>=-128&&delta<=127,"Single-floor branch exceeds range.");code[moved(p)+1]=(byte)delta;}else if(op==0xff){int target=Bin.U16(source,p+1)-pc;Bin.Require(target>=0&&target<source.Length&&!removed(target),"Single-floor jump enters removed code.");Bin.W16(code,moved(p)+1,pc+moved(target));}}p+=size;}
   return code;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(RetailPC,RendererWorkspaceLayout.Retail,EngineRamLayout.Retail,0)),"Unmapped complete floor colour graph.");}
 }
}



