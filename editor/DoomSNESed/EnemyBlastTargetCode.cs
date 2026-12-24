namespace DoomSNESed {
 // Development hostile-BFG classifier. R7=pending radius ownership key,
 // R13=target. Returns R0:0=native rules,1=enemy blast hit,2=skip shooter.
 // Read-only; only R0/R2/R6/R14/flags are scratch, R11 is the return address.
 // Missing, duplicate or corrupt ownership falls back to native rules.
 public static class EnemyBlastTargetCode {
  public const int Size=512,PolicySize=1024,PendingKey=0xa080,PendingCount=14;
  public static byte[] Build(int address) {
   return Build(address,false);
  }
  public static byte[] BuildWithSpecies(int address) {return Build(address,true);}
  public static byte[] BuildWithPolicy(int address,int docile,int friends,int[] targets) {
   Bin.Require(docile>=0&&docile<=511&&friends>=0&&friends<=511&&(docile&friends)==0&&targets!=null&&targets.Length==9,"Invalid enemy blast policy.");
   foreach(int mask in targets)Bin.Require(mask>=0&&mask<=511,"Invalid enemy blast target mask.");
   return Build(address,true,docile,friends,targets);
  }
  private static byte[] Build(int address,bool species) {
   return Build(address,species,0,0,null);
  }
  private static byte[] Build(int address,bool species,int docile,int friends,int[] targets) {
   bool policy=targets!=null;int size=policy?PolicySize:Size;
   Bin.Require(address>=0&&address+size<=65536,"Enemy blast target helper exceeds its bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Word(6,0);
   c.Word(14,PendingKey);c.Emit(0xb7,0x3f,0x6e);c.If(12,"native");
   c.Word(14,PendingKey+PendingCount);c.Emit(0xb7,0x3f,0x6e);c.If(13,"native");
   c.Word(2,PickupMagnetPoolCode.FixedStart);
   c.Mark("scan");c.Emit(0x42,0x20,0xb0);c.If(8,"next");
   c.Word(14,2);c.Emit(0xb2,0x10,0x5e,0x40,0x3f,0x67);c.If(8,"next");
   c.Word(14,4);c.Emit(0xb2,0x10,0x5e,0x40);
   if(species){
    c.Word(14,0xfff0);c.Emit(0x20,0x7e);c.Word(14,EnemyBlastOwnerLookupCode.Marker);c.Emit(0x3f,0x6e);c.If(8,"next");
    c.Word(14,4);c.Emit(0xb2,0x10,0x5e,0x40);c.Word(14,15);c.Emit(0x20,0x7e);c.Word(14,6);c.Emit(0x3f,0x6e);c.If(12,"next");c.Word(14,15);c.Emit(0x3f,0x6e);c.If(13,"next");
   }else {c.Word(14,EnemyBlastOwnerLookupCode.Marker);c.Emit(0x3f,0x6e);c.If(8,"next");}
   c.Emit(0x20,0xb6);c.If(8,"native");c.Emit(0x26,0xb2);
   c.Mark("next");c.Word(14,8);c.Emit(0x22,0x5e);c.Word(14,PickupMagnetPoolCode.FixedEnd);c.Emit(0xb2,0x3f,0x6e);c.If(8,"scan");
   c.Emit(0x20,0xb6);c.If(9,"native");
   c.Word(14,6);c.Emit(0xb6,0x10,0x5e,0x40,0x22,0xb0);
   c.Word(14,PickupMagnetPoolCode.MovableStart+38);c.Emit(0xb2,(byte)(policy?0x10:0x16),0x6e);c.If(12,"native");
   c.Word(14,PickupMagnetPoolCode.MovableEnd);c.Emit(0xb2,0x3f,0x6e);c.If(13,"native");
   c.Word(14,38);c.Mark("align");c.Emit(0x20,(byte)(policy?0xb0:0xb6));c.If(9,"aligned");c.Emit((byte)(policy?0x20:0x26),0x6e);c.If(12,"native");c.Jump("align");
   c.Mark("aligned");c.Emit(0xb2,0x3f,0x6d);c.If(9,"shooter");
   if(policy){
    c.Word(14,4);c.Emit(0xb6,0x10,0x5e,0x3d,0x40);
    for(int i=0;i<9;i++)if(((docile|friends)&(1<<i))!=0){c.Word(14,i+6);c.Emit(0x3f,0x6e);c.If(9,(docile&(1<<i))!=0?"shooter":"policy"+i);}
    c.Jump("hit");
    for(int i=0;i<9;i++)if((friends&(1<<i))!=0){c.Mark("policy"+i);c.Word(6,targets[i]);c.Jump("filter");}
    c.Mark("filter");c.Word(14,PickupMagnetPoolCode.MovableStart);c.Emit(0xbd,0x3f,0x6e);c.If(9,"shooter");
    c.Word(14,5);c.Emit(0xbd,0x10,0x5e,0x3d,0x40);
    for(int i=0;i<9;i++){c.Word(14,i+6);c.Emit(0x3f,0x6e);c.If(9,"species"+i);}
    c.Jump("shooter");
    for(int i=0;i<9;i++){c.Mark("species"+i);c.Word(14,1<<i);c.Emit(0xb6,0x10,0x7e);c.If(9,"shooter");c.Jump("hit");}
   }
   c.Mark("hit");c.Word(0,1);c.Jump("return");
   c.Mark("shooter");c.Word(0,2);c.Jump("return");
   c.Mark("native");c.Word(0,0);
   c.Mark("return");c.Emit(0x9b,1);c.Finish();
   Bin.Require(c.Bytes.Count<=size,"Enemy blast target helper exceeds allocation.");while(c.Bytes.Count<size)c.Emit(1);return c.Bytes.ToArray();
  }
 }
}
