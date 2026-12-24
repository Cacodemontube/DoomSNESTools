using System;using System.Linq;
namespace DoomSNESed {
 public static class ViewBobAim {
  public static bool NeedsRepair(byte[] b){if(b.Length<0x200000||RomLayout.SourceBuilt(b)||b[ViewBobCode.Hook]!=0x24)return false;var camera=EngineStorage.Owned(b).FirstOrDefault(v=>v.Kind==EngineStorage.ViewBobKind&&v.Pointers.Length>0);return camera!=null&&ViewBobCode.Read(b,camera.InitialAddress+16)[0]>0&&!ViewBobCode.HasAims(b,camera.InitialAddress+16);}
  public static void VerifySites(byte[] b){Bin.Require(ViewBobAimCode.NativeSites(b)||EngineStorage.Owned(b).Any(v=>v.Kind==EngineStorage.ViewBobKind&&v.Pointers.Length>0&&ViewBobCode.HasAims(b,v.InitialAddress+16)),"Unsupported native weapon aim calculation.");}
 }
}