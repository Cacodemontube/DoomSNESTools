using System.Linq;
namespace DoomSNESed {
 // Development primitive: R0=grounded palette or sentinel256, R7=stance
 // eye target. Returns max(6,stance-depth) for stance6..42; invalid stance
 // is left unchanged. Scratch R0/R1/R6; preserves other registers and RAM.
 public static class SurfaceEyeTargetCode {
  public static byte[] Build(int address,int[] depths,int continuation=-1){
   Bin.Require(depths!=null&&depths.Length==256&&depths.All(v=>v>=0&&v<=36),"Expected256 surface eye depths0..36.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Word(6,0);
   // Preserve palette R0 while validating the stance in a scratch register.
   c.Word(1,6);c.Emit(0xb7,0x3f,0x61);c.If(12,"return");c.Word(1,43);c.Emit(0xb7,0x3f,0x61);c.If(13,"return");
   int[] rules=depths.Select(v=>v==0?-1:v).ToArray();int start=address+c.Bytes.Count,length=SurfaceFrictionRulesCode.Build(start,rules,0).Length;
   c.Emit(0xb0);c.Emit(SurfaceFrictionRulesCode.Build(start+1,rules,start+1+length));
   c.Emit(0xb7,0x66);c.Word(1,6);c.Emit(0x3f,0x61);c.If(6,"valid");c.Word(0,6);c.Mark("valid");c.Emit(0x27,0xb0);
   c.Mark("return");if(continuation<0)c.Emit(0x9b,1);else{Bin.Require(continuation<=65535,"Invalid surface eye continuation.");c.Word(15,continuation);c.Emit(1);}c.Finish();Bin.Require(address>=0&&address+c.Bytes.Count<=65536,"Surface eye target exceeds code bank.");return c.Bytes.ToArray();
  }
 }
}
