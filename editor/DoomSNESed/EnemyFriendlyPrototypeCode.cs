using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Private integration prototype, not an owned export format or exposed AI mode.
 // Uses only the caller's Target/Distance as transient scratch. Native state
 // processing resumes only after R8/R11 and the final actor fields are restored.
 public static class EnemyFriendlyPrototypeCode {
  public const int NearSize=256,FarSize=512,NearAddress=0x8000+EnemyLedges.Start,SleepEntry=6;
  static void Range(int p){Bin.Require(p>=0x1f0010&&p<=0x200000-FarSize,"Friendly prototype must fit bank5F.");}
  public static byte[] Hook(bool sleep){int a=NearAddress+(sleep?SleepEntry:0);return new byte[]{0xff,(byte)a,(byte)(a>>8),1};}
  public static byte[] Near(int p,int friends,out int continuation){
   return NearCore(p,friends,false,out continuation);
  }
  public static byte[] NearCursor(int p,int friends,out int continuation){return NearCore(p,friends,true,out continuation);}
  static void CursorRange(int p){Bin.Require(p>=0x1f0010&&p<=0x200000-768,"Friendly cursor prototype must fit bank5F.");}
  static byte[] NearCore(int p,int friends,bool cursor,out int continuation){
   if(cursor)CursorRange(p);else Range(p);Bin.Require(friends>=0&&friends<=511,"Invalid friendly species mask.");var c=new AutomapSectorPolygonCode.Code(NearAddress);c.Emit(0xa3,0);c.Jump("classify");c.Emit(0xa3,1);c.Jump("classify");
   c.Mark("classify");c.Emit(0xa0,5,0x5c,0x3d,0x40,0xa1,6,0x61);c.If(11,"native");c.Emit(0xa1,9,0x3f,0x61);c.If(6,"native");c.Emit(0x21,0xb0);c.Word(2,friends);
   c.Mark("shift");c.Emit(0x21,0xb1);c.If(9,"bit");c.Emit(0x22,3,0xe1);c.Jump("shift");c.Mark("bit");c.Emit(0xb2,0x3e,0x71);c.If(9,"native");c.Emit(0x23,0xb3);c.If(8,"wake");
   c.Emit(0xa1,36,0x21,0x5c);if(cursor)c.Emit(0x13,0x41);c.Emit(0xb8,0x31);c.Word(0,p);c.Emit(0xa8,0x5f,0x3d,0x98,1);
   c.Mark("wake");c.Word(15,0x8f50);c.Emit(1);
   c.Mark("native");c.Emit(0x23,0xb3);c.If(8,"nativeSleep");c.Emit(EnemyDocileCode.Native);c.Word(15,0x8f14);c.Emit(1);c.Mark("nativeSleep");c.Emit(EnemyDocileCode.Native);c.Word(15,0x8f46);c.Emit(1);
   continuation=NearAddress+c.Bytes.Count;c.Mark("return");
   c.Emit(0xa1,36,0x21,0x5c,0x18,0x41);c.Word(0,32767);if(cursor){c.Emit(0x23,0xb3);c.If(9,"distance");c.Emit(0x20,0xb3);c.Mark("distance");}c.Emit(0x31,0xa1,34,0x21,0x5c,0xb3,0x31,0x20,0xb3);c.If(9,"empty");c.Word(15,0x8f14);c.Emit(1);
   // No target: never queue native acquisition, which would acquire the player.
   c.Mark("empty");c.Emit(0xa0,1,0x9b,1);c.Finish();Bin.Require(c.Bytes.Count<=240,"Friendly near prototype overlaps metadata.");while(c.Bytes.Count<NearSize)c.Emit(1);byte[] b=c.Bytes.ToArray();Buffer.BlockCopy(Encoding.ASCII.GetBytes(cursor?"DSTFRP02":"DSTFRP01"),0,b,240,8);Bin.W16(b,248,friends);Bin.W16(b,250,p);b[252]=(byte)(cursor?2:1);return b;
  }
  public static byte[] Far(int p,int friends,int continuation){
   return FarCore(p,friends,continuation,false);
  }
  public static byte[] FarCursor(int p,int friends,int continuation){return FarCore(p,friends,continuation,true);}
  // A pair is indivisible: the far return embeds the near continuation, and
  // the near trampoline embeds the far address. Never relocate either alone.
  public static int ReadCursorPayload(byte[] near,byte[] far,int p){
   CursorRange(p);Bin.Require(near!=null&&near.Length==NearSize&&far!=null&&far.Length==768,"Invalid friendly cursor pair length.");
   int friends=Bin.U16(near,248),continuation;Bin.Require(friends<=511,"Invalid friendly cursor species mask.");
   byte[] expectedNear=NearCursor(p,friends,out continuation);
   Bin.Require(near.SequenceEqual(expectedNear)&&far.SequenceEqual(FarCursor(p,friends,continuation)),"Friendly cursor code differs from the exact paired format.");return friends;
  }
  public static void RebaseCursorPayload(byte[] near,byte[] far,int oldAddress,int newAddress,out byte[] newNear,out byte[] newFar){
   int friends=ReadCursorPayload(near,far,oldAddress),continuation;newNear=NearCursor(newAddress,friends,out continuation);newFar=FarCursor(newAddress,friends,continuation);
  }
  static byte[] FarCore(int p,int friends,int continuation,bool cursor){
   if(cursor)CursorRange(p);else Range(p);Bin.Require(friends>=0&&friends<=511&&continuation>=NearAddress&&continuation<NearAddress+240,"Invalid friendly prototype continuation.");var c=new AutomapSectorPolygonCode.Code(p&65535);
   if(cursor){c.Emit(0xa1,34,0x21,0x5c,0x12,0x41,0x22,0xb2);c.If(8,"preferred");c.Emit(0x22,0xb3,0xa1,38,0x22,0x51);c.Mark("preferred");}
   c.Emit(0xa1,34,0x21,0x5c,0xbb,0x31);c.Word(3,511&~friends);c.Call("selector","selected");c.Emit(0x23,0xb0,0xa1,34,0x21,0x5c,0x1b,0x41);c.Word(0,continuation);c.Emit(0xa8,0,0x3d,0x98,1);
   Bin.Require(c.Bytes.Count<=240,"Friendly far wrapper overlaps metadata.");while(c.Bytes.Count<256)c.Emit(1);c.Mark("selector");c.Emit(cursor?EnemyTargetCursorCode.Build(p+256):EnemyTargetSelectCode.BuildDynamic(p+256));c.Finish();byte[] b=c.Bytes.ToArray();Buffer.BlockCopy(Encoding.ASCII.GetBytes(cursor?"DSTFAR02":"DSTFAR01"),0,b,240,8);Bin.W16(b,248,511&~friends);Bin.W16(b,250,continuation);b[252]=(byte)(cursor?2:1);return b;
  }
  public static byte[] InstallPrivate(byte[] source,int p,int friends){
   return InstallCore(source,p,friends,false);
  }
  public static byte[] InstallCursorPrivate(byte[] source,int p,int friends){return InstallCore(source,p,friends,true);}
  static byte[] InstallCore(byte[] source,int p,int friends,bool cursor){
   if(cursor)CursorRange(p);else Range(p);int size=cursor?768:FarSize;PickupMagnetPoolCode.ValidateLayout(source);EnemyDocileCode.VerifyHooks(source,0);Bin.Require(source[EnemyEngine.MovementBankOperand]==0x5f&&EngineStorage.Owned(source).Any(b=>b.Kind==EngineStorage.MovementKind&&b.Pointers.Length==9),"Prototype requires already-relocated velocity tables.");
   byte[] native=EnemyEngine.Profile(0x9b8f).Concat(EnemyEngine.Profile(0x9bcf)).Concat(EnemyEngine.Profile(0x9c0f)).Concat(EnemyEngine.Profile(0x9c4f)).ToArray();Bin.Require(Bin.Matches(source,EnemyLedges.Start,native)&&Bin.Matches(source,EnemyLedges.Hook,new byte[]{0xd2,0xd2,0x42,0xb4}),"Prototype cannot replace existing docile/ledge code.");Bin.Require(source.Skip(p).Take(size).Count()==size&&source.Skip(p).Take(size).All(v=>v==255),"Private prototype destination is occupied.");
   int continuation;byte[] near=cursor?NearCursor(p,friends,out continuation):Near(p,friends,out continuation),far=cursor?FarCursor(p,friends,continuation):Far(p,friends,continuation),result=(byte[])source.Clone();Buffer.BlockCopy(near,0,result,EnemyLedges.Start,near.Length);Buffer.BlockCopy(far,0,result,p,far.Length);Buffer.BlockCopy(Hook(false),0,result,EnemyDocileCode.TargetHook,4);Buffer.BlockCopy(Hook(true),0,result,EnemyDocileCode.SleepHook,4);WadConverter.Checksum(result);return result;
  }
 }
}
