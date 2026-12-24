using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Unregistered candidate. Distinct metadata prevents the literal reader from
 // accepting an indexed stream before owned-format integration is implemented.
 internal static class AutomapSectorIndexedHookCode {
  internal const int Size=AutomapSectorHookCode.Driver+AutomapSectorIndexedDriverCode.Size;
  static readonly byte[] magic=Encoding.ASCII.GetBytes("DSTAMI02");
  internal static byte[] Build(int payload,int[] geometry,bool enabled,int workspace=AutomapSectorWorkspace.Floors){
   Bin.Require(payload>=0x1e0010&&payload+Size<=0x1f0000,"Indexed sector hook must fit native bank5e.");
   Bin.Require(geometry!=null&&geometry.Length==27&&geometry.All(v=>v==-1||v>=0&&v<0x200000&&(v<payload-16||v>=payload+Size)),"Invalid indexed sector geometry table.");
   var literal=AutomapSectorHookCode.Build(payload,geometry,enabled,workspace);var result=new byte[Size];Buffer.BlockCopy(literal,0,result,0,AutomapSectorHookCode.Driver);
   var driver=AutomapSectorIndexedDriverCode.Build((payload&65535)+AutomapSectorHookCode.Driver,workspace,workspace+32,workspace+64,workspace+192,workspace+768);Buffer.BlockCopy(driver,0,result,AutomapSectorHookCode.Driver,driver.Length);
   Buffer.BlockCopy(magic,0,result,AutomapSectorHookCode.Metadata,magic.Length);Bin.W16(result,AutomapSectorHookCode.Metadata+8,2);return result;
  }
  internal static int[] Read(byte[] body,int payload,out bool enabled){
   Bin.Require(body!=null&&body.Length==Size&&Bin.Matches(body,AutomapSectorHookCode.Metadata,magic)&&Bin.U16(body,AutomapSectorHookCode.Metadata+8)==2&&Bin.U16(body,AutomapSectorHookCode.Metadata+10)<=1,"Unrecognized indexed sector hook.");
   enabled=Bin.U16(body,AutomapSectorHookCode.Metadata+10)==1;var geometry=new int[27];for(int i=0;i<27;i++){int p=AutomapSectorHookCode.Table+i*4,bank=body[p+2];if(bank==0&&Bin.U16(body,p)==0&&body[p+3]==0)geometry[i]=-1;else{Bin.Require(bank>=0x40&&bank<0x60&&body[p+3]==0,"Invalid indexed geometry pointer.");geometry[i]=((bank-0x40)<<16)|Bin.U16(body,p);}}
   Bin.Require(body.SequenceEqual(Build(payload,geometry,enabled,Bin.U16(body,AutomapSectorHookCode.Metadata+12))),"Indexed sector hook program differs.");return geometry;
  }
 }
}
