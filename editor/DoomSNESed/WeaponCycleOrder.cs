using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 public static class WeaponCycleOrder {
  public const string Key="controls.weaponCycle.order";
  public static int Encode(int[] order){int value=0;order=WeaponCycleOrderCode.Normalize(order);for(int i=0;i<8;i++)value|=order[i]<<(i*3);return value;}
  public static int[] Decode(int value){Bin.Require(value>=0&&value<0x1000000,"Invalid packed weapon order.");var order=Enumerable.Range(0,8).Select(i=>(value>>(i*3))&7).ToArray();Bin.Require(WeaponCycleOrderCode.Normalize(order).SequenceEqual(order),"Weapon order is not canonical.");return order;}
  public static int[] Original(byte[] bytes){
   Bin.Require(!RomLayout.SourceBuilt(bytes),"Weapon cycle mappings for relocated engines are not verified.");
   byte[] prologue={0xf1,0xd9,1,0x11,0x3d,0x41,0xa0,0x5c,0x3f,0xdf,0xf0,0x3b,0x0b,0x3d,0xa2,0xf2,0x1e,0x52,0xef};
   byte[] cpuPrologue={0xad,0,7,0xf0,0x1e,0xae,0x12,7,0xaf,0xd9,1,0x70,0x85,0};
   Bin.Require(Bin.Matches(bytes,0x329,prologue)&&Bin.Matches(bytes,0x1fa7d6,cpuPrologue),"Unmapped weapon-cycle ownership prologue.");
   var weapons=AdditionalWeaponCatalog.Find(bytes);if(weapons!=null)return weapons.Project.Order.Where(slot=>slot<8).ToArray();
   if(Bin.Matches(bytes,WeaponCycleOrderCode.Hook,WeaponCycleOrderCode.Native)&&Bin.Matches(bytes,WeaponCycleOrderCode.CpuHook,WeaponCycleOrderCode.CpuNative))return Enumerable.Range(0,8).ToArray();
   var blob=EngineStorage.Owned(bytes).SingleOrDefault(v=>v.Kind==EngineStorage.WeaponCycleKind&&v.Pointers.Length==2);Bin.Require(blob!=null,"Unknown weapon-cycle bridges or allocation.");return WeaponCycleOrderCode.Read(bytes,blob.InitialAddress+16);
  }
  public static int[] Get(EngineSettings settings,byte[] bytes){var baseline=Original(bytes);int value;return settings.Values!=null&&settings.Values.TryGetValue(Key,out value)?Decode(value):baseline;}
  public static void Set(EngineSettings settings,byte[] bytes,int[] order){order=WeaponCycleOrderCode.Normalize(order);var baseline=Original(bytes);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(order.SequenceEqual(baseline))settings.Values.Remove(Key);else settings.Values[Key]=Encode(order);}
  public static bool Live(byte[] bytes,int p){WeaponCycleOrderCode.Read(bytes,p);return Bin.Matches(bytes,WeaponCycleOrderCode.Hook,WeaponCycleOrderCode.Bridge(p))&&Bin.Matches(bytes,WeaponCycleOrderCode.CpuHook,WeaponCycleOrderCode.CpuBridge(p));}
  public static void Apply(Rom rom,byte[] target,List<Section> free){int value;if(!rom.Project.Engine.Values.TryGetValue(Key,out value))return;Original(rom.Bytes);var weapons=rom.Project.Engine.Weapons;if(weapons!=null&&weapons.Entries.Count>0){var stock=Decode(value);int index=0;weapons.Order=weapons.Order.Select(slot=>slot<8?stock[index++]:slot).ToArray();return;}EngineStorage.Allocate(rom,target,free,WeaponCycleOrderCode.Build(0x1f0010,Decode(value)),EngineStorage.WeaponCycleKind,31,WeaponCycleOrderCode.Hook+3,WeaponCycleOrderCode.CpuHook+1);}
 }
}
