namespace DoomSNESed {
 // Exact transient BSP visibility summary. No persistent RAM or cached geometry.
 // 512 postordered nodes fit64B; malformed/larger trees fall back to leaf gating.
 internal static class AutomapLiveDiscoveryTreeCode {
  internal const int Query=448,Size=Query+288,MappedSize=Query+192,WorkspaceSize=3440;
  static void L(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Load(c,r,n);}
  static void S(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Store(c,r,n);}
  static void Mask(AutomapSectorPolygonCode.Code c){ // R0=node index; R1 mask,R2 word address
   c.Word(1,15);c.Emit(0x11,0xb0,0x71,0x21,0x51);c.Word(2,c.FixedContext+3328);c.Emit(0x22,0x51,0x11,0x42);
   c.Emit(0x20,0x03,0x20,0x03,0x20,0x03,0x20,0x03,0x20,0x50);c.Word(2,c.FixedContext+3360);c.Emit(0x22,0x50);
  }
  internal static byte[] Build(int address,int context,int areaDiscovery=-1,int playerInit=-1){
   Bin.Require(context>=0&&context+WorkspaceSize<=65536&&address>=0&&address+(areaDiscovery>=0?MappedSize:Size)<=65536,"Discovery summary exceeds native floor/program bank.");
   int size=areaDiscovery>=0?MappedSize:Size;var c=new AutomapSectorPolygonCode.Code(address,context);c.Emit(2);S(c,11,3436);S(c,12,3438);if(playerInit>=0)c.Call("playerInit","playerInitialized");c.Word(0,0x7e);c.Emit(0x3d,0x40,0x3f,0xdf);
   c.Word(1,context+3360);c.Word(2,0);c.Word(3,32);c.Mark("clear");c.Emit(0xb2,0x31,0xd1,0xd1,0xe3);c.If(8,"clear");
   c.Word(1,context+3328);c.Word(2,1);c.Word(3,16);c.Mark("bits");c.Emit(0xb2,0x31,0xd1,0xd1,0x22,0x52,0xe3);c.If(8,"bits");
   c.Word(2,1);S(c,2,3424);c.Word(0,0x46);c.Emit(0x11,0x3d,0x40,0xb1,0xc1);c.If(8,"done");
   c.Emit(0x3d,0xa0,0x40);c.Word(1,14336);c.Emit(0xb0,0x3f,0x61);c.If(13,"done");
   c.Word(6,2341);c.Emit(0x10,0x3d,0x9f,0x23,0xb0);c.Word(6,28);c.Emit(0x10,0xb3,0x3d,0x9f,0x3d,0xa1,0x40,0xb4,0x3f,0x61);c.If(8,"done");
   c.Word(2,0);S(c,2,3424);S(c,2,3426);c.Word(12,0);
   c.Mark("node");L(c,14,3426);c.Emit(0x3d,0xa0,0x3e,0x1e,0x5e);S(c,14,3432);c.Word(0,16);c.Emit(0x2e,0x50,0x19,0xef,0xde,0x29,0x3d,0xef);c.Call("query","left");S(c,10,3430);
   L(c,14,3432);c.Word(0,26);c.Emit(0x2e,0x50,0x19,0xef,0xde,0x29,0x3d,0xef);c.Call("query","right");L(c,3,3430);c.Emit(0xb3,0xca);c.If(9,"advance");
   c.Emit(0x20,0xbc);Mask(c);c.Emit(0x13,0x42,0x23,0xc1,0xb3,0x32);
   c.Mark("advance");L(c,2,3424);c.Emit(0xb2,0xc2);c.If(8,"done");L(c,2,3426);c.Emit(0x3d,0xa0,0x40,0xb2,0x3f,0x60);c.If(9,"done");c.Word(0,28);c.Emit(0x22,0x50);S(c,2,3426);c.Emit(0xdc);c.Jump("node");
   c.Mark("done");c.Word(2,14336);S(c,2,3426);L(c,12,3438);L(c,11,3436);c.Emit(0x9b,1);
   if(playerInit>=0){c.Mark("playerInit");c.Word(15,playerInit);c.Emit(1);}Bin.Require(c.Bytes.Count<=Query,"Discovery initializer exceeds query offset.");while(c.Bytes.Count<Query)c.Emit(1);
   c.Mark("query");if(areaDiscovery>=0)S(c,11,74);S(c,6,3428);S(c,14,3434);c.Emit(0xb9,0xc9);c.If(11,"leaf");L(c,2,3424);c.Emit(0xb2,0xc2);c.If(8,"yes");
   L(c,2,3426);c.Emit(0xb9,0x3f,0x62);c.If(13,"fallback");c.Word(6,2341);c.Emit(0x10,0xb9,0x3d,0x9f,0x23,0xb0);c.Word(6,28);c.Emit(0x12,0xb3,0x3d,0x9f,0xb4,0x3f,0x69);c.If(8,"fallback");
   c.Emit(0x20,0xb3);Mask(c);c.Emit(0x1a,0x42,0x2a,0x71);c.Jump("return");
   c.Mark("leaf");c.Emit(0x3d,0xa0,0x41,0x1e,0x59);c.Word(0,3);c.Emit(0x2e,0x50,0x12,0xef);c.Word(0,205);c.Emit(0xb2,0x3f,0x60);c.If(13,"no");
   if(areaDiscovery>=0){c.Call("areaDiscovery","areaChecked");c.Jump("return");}else {c.Word(0,0x46);c.Emit(0x11,0x3d,0x40,0xb1,0xc1);c.If(8,"yes");c.Word(6,14);c.Emit(0x10,0xb2,0x3d,0x86);c.Word(1,0x308a);c.Emit(0x21,0x50,0x1a,0x41);c.Jump("return");}
   c.Mark("fallback");c.Word(2,1);S(c,2,3424);c.Mark("yes");c.Word(10,1);c.Jump("return");c.Mark("no");c.Word(10,0);
   c.Mark("return");L(c,6,3428);L(c,14,3434);if(areaDiscovery>=0)L(c,11,74);c.Emit(0x9b,1);
   if(areaDiscovery>=0){c.Mark("areaDiscovery");c.Word(15,areaDiscovery);c.Emit(1);}Bin.Require(c.Bytes.Count<=size,"Discovery query exceeds allocation.");while(c.Bytes.Count<size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}





