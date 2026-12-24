using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 public static class WeaponFireBob {
  public const string Key="player.weaponBob.firing";
  public static EngineBlob Blob(byte[] bytes){return EngineStorage.Owned(bytes).SingleOrDefault(b=>b.Kind==EngineStorage.WeaponFireBobKind&&b.Pointers.Length>0);}
  public static void VerifyContext(byte[] bytes){
   WeaponBob.Verify(bytes);int cycle=bytes[0x67d]+1;
   Bin.Require(Bin.Matches(bytes,0x679,WeaponFireBobCode.NativeSway(cycle,WeaponBob.OriginalInverted(bytes))),"Unmapped native weapon sway routine.");
   byte[] dispatch={0x3d,0xa0,0x2e,0xe0,0x0b,2,0xd0,0x40,0x3e,0xa0,0xe8,0x3d,0xa0,0xce,0xa8,0,0x3d,0x98,1};
   Bin.Require(Bin.Matches(bytes,0x566,dispatch)&&Bin.Matches(bytes,0x561f,new byte[]{0x3d,0xa7,0xf7,0x3d,0xa5,4}),"Unmapped weapon/sector task register boundary.");
  }
  public static bool Original(byte[] bytes){VerifyContext(bytes);if(Bin.Matches(bytes,WeaponFireBobCode.Hook,WeaponFireBobCode.Native))return false;var blob=Blob(bytes);Bin.Require(blob!=null,"Unknown firing-bob bridge or allocation.");var values=WeaponFireBobCode.Read(bytes,blob.InitialAddress+16);Bin.Require(values[1]==bytes[0x67d]+1&&values[2]==(WeaponBob.OriginalInverted(bytes)?1:0),"Ready/firing bob cycles disagree.");return values[0]!=0;}
  public static bool Get(EngineSettings settings,byte[] bytes){bool original=Original(bytes);int value;if(settings.Values==null||!settings.Values.TryGetValue(Key,out value))return original;Bin.Require(value==0||value==1,"Invalid firing-bob setting.");return value!=0;}
  public static void Set(EngineSettings settings,byte[] bytes,bool enabled){bool original=Original(bytes);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(enabled==original)settings.Values.Remove(Key);else settings.Values[Key]=enabled?1:0;}
  public static bool Live(byte[] bytes,int p){WeaponFireBobCode.Read(bytes,p);return Bin.Matches(bytes,WeaponFireBobCode.Hook,WeaponFireBobCode.Bridge(p));}
  static bool AddedWeapons(Rom rom){return rom.Project.Engine!=null&&rom.Project.Engine.Weapons!=null&&rom.Project.Engine.Weapons.Entries.Count>0||AdditionalWeaponCatalog.Find(rom.Bytes)!=null;}
  public static bool NeedsProfileUpgrade(Rom rom){if(RomLayout.SourceBuilt(rom.Bytes)||!(rom.Project.RetailAssets||rom.Project.CampaignSlots!=null||rom.Project.PackedLevelAssets))return false;var prior=Blob(rom.Bytes);return prior==null?WeaponBob.OriginalInverted(rom.Bytes):WeaponFireBobCode.ReadConfig(rom.Bytes,prior.InitialAddress+16)[4]<(AddedWeapons(rom)?3:2);}
  public static void Apply(Rom rom,byte[] target,List<Section> free){
   bool flag=rom.Project.Engine.Values.ContainsKey(Key),cycle=rom.Project.Engine.Values.ContainsKey(WeaponBob.CycleKey),invert=rom.Project.Engine.Values.ContainsKey(WeaponBob.InvertKey),axis=rom.Project.Engine.Values.ContainsKey(WeaponBob.AxesKey);if(!flag&&!cycle&&!invert&&!axis&&!NeedsProfileUpgrade(rom))return;
   var baseline=Blob(rom.Bytes);var prior=Blob(target);int version=baseline==null?0:WeaponFireBobCode.ReadConfig(rom.Bytes,baseline.InitialAddress+16)[4];bool enabled=Get(rom.Project.Engine,rom.Bytes),inverted=WeaponBob.Inverted(rom.Project.Engine,rom.Bytes);int axes=(int)WeaponBob.Axes(rom.Project.Engine,rom.Bytes);bool profile=flag||NeedsProfileUpgrade(rom)||inverted||axes!=3||version!=0;if(!enabled&&!profile&&prior==null)return;
   bool bankAware=AddedWeapons(rom)||version>=3;int length=enabled||prior!=null&&prior.Data.Length>=144?(bankAware?176:160):(bankAware?112:96);byte[] payload=profile?(bankAware?WeaponFireBobCode.BuildBankProfile(enabled,target[0x67d]+1,inverted,axes,length):WeaponFireBobCode.BuildProfile(enabled,target[0x67d]+1,inverted,axes,length)):WeaponFireBobCode.Build(enabled,target[0x67d]+1,inverted);byte[] data=EngineStorage.Wrap(payload,EngineStorage.WeaponFireBobKind,31);
   int address=prior!=null&&prior.Data.Length==data.Length?prior.InitialAddress:-1;
   if(prior!=null&&address<0){Array.Clear(target,prior.InitialAddress,prior.Data.Length);Buffer.BlockCopy(WeaponFireBobCode.Native,0,target,WeaponFireBobCode.Hook,WeaponFireBobCode.Native.Length);free.Add(new Section{Start=prior.InitialAddress,Size=prior.Data.Length});rom.EngineBlocks.RemoveAll(b=>b.Kind==EngineStorage.WeaponFireBobKind);}
   if(address<0){if(!free.Any(candidate=>(candidate.Start>>16)==31&&candidate.Start+candidate.Size<=0x200000&&candidate.Size>=data.Length))Bin.Require(EngineBankReservation.TryPackWorld(rom,target,free,new[]{data.Length},new[]{31}),"Weapon bobbing needs "+data.Length+" bytes in bank5F. "+rom.Budget.EnginePackingError);var span=free.Where(s=>(s.Start>>16)==31&&s.Start+s.Size<=0x200000&&s.Size>=data.Length).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(span!=null,"Weapon bobbing cannot fit its native ROM bank.");address=span.Start;span.Start+=data.Length;span.Size-=data.Length;}
   Buffer.BlockCopy(data,0,target,address,data.Length);var blob=new EngineBlob{InitialAddress=address,RequiredBank=31,Kind=EngineStorage.WeaponFireBobKind,Data=data,Pointers=new[]{WeaponFireBobCode.Hook+1}};rom.EngineBlocks.RemoveAll(b=>b.Kind==EngineStorage.WeaponFireBobKind);rom.EngineBlocks.Add(blob);blob.Relocate(rom,target,address);EngineStorage.AccountRetained(rom,target);
  }
 }
}






