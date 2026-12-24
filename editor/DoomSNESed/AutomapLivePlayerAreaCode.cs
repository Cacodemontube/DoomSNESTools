namespace DoomSNESed {
 // Reuse the exact bounded BSP query to identify the player's current leaf.
 internal static class AutomapLivePlayerAreaCode {
  static void S(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Store(c,r,n);}
  static void Coordinate(AutomapSectorPolygonCode.Code c,int ram,int target){c.Emit(0x3d,0xa0,(byte)(ram/2),0x11,0xb0,0xc0,0x21,0x95,0x12,0xb0,0x4d,0x22,0x75);S(c,2,target);S(c,1,target+2);}
  internal static byte[] Build(int address,int context,int point){
   var c=new AutomapSectorPolygonCode.Code(address,context);S(c,11,78);c.Word(5,0xff00);Coordinate(c,0x22,0);Coordinate(c,0x24,4);c.Word(11,address+c.Bytes.Count+7);c.Word(15,point);c.Emit(1);c.Word(8,4);AutomapContextCode.Load(c,11,78);c.Emit(0x9b,1);c.Finish();Bin.Require(c.Bytes.Count<=65,"Player area initializer exceeds padding budget: "+c.Bytes.Count);return c.Bytes.ToArray();
  }
 }
}

