using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development installer. All context/payload checks finish before the first
 // write. Allocation ownership and converter export integration follow later.
 public static class PlayerBoostHooks {
  sealed class Patch {public int Address;public byte[] Bytes;public Patch(int address,byte[] bytes){Address=address;Bytes=bytes;}}
  static void Copy(byte[] rom,int at,byte[] bytes){Buffer.BlockCopy(bytes,0,rom,at,bytes.Length);}
  // Import/export validation, not a per-property UI getter: normalize only the
  // known replaced sites in a private copy, then regenerate and compare all ROM
  // bytes. Unchanged native contexts are checked by the same installer.
  internal static byte[] NativeHooks(byte[] rom,int p){
   PlayerBoostProgramCode.Read(rom,p);var original=(byte[])rom.Clone();
   Copy(original,PlayerBoostMovementCode.Hook,new byte[]{0xf0,0x2f,0xa4,0x94,0xff,0x81,0x92,1});Copy(original,PlayerBoostMovementCode.ReturnHook,new byte[8]);
   Copy(original,PlayerBoostProjectileTagCode.Hook,new byte[]{0x94,0xff,0x3d,0x8d,1,0xa0,0,0x3f});Copy(original,PlayerBoostProjectileTagCode.ReturnHook,new byte[8]);
   var random=new byte[10];Buffer.BlockCopy(PlayerBoostHitscanCode.Random,0,random,0,10);Copy(original,PlayerBoostHitscanCode.Hook,random);Copy(original,PlayerBoostHitscanCode.ReturnHook,new byte[14]);
   Copy(original,PlayerBoostSplashQueueCode.Hook,new byte[]{0x37,0xd7,0xd7,0xbc,0x3e,0x58,0x40,0x37,0xd7,0xd7,0xbc});Copy(original,PlayerBoostSplashQueueCode.ReturnHook,new byte[6]);
   int frame=Bin.U16(rom,p+PlayerBoostProgramCode.Settings+12),pickup=Bin.U16(rom,p+PlayerBoostProgramCode.Settings+14);
   if(frame==0){var handoff=new byte[17];Buffer.BlockCopy(PickupMagnetFrameCode.NativeHandoff,0,handoff,9,8);Copy(original,PickupMagnetFrameCode.Hook-9,handoff);Copy(original,PickupMagnetCollectCode.Hook,PickupMagnetCollectCode.Native);}
   else{Copy(original,PickupMagnetFrameCode.Hook-9,PickupMagnetFrameCode.Bridge(0x1e0000+frame));Copy(original,PickupMagnetCollectCode.Hook,PickupMagnetCollectCode.Bridge(0x1e0000+pickup));}
   return original;
  }
  public static void ValidateInstalled(byte[] rom,int p){var original=NativeHooks(rom,p);Install(original,p);Bin.Require(Bin.Matches(rom,0,original),"Installed boost hook set differs from the verified program.");}
  internal static int CopyInstalledHooks(byte[] from,byte[] to,int p){
   ValidateInstalled(EnemyBlastAllocation.LegacyBoostImage(from,p),p);int[,] ranges={{0x1a30,17},{0x2c5e,27},{0x3fa,8},{0xa2f,8},{0xba9,8},{0xc01,8},{0x11d7,10},{0xd60,14},{0x10de,11},{0xda6,6},{PickupRewardsCode.Hook,PickupRewardsCode.Native.Length}};int changed=0;
   for(int row=0;row<ranges.GetLength(0);row++)for(int i=0;i<ranges[row,1];i++){int at=ranges[row,0]+i;if(to[at]!=from[at])changed++;to[at]=from[at];}return changed;
  }
  // The caller has already placed/rebased the external attraction allocation.
  // Validate old links first, then publish both new continuations together.
  public static void UpdateAttraction(byte[] rom,int p,int frame,int pickup){
   ValidateInstalled(rom,p);var staged=NativeHooks(rom,p);byte[] payload=PlayerBoostProgramCode.Rebase(Bin.Slice(rom,p,PlayerBoostProgramCode.Size),p,frame,pickup);Copy(staged,p,payload);
   if(frame==0){var handoff=new byte[17];Buffer.BlockCopy(PickupMagnetFrameCode.NativeHandoff,0,handoff,9,8);Copy(staged,PickupMagnetFrameCode.Hook-9,handoff);Copy(staged,PickupMagnetCollectCode.Hook,PickupMagnetCollectCode.Native);}
   else{Copy(staged,PickupMagnetFrameCode.Hook-9,PickupMagnetFrameCode.Bridge(frame));Copy(staged,PickupMagnetCollectCode.Hook,PickupMagnetCollectCode.Bridge(pickup));}
   Install(staged,p);ValidateInstalled(staged,p);Buffer.BlockCopy(staged,0,rom,0,rom.Length);
  }
  // Caller must reserve the destination and reclaim the old allocation. Work
  // in a private staging copy; update owned reward callback before committing.
  public static void Relocate(byte[] rom,int oldAddress,int newAddress){
   ValidateInstalled(rom,oldAddress);byte[] payload=PlayerBoostProgramCode.Rebase(Bin.Slice(rom,oldAddress,PlayerBoostProgramCode.Size),newAddress);var staged=NativeHooks(rom,oldAddress);
   var rewards=PickupRewards.Blob(rom);
   Bin.Require(rewards!=null||Bin.Matches(rom,PickupRewardsCode.Hook,PickupRewardsCode.Native),"Cannot relocate boosts with an unowned pickup dispatcher.");
   if(rewards!=null){
    Bin.Require(newAddress+payload.Length<=rewards.InitialAddress||newAddress>=rewards.InitialAddress+rewards.Data.Length,"Boost destination overlaps pickup rewards.");
    int rp=rewards.InitialAddress+16;int[,] rows=PickupRewardsCode.Read(rom,rp);int[] caps=new int[4];for(int i=0;i<4;i++)caps[i]=Bin.U16(rom,rp+PickupRewardsCode.Caps+i*2);
    int version=Bin.U16(rom,rp+PickupRewardsCode.Caps+10),callback=version<3?0:0x1e0000+Bin.U16(rom,rp+PickupRewardsCode.Caps+12);
    if(callback==oldAddress+PlayerBoostProgramCode.Eligibility)callback=newAddress+PlayerBoostProgramCode.Eligibility;
    else Bin.Require(callback<oldAddress||callback>=oldAddress+PlayerBoostProgramCode.Size,"Unknown callback into old boost allocation.");
    Copy(staged,rp,PickupRewardsCode.Build(rp,rows,caps,version%2==0,callback));
   }
   Copy(staged,newAddress,payload);Install(staged,newAddress);ValidateInstalled(staged,newAddress);Buffer.BlockCopy(staged,0,rom,0,rom.Length);
  }
  public static int Install(byte[] rom,int p){
   PlayerBoostProgramCode.Read(rom,p);
   PlayerBoostMovementCode.ValidateLayout(rom);PlayerBoostProjectileTagCode.ValidateLayout(rom);PlayerBoostHitscanCode.ValidateLayout(rom);PlayerBoostSplashQueueCode.ValidateLayout(rom);
   PickupMagnetFrameCode.ValidateContext(rom);PickupMagnetCollectCode.ValidateContext(rom);
   int frame=Bin.U16(rom,p+PlayerBoostProgramCode.Settings+12),pickup=Bin.U16(rom,p+PlayerBoostProgramCode.Settings+14);
   if(frame==0){PickupMagnetFrameCode.ValidateLayout(rom);PickupMagnetCollectCode.ValidateLayout(rom);}
   else{
    frame+=0x1e0000;pickup+=0x1e0000;PickupMagnetProgramCode.Read(rom,frame);
    Bin.Require(pickup==frame+PickupMagnetProgramCode.Collection&&Bin.Matches(rom,PickupMagnetFrameCode.Hook-9,PickupMagnetFrameCode.Bridge(frame))&&Bin.Matches(rom,PickupMagnetCollectCode.Hook,PickupMagnetCollectCode.Bridge(pickup)),"Attraction hooks do not match boost continuations.");
   }
   var patches=new List<Patch>{
    new Patch(PickupMagnetFrameCode.Hook-9,PickupMagnetFrameCode.Bridge(p+PlayerBoostProgramCode.Frame)),
    new Patch(PickupMagnetCollectCode.Hook,PickupMagnetCollectCode.Bridge(p+PlayerBoostProgramCode.Pickup)),
    new Patch(PlayerBoostMovementCode.Hook,PlayerBoostMovementCode.Bridge(p+PlayerBoostProgramCode.Movement)),
    new Patch(PlayerBoostMovementCode.ReturnHook,PlayerBoostMovementCode.ReturnBridge(p+PlayerBoostProgramCode.Movement)),
    new Patch(PlayerBoostProjectileTagCode.Hook,PlayerBoostProjectileTagCode.Bridge(p+PlayerBoostProgramCode.Projectile)),
    new Patch(PlayerBoostProjectileTagCode.ReturnHook,PlayerBoostProjectileTagCode.ReturnBridge()),
    new Patch(PlayerBoostHitscanCode.Hook,PlayerBoostHitscanCode.Bridge(p+PlayerBoostProgramCode.Damage)),
    new Patch(PlayerBoostHitscanCode.ReturnHook,PlayerBoostHitscanCode.ReturnBridge()),
    new Patch(PlayerBoostSplashQueueCode.Hook,PlayerBoostSplashQueueCode.Bridge(p+PlayerBoostProgramCode.Queue)),
    new Patch(PlayerBoostSplashQueueCode.ReturnHook,PlayerBoostSplashQueueCode.ReturnBridge())
   };
   foreach(var patch in patches)Bin.Require(patch.Address>=0&&patch.Address<=rom.Length-patch.Bytes.Length,"Boost hook outside ROM.");
   int changed=0;foreach(var patch in patches)for(int i=0;i<patch.Bytes.Length;i++){if(rom[patch.Address+i]!=patch.Bytes[i])changed++;rom[patch.Address+i]=patch.Bytes[i];}return changed;
  }
 }
}
