namespace DoomSNESed {
 // rlirq.a starts subsequent GSU phases by R15 only: PBR must be zero at STOP.
 // A private renderer-bank STOP would make the next original phase run in that bank.
 public static class RendererPhaseBridgeCode {
  public const int RetailDoneHook=0x4833,RetailDonePC=0xc833;
  public static byte[] BuildJump(int pc,int targetPC,int targetBank){
   Bin.Require(pc>=0&&pc+8<=65536&&targetPC>=0&&targetPC<=65535&&targetBank>=0&&targetBank<=127,"Invalid renderer phase-bank jump.");
   return new byte[]{0xf0,(byte)targetPC,(byte)(targetPC>>8),0xa8,(byte)targetBank,0x3d,0x98,1};
  }
  public static byte[] BuildReturn(int pc){return BuildJump(pc,RetailDonePC,0);}
  public const int PhaseReturnOffset=0x1fc;
  public static byte[] BuildContextReturn(int pc,RendererWorkspaceLayout workspace){
   Bin.Require(workspace!=null&&workspace.RenderContext>=512&&EngineRamLayout.HighDetailPrototype.Bytes<=PhaseReturnOffset&&pc>=0&&pc+9<=65536,"Invalid renderer phase continuation.");int address=workspace.RenderContext+PhaseReturnOffset;return new byte[]{0x3d,0xf0,(byte)address,(byte)(address>>8),0xa8,0,0x3d,0x98,1};
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailDoneHook,new byte[]{0,1}),"Unmapped original renderer phase STOP.");}
 }
}
