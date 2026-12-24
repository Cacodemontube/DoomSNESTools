using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Private paired bridge for the native script context (ROMBR5F).
 // Original R8 is saved in actor.Distance by the existing near router. Far
 // entry can therefore use R8 to preserve R4, and R4 to preserve R14 while
 // the general router/ROM bitmap selector run. No extra RAM workspace.
 // Not installed/exported; original-enemy modes/ledge coexistence pending.
 public static class ActorBehaviorBridgeCode {
  public const int Router=64;
  public static byte[] Near(int address){int next;return EnemyBehaviorProgramCode.Near(address,0,0,0,out next);}
  public static byte[] Build(int address,byte[] modes,byte[][] targets){
   int next;EnemyBehaviorProgramCode.Near(address,0,0,0,out next);var c=new AutomapSectorPolygonCode.Code(address&65535);
   c.Emit(0x24,0x18,0x2e,0x14);c.Word(15,address+Router);c.Emit(1);while(c.Bytes.Count<16)c.Emit(1);
   c.Emit(0x24,0x1e,0x28,0x14);c.Word(0,next);c.Emit(0xa8,0,0x3d,0x98,1);while(c.Bytes.Count<48)c.Emit(1);c.Emit(Encoding.ASCII.GetBytes("DSTABR01"));while(c.Bytes.Count<Router)c.Emit(1);
   c.Emit(ActorBehaviorProgramCode.Build(address+Router,modes,targets,(address+16)&65535,true));c.Finish();return c.Bytes.ToArray();
  }
 }
}

