using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 public static class PlayerCoasting {
  public const string EnabledKey="player.movement.separateCoasting",RetentionKey="player.movement.coastRetention";
  public static bool Resolve(string k){return k==EnabledKey||k==RetentionKey;}
  public static EngineBlob Blob(byte[] b){return EngineStorage.Owned(b).FirstOrDefault(v=>v.Kind==EngineStorage.CoastingKind&&v.Pointers.Length>0);}
  public static int[] Original(byte[] b){var surface=PlayerSurfaceFrictionAllocation.Find(b);if(surface!=null)return new[]{surface.Moving,surface.Coasting,surface.Separate?1:0};var blob=Blob(b);return blob==null?new[]{Bin.U16(b,0x416),Bin.U16(b,0x416),0}:PlayerCoastingCode.Read(b,blob.InitialAddress+16);}
  public static int Get(EngineSettings s,byte[] b,bool enabled){PlayerMomentum.Verify(b);int v;return s.Values!=null&&s.Values.TryGetValue(enabled?EnabledKey:RetentionKey,out v)?v:Original(b)[enabled?2:1];}
  public static void Set(EngineSettings s,byte[] b,bool enabled,int v){PlayerMomentum.Verify(b);Bin.Require(v>=0&&v<=(enabled?1:32767),"Invalid coasting parameter.");if(s.Values==null)s.Values=new Dictionary<string,int>();string k=enabled?EnabledKey:RetentionKey;if(v==Original(b)[enabled?2:1])s.Values.Remove(k);else s.Values[k]=v;}
  public static void Apply(Rom rom,byte[] target,List<Section> free){bool changed=rom.Project.Engine.Values.Keys.Any(Resolve),movingChanged=rom.Project.Engine.Values.ContainsKey(PlayerMomentum.RetentionKey);
   var surface=PlayerSurfaceFrictionAllocation.Find(rom.Bytes);if(surface!=null){if(changed||movingChanged)PlayerSurfaceFrictionAllocation.ApplyGlobalProfile(rom,target,PlayerMomentum.Get(rom.Project.Engine,rom.Bytes,PlayerMomentum.RetentionKey),Get(rom.Project.Engine,rom.Bytes,false),Get(rom.Project.Engine,rom.Bytes,true)!=0);return;}
   if(rom.Project.Engine.Values.Keys.Any(PlayerSurfaceFrictionSettings.Resolve))return;
   var prior=Blob(rom.Bytes);if(!changed&&!(movingChanged&&prior!=null))return;PlayerMomentum.Verify(rom.Bytes);bool enabled=Get(rom.Project.Engine,rom.Bytes,true)!=0;if(!enabled&&prior==null)return;int moving=PlayerMomentum.Get(rom.Project.Engine,rom.Bytes,PlayerMomentum.RetentionKey),coasting=Get(rom.Project.Engine,rom.Bytes,false);EngineStorage.Allocate(rom,target,free,PlayerCoastingCode.Build(moving,coasting,enabled),EngineStorage.CoastingKind,31,PlayerCoastingCode.Hook+3);}
 }
}
