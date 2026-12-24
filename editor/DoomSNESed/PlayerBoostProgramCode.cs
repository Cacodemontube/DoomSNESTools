using System;using System.Text;
namespace DoomSNESed {
 // Development aggregate. Centralizes internal addresses for relocation and
 // verifies the complete generated payload before accepting imported settings.
 // Hook installation and project storage are still pending.
 public static class PlayerBoostProgramCode {
  public const int Frame=0,Storage=320,PickupStorage=704,Timer=1088,Pickup=1216,Live=1728,Projectile=1888,Movement=2144,Damage=2528,Queue=3296,Splash=3808,Settings=4320,Eligibility=4352,Size=4608;
  static readonly byte[] magic=Encoding.ASCII.GetBytes("DSTBST01");
  static void Copy(byte[] b,int offset,byte[] part,int end){Bin.Require(offset>=0&&offset+part.Length<=end&&end<=Size,"Boost helper overlaps another allocation.");Buffer.BlockCopy(part,0,b,offset,part.Length);}
  public static byte[] Build(int p,PlayerBoostConfig config,int attractionFrame=0,int attractionPickup=0){
   Bin.Require(config!=null&&p>=0x1e0010&&p<=0x1f0000-Size,"Boost program must fit bank5e.");
   Bin.Require((attractionFrame==0)==(attractionPickup==0),"Both attraction continuations must be supplied together.");
   if(attractionFrame!=0){Bin.Require(attractionFrame>=0x1e0010&&attractionFrame<=0x1f0000-PickupMagnetFrameCode.Size&&attractionPickup>=0x1e0010&&attractionPickup<=0x1f0000-PickupMagnetCollectCode.Size,"Attraction continuations must fit bank5e.");Bin.Require((attractionFrame+PickupMagnetFrameCode.Size<=p||attractionFrame>=p+Size)&&(attractionPickup+PickupMagnetCollectCode.Size<=p||attractionPickup>=p+Size),"Attraction continuation overlaps boost allocation.");}
   var b=new byte[Size];for(int i=0;i<b.Length;i++)b[i]=1;
   Copy(b,Frame,PlayerBoostFrameCode.Build(p+Frame,p+Storage,p+Timer,attractionFrame,p+Live),Storage);
   Copy(b,Storage,PlayerBoostStorageCode.Build(),PickupStorage);
   Copy(b,PickupStorage,PlayerBoostStorageCode.BuildPickup(),Timer);
   Copy(b,Timer,PlayerBoostTimerCode.Build(),Pickup);
   Copy(b,Pickup,PlayerBoostPickupCode.Build(p+Pickup,p+PickupStorage,config.Snapshot(),attractionPickup),Live);
   Copy(b,Live,PlayerBoostProjectileLiveCode.Build(),Projectile);
   Copy(b,Projectile,PlayerBoostProjectileTagCode.Build(p+Projectile,p+Storage),Movement);
   Copy(b,Movement,PlayerBoostMovementCode.Build(p+Movement,p+Storage),Damage);
   Copy(b,Damage,PlayerBoostHitscanCode.Build(p+Damage,p+Splash),Queue);
   Copy(b,Queue,PlayerBoostSplashQueueCode.Build(p+Queue),Splash);
   Copy(b,Splash,PlayerBoostSplashDamageCode.Build(p+Splash),Settings);
   Copy(b,Eligibility,PlayerBoostEligibilityCode.Build(p+Eligibility,p+PickupStorage,p+Pickup+PlayerBoostPickupCode.Table),Size);
   Buffer.BlockCopy(magic,0,b,Settings,magic.Length);Bin.W16(b,Settings+8,3);Bin.W16(b,Settings+10,p&65535);Bin.W16(b,Settings+12,attractionFrame&65535);Bin.W16(b,Settings+14,attractionPickup&65535);
   return b;
  }
  static PlayerBoostConfig ReadAt(byte[] b,int offset,int p){
   Bin.Require(b!=null&&offset>=0&&offset<=b.Length-Size&&Bin.Matches(b,offset+Settings,magic)&&Bin.U16(b,offset+Settings+8)==3,"Unknown or truncated boost program.");
   var config=PlayerBoostConfig.Read(b,offset+Pickup+PlayerBoostPickupCode.Table);
   Bin.Require(Bin.Matches(b,offset,Build(p,config,Continuation(b,offset,12),Continuation(b,offset,14))),"Boost code/settings differ from the generated program.");return config;
  }
  static int Continuation(byte[] b,int offset,int field){int v=Bin.U16(b,offset+Settings+field);return v==0?0:0x1e0000+v;}
  public static PlayerBoostConfig Read(byte[] b,int p){Bin.Require(p>=0x1e0010&&p<=0x1f0000-Size,"Boost program outside bank5e.");return ReadAt(b,p,p);}
  public static byte[] Rebase(byte[] payload,int p,int attractionFrame,int attractionPickup){Bin.Require(payload!=null&&payload.Length==Size,"Boost allocation size differs.");int old=0x1e0000+Bin.U16(payload,Settings+10);return Build(p,ReadAt(payload,0,old),attractionFrame,attractionPickup);}
  public static byte[] Rebase(byte[] payload,int p){Bin.Require(payload!=null&&payload.Length==Size,"Boost allocation size differs.");int old=0x1e0000+Bin.U16(payload,Settings+10);return Build(p,ReadAt(payload,0,old),Continuation(payload,0,12),Continuation(payload,0,14));}
 }
}
