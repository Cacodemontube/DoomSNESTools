using System;using System.Collections.Generic;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Canonical owned program. Native patch validation/editor controls follow
 // separately. Near code and its far body must always relocate together.
 public static class EnemyBehaviorFormat {
  public const int NearSize=256,Size=1536,Departure=1024;
  public static int InstalledSize(byte[] rom){return Bin.Matches(rom,EnemyLedges.Header,Encoding.ASCII.GetBytes("DSTAI006"))?EnemySpeciesBehaviorFormat.Size:Bin.Matches(rom,EnemyLedges.Header,Encoding.ASCII.GetBytes("DSTAI005"))?EnemyBehaviorCompactFormat.Size:Bin.Matches(rom,EnemyLedges.Header,Encoding.ASCII.GetBytes("DSTAI004"))?Size:0;}
  public static int SettingsOffset(int length){Bin.Require(length==Size||length==EnemyBehaviorCompactFormat.Size||length==EnemySpeciesBehaviorFormat.Size,"Unknown enemy behavior allocation size.");return length==Size?496:length==EnemySpeciesBehaviorFormat.Size?EnemySpeciesBehaviorFormat.Settings:EnemyBehaviorCompactFormat.Settings;}
  public static byte[] Regenerate(byte[] body,int start,int length,int p){int settings=start+SettingsOffset(length),ledges=Bin.U16(body,settings+8),docile=Bin.U16(body,settings+10),friends=Bin.U16(body,settings+12);return length==Size?Build(p,ledges,docile,friends):length==EnemySpeciesBehaviorFormat.Size?EnemySpeciesBehaviorFormat.Build(p,ledges,docile,friends,EnemySpeciesBehaviorFormat.TargetMasks(body,start)):EnemyBehaviorCompactFormat.Build(p,ledges,docile,friends);}
  public static byte[] RegenerateNear(byte[] body,int start,int length,int p){int settings=start+SettingsOffset(length),ledges=Bin.U16(body,settings+8),docile=Bin.U16(body,settings+10),friends=Bin.U16(body,settings+12);return length==Size?Near(p,ledges,docile,friends):length==EnemySpeciesBehaviorFormat.Size?EnemySpeciesBehaviorFormat.Near(p,ledges,docile,friends):EnemyBehaviorCompactFormat.Near(p,ledges,docile,friends);}
  static void Range(int p){Bin.Require(p>=0x1f0010&&p<=0x200000-Size,"Enemy behavior program must fit bank5F.");}
  public static byte[] Near(int p,int ledges,int docile,int friends){
   Range(p);int next;var b=EnemyBehaviorProgramCode.Near(p,ledges,docile,friends,out next);Bin.Require(b.Skip(224).Take(16).All(v=>v==1),"Behavior router overlaps departure bridge.");int departure=p+Departure;
   Buffer.BlockCopy(new byte[]{0xf0,(byte)departure,(byte)(departure>>8),0xab,0x5f,0x3d,0x9b,1},0,b,224,8);
   Buffer.BlockCopy(new byte[]{0xb4,0x61,0xa6,25,0xff,0x96,0xa7,1},0,b,232,8);Buffer.BlockCopy(Encoding.ASCII.GetBytes("DSTAI004"),0,b,240,8);return b;
  }
  public static byte[] Build(int p,int ledges,int docile,int friends){
   Range(p);int next;EnemyBehaviorProgramCode.Near(p,ledges,docile,friends,out next);var b=EnemyBehaviorProgramCode.Far(p,ledges,docile,friends,next).Concat(EnemyLedgeDepartureCode.Build(p+Departure,ledges)).ToArray();Buffer.BlockCopy(Encoding.ASCII.GetBytes("DSTAIF04"),0,b,496,8);return b;
  }
  public static int[] ReadPayload(byte[] near,byte[] far,int p){
   Range(p);Bin.Require(near!=null&&near.Length==NearSize&&far!=null&&far.Length==Size,"Invalid paired enemy behavior length.");int ledges=Bin.U16(near,248),docile=Bin.U16(near,250),friends=Bin.U16(near,252);
   Bin.Require(near.SequenceEqual(Near(p,ledges,docile,friends))&&far.SequenceEqual(Build(p,ledges,docile,friends)),"Enemy behavior differs from its exact paired format.");return new[]{ledges,docile,friends};
  }
  public static void Rebase(byte[] near,byte[] far,int oldAddress,int newAddress,out byte[] newNear,out byte[] newFar){var masks=ReadPayload(near,far,oldAddress);newNear=Near(newAddress,masks[0],masks[1],masks[2]);newFar=Build(newAddress,masks[0],masks[1],masks[2]);}
  public static SortedDictionary<int,byte[]> Hooks(){return new SortedDictionary<int,byte[]>{{EnemyDocileCode.TargetHook,EnemyBehaviorProgramCode.Hook(false)},{EnemyDocileCode.SleepHook,EnemyBehaviorProgramCode.Hook(true)},{EnemyLedges.Hook,new byte[]{0xff,0x8f,0x9b,1}},{EnemyLedgeDepartureCode.StepHook,new byte[]{0xff,0x6f,0x9c,1}}};}
  public static void VerifyContexts(byte[] rom){
   Bin.Require(rom!=null&&rom.Length>=0x200000&&!RomLayout.SourceBuilt(rom),"Unsupported enemy behavior source.");EnemyEngine.Verify(rom);EnemyEngine.VerifyMovementBank(rom);PickupMagnetPoolCode.ValidateLayout(rom);Bin.Require(Bin.Matches(rom,0x26d0,new byte[]{0x3d,0xac,0x8e}),"Enemy movement object pointer context differs.");
   Bin.Require(Bin.Matches(rom,0xf14,new byte[]{0x20,0xb0,9,13,0xb4,0x3e,0x73,8,8,1,0xa1,15})&&Bin.Matches(rom,0xf46,new byte[]{0xe0,10,7,0x2e,0x3e,0x54,0xa6,90,0x9b,0x60,0xa6,70})&&Bin.Matches(rom,0x278b,new byte[]{0x3e,0x56,0x3d,0xa1,0xa2,0x14,0x42})&&Bin.Matches(rom,0x2796,new byte[]{0x66,6,0x1b,0xd2,0xd2,0x42,0xab,0x38,0x21,0x5b,0x3f,0x61})&&Bin.Matches(rom,0x27ac,new byte[]{0x60,0x66,6,4,1,0xff,0x21,0xa7}),"Enemy behavior native contexts differ.");
  }
  public static int[] VerifyInstalled(byte[] rom,int p){
   int size=InstalledSize(rom);Bin.Require(size>0&&((p>>16)==31||size!=Size&&(p>>16)==30)&&(p&65535)>=16&&(p&65535)+size<=65536,"Invalid installed behavior range.");VerifyContexts(rom);foreach(var hook in Hooks())Bin.Require(Bin.Matches(rom,hook.Key,hook.Value),"Enemy behavior hook does not own its program.");
   var near=Bin.Slice(rom,EnemyLedges.Start,NearSize);var body=Bin.Slice(rom,p,size);var masks=size==Size?ReadPayload(near,body,p):size==EnemySpeciesBehaviorFormat.Size?EnemySpeciesBehaviorFormat.Read(near,body,p).Take(3).ToArray():EnemyBehaviorCompactFormat.Read(near,body,p);
   int movement,length;EnemyMovementOwnership.Verify(rom,out movement,out length);Bin.Require(movement+length<=p-16||p+size<=movement-16,"Enemy behavior overlaps its owned movement tables.");return masks;
  }
  public static byte[] InstallPrivate(byte[] source,int p,int ledges,int docile,int friends){
   Range(p);Bin.Require(source.Skip(p).Take(Size).Count()==Size&&source.Skip(p).Take(Size).All(v=>v==255),"Private behavior program destination is occupied.");Bin.Require(Bin.Matches(source,EnemyLedgeDepartureCode.StepHook,new byte[]{0xb4,0x61,0xa6,25}),"Native enemy step context differs.");
   var result=EnemyBehaviorProgramCode.InstallPrivate(source,p,ledges,docile,friends);var near=Near(p,ledges,docile,friends);var far=Build(p,ledges,docile,friends);ReadPayload(near,far,p);Buffer.BlockCopy(near,0,result,EnemyLedges.Start,NearSize);Buffer.BlockCopy(far,0,result,p,Size);foreach(var hook in Hooks())Buffer.BlockCopy(hook.Value,0,result,hook.Key,hook.Value.Length);WadConverter.Checksum(result);return result;
  }
 }
}
