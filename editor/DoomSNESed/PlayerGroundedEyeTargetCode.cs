using System;
namespace DoomSNESed {
 // Development composition: reads actual player/sector/ground state, then
 // applies depth to input R7 stance. Scratch R0..R3/R6; preserves R4/R5 and
 // R8..R14, banks, all RAM. No linkage or shared scratch is borrowed.
 public static class PlayerGroundedEyeTargetCode {
  public static byte[] Build(int address,int[] depths,int continuation=-1){
   byte[] lookup=PlayerSurfaceLookupCode.Build(address,true,address+PlayerSurfaceLookupCode.Size);
   byte[] target=SurfaceEyeTargetCode.Build(address+lookup.Length,depths,continuation);
   Bin.Require(address>=0&&address+lookup.Length+target.Length<=65536,"Grounded eye target exceeds code bank.");
   var result=new byte[lookup.Length+target.Length];Buffer.BlockCopy(lookup,0,result,0,lookup.Length);Buffer.BlockCopy(target,0,result,lookup.Length,target.Length);return result;
  }
 }
}
