using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public static class SculpturedIntroSettings {
  public const string Key="screens.sculpturedLogo.show",SoundKey="screens.sculpturedLogo.sound";
  public static void Check(byte[] rom){Bin.Require(!RomLayout.SourceBuilt(rom),"Sculptured intro mappings for relocated source engines are not verified.");Bin.Require(Bin.Matches(rom,0xeffdf,new byte[]{0x22,0x70,0xf5,0x5f})&&Bin.Matches(rom,0xeffe7,new byte[]{0x4c,0xee,0xff})&&Bin.Matches(rom,0x1fe033,new byte[]{0x86,8,0x85,10,0x85,1,0x84,0,0x48,0xab,0xb2,8,0xab,0xe8,0xe8,0x86,8,0xaa,0xda,0xfc,0x51,0xe0,0xfa,0x86}),"Native startup or decompressor context differs from the verified Sculptured intro layout.");Bin.Require(Bin.Matches(rom,SculpturedIntroAllocation.Hook,SculpturedIntroAllocation.Native)||SculpturedIntroAllocation.Find(rom)!=null,"Unknown modified startup hook.");}
  public static bool Get(EngineSettings settings,byte[] rom){Check(rom);var owned=SculpturedIntroAllocation.Find(rom);int value;if(settings!=null&&settings.Values!=null&&settings.Values.TryGetValue(Key,out value)){Bin.Require(value==0||value==1,"Sculptured intro must be enabled or disabled.");return value!=0;}return owned!=null&&owned.Enabled;}
  public static void Set(EngineSettings settings,byte[] rom,bool enabled){bool baseline=Get(new EngineSettings(),rom);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(enabled==baseline)settings.Values.Remove(Key);else settings.Values[Key]=enabled?1:0;}
  public static bool GetSound(EngineSettings settings,byte[] rom){
   Check(rom);int value;
   if(settings!=null&&settings.Values!=null&&settings.Values.TryGetValue(SoundKey,out value)){
    Bin.Require(value==0||value==1,"Sculptured logo sound must be enabled or disabled.");
    return value!=0;
   }
   var owned=SculpturedIntroAllocation.Find(rom);
   return owned!=null&&owned.Sound;
  }
  public static void SetSound(EngineSettings settings,byte[] rom,bool enabled){
   bool baseline=GetSound(null,rom);
   if(enabled){SculpturedIntroProgram.CheckSound(rom);Set(settings,rom,true);}
   if(settings.Values==null)settings.Values=new Dictionary<string,int>();
   if(enabled==baseline)settings.Values.Remove(SoundKey);else settings.Values[SoundKey]=enabled?1:0;
  }
  static bool Fits(Section span,int size,int bank){return span.Start>=0&&span.Start+size<=0x200000&&span.Size>=size&&(span.Start&65535)+size<=65536&&(bank<0||span.Start>>16==bank);}
  static int Take(List<Section> free,int size,int bank){var span=free.Where(s=>Fits(s,size,bank)).OrderBy(s=>bank<0&&s.Start>>16==31?1:0).ThenBy(s=>s.Size).FirstOrDefault();Bin.Require(span!=null,"Sculptured intro needs "+size+" native ROM bytes. Free map or asset space; no levels were removed automatically.");int address=span.Start;span.Start+=size;span.Size-=size;return address;}
  public static void Apply(Rom rom,byte[] target,List<Section> free){var settings=rom.Project.Engine;if(settings==null||settings.Values==null||(!settings.Values.ContainsKey(Key)&&!settings.Values.ContainsKey(SoundKey)))return;bool enabled=Get(settings,rom.Bytes),sound=GetSound(settings,rom.Bytes);if(enabled&&sound)SculpturedIntroProgram.CheckSound(rom.Bytes);var owner=SculpturedIntroAllocation.Find(target);if(!enabled&&owner==null)return;if(owner==null){
    int[] sizes={SculpturedIntroAllocation.CodeSize,SculpturedIntroAllocation.ArtSize},banks={31,-1};
    bool placed=EngineBankReservation.TryPack(rom,target,free,sizes,banks);
    if(!placed){
     BuildProgress.Step(74,"Fitting the Sculptured Software intro","Checking lossless wall and sprite column packing to keep the selected levels and recordings.");
     placed=EngineBankReservation.TryPackWorld(rom,target,free,sizes,banks);
    }
    Bin.Require(placed,"Sculptured intro needs "+(SculpturedIntroAllocation.CodeSize+SculpturedIntroAllocation.ArtSize)+" native ROM bytes. "+rom.Budget.EnginePackingError);owner=SculpturedIntroAllocation.Find(target);}int code=owner==null?Take(free,SculpturedIntroAllocation.CodeSize,31):owner.CodeAddress,art=owner==null?Take(free,SculpturedIntroAllocation.ArtSize,-1):owner.ArtAddress;byte[] program=SculpturedIntroAllocation.CodeData(code,art,enabled,sound),artwork=SculpturedIntroAllocation.ArtData(code,art);Action<int,byte[]> write=(at,data)=>{for(int i=0;i<data.Length;i++){if(rom.Bytes[at+i]!=data[i])rom.Budget.EnginePatched++;target[at+i]=data[i];}};write(code,program);write(art,artwork);rom.Budget.EnginePatched+=SculpturedIntroAllocation.Hooks(target,code,sound);rom.Budget.EngineAllocated+=program.Length+artwork.Length;rom.EngineBlocks.RemoveAll(b=>b.Kind==SculpturedIntroAllocation.CodeKind||b.Kind==SculpturedIntroAllocation.ArtKind);var installed=SculpturedIntroAllocation.Find(target);Bin.Require(installed!=null&&installed.Enabled==enabled&&installed.Sound==sound,"Sculptured intro installation did not validate.");rom.EngineBlocks.AddRange(installed.Blobs());}
 }
}
