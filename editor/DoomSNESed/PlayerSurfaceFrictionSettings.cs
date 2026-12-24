using System;using System.Linq;using System.Collections.Generic;using System.Globalization;
namespace DoomSNESed {
 public static class PlayerSurfaceFrictionSettings {
  const string Prefix="player.surface.retention.";
  public static string Key(int color){Bin.Require(color>=0&&color<=255,"Surface color must be 0..255.");return Prefix+color.ToString(CultureInfo.InvariantCulture);}
  public static bool Resolve(string key){int color;return key!=null&&key.StartsWith(Prefix,StringComparison.Ordinal)&&int.TryParse(key.Substring(Prefix.Length),out color)&&color>=0&&color<=255&&key==Key(color);}
  public static int Get(EngineSettings settings,byte[] bytes,int color){string key=Key(color);int value;var current=PlayerSurfaceFrictionAllocation.Find(bytes);if(current==null){PlayerMomentum.Verify(bytes);PlayerSurfaceLookupCode.VerifyRetail(bytes);}int result=settings.Values!=null&&settings.Values.TryGetValue(key,out value)?value:current==null?-1:current.Coefficients[color];Bin.Require(result>=-1&&result<=32767,"Surface retention must be inherit or0..32767.");return result;}
  public static void Set(EngineSettings settings,byte[] bytes,int color,int value){Bin.Require(value>=-1&&value<=32767,"Surface retention must be inherit or0..32767.");int original=Get(new EngineSettings(),bytes,color);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(value==original)settings.Values.Remove(Key(color));else settings.Values[Key(color)]=value;}
  public static void Apply(Rom rom,byte[] target,List<Section> free){
   var settings=rom.Project.Engine;if(settings==null||settings.Values==null||!settings.Values.Keys.Any(Resolve))return;
   var original=PlayerSurfaceFrictionAllocation.Find(rom.Bytes);if(original==null){PlayerMomentum.Verify(rom.Bytes);PlayerSurfaceLookupCode.VerifyRetail(rom.Bytes);}var rules=original==null?Enumerable.Repeat(-1,256).ToArray():(int[])original.Coefficients.Clone();foreach(var item in settings.Values.Where(v=>Resolve(v.Key))){Bin.Require(item.Value>=-1&&item.Value<=32767,"Invalid surface retention.");rules[int.Parse(item.Key.Substring(Prefix.Length),CultureInfo.InvariantCulture)]=item.Value;}var current=PlayerSurfaceFrictionAllocation.Find(target);if(current==null&&rules.All(v=>v<0))return;
   int moving=PlayerMomentum.Get(settings,rom.Bytes,PlayerMomentum.RetentionKey),coasting=PlayerCoasting.Get(settings,rom.Bytes,false);bool separate=PlayerCoasting.Get(settings,rom.Bytes,true)!=0;
   int size=PlayerSurfaceFrictionAllocation.Encode(0x1f0010,moving,coasting,separate,rules).Length;
   Func<Section,bool> fit=s=>s.Start>=0x1f0000&&s.Start+size<=0x200000&&s.Size>=size;
   if((current==null||size>current.Size)&&!free.Any(fit)){EngineBankReservation.TryPack(rom,target,free,new[]{size},new[]{31});current=PlayerSurfaceFrictionAllocation.Find(target);}
   Section space=null;int destination;if(current!=null&&size<=current.Size)destination=current.Address;else{space=free.Where(fit).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(space!=null,"Surface rules need "+size+" contiguous bytes in ROM bank 1F. Free campaign map space or reduce assets; maps will not be removed automatically.");destination=space.Start;}
   var legacy=PlayerCoasting.Blob(target);byte[] data=PlayerSurfaceFrictionAllocation.Encode(destination,moving,coasting,separate,rules);var staged=(byte[])target.Clone();
   if(space!=null)Bin.Require(Enumerable.Range(destination,size).All(i=>staged[i]==255),"Surface rule allocation is occupied.");
   if(current!=null)for(int i=0;i<current.Size;i++)staged[current.Address+i]=255;if(legacy!=null)for(int i=0;i<legacy.Data.Length;i++)staged[legacy.InitialAddress+i]=255;
   Buffer.BlockCopy(data,0,staged,destination,data.Length);byte[] bridge=PlayerSurfaceFrictionAllocation.Bridge(destination);Buffer.BlockCopy(bridge,0,staged,PlayerCoastingCode.Hook,bridge.Length);Bin.W16(staged,0x416,moving);PlayerSurfaceFrictionAllocation.Read(staged,destination);PlayerMomentum.Verify(staged);
   if(space!=null){space.Start+=size;space.Size-=size;}if(current!=null){if(destination!=current.Address)free.Add(new Section{Start=current.Address,Size=current.Size});else if(size<current.Size)free.Add(new Section{Start=destination+size,Size=current.Size-size});}if(legacy!=null)free.Add(new Section{Start=legacy.InitialAddress,Size=legacy.Data.Length});
   rom.EngineBlocks.RemoveAll(b=>b.Kind==PlayerSurfaceFrictionAllocation.Kind||b.Kind==EngineStorage.CoastingKind);
   rom.Budget.EngineAllocated+=size-(current==null?0:current.Size)-(legacy==null?0:legacy.Data.Length);
   for(int i=0;i<target.Length;i++)if(target[i]!=staged[i])rom.Budget.EnginePatched++;Buffer.BlockCopy(staged,0,target,0,target.Length);
  }
 }
}
