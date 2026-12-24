using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public static class PlayerGravity {
  public const string Key="player.movement.gravityStep";
  static readonly byte[] Native={0xa6,0x10,0xb3,0x3d,0x9f,0x9e,0x4d,0x24,0xc0,0x16,0xc4};
  // No Owned() call here: inactive jump ownership validates this shared hook.
  public static int ReadStandalone(byte[] b){Bin.Require(b!=null&&b.Length>=0x200000,"Missing gravity ROM.");int p=0x1f0000+Bin.U16(b,PlayerGravityCode.Hook+3);Bin.Require(p>=0x1f0010&&p<=0x200000-PlayerGravityCode.Size&&Bin.Matches(b,PlayerGravityCode.Hook,PlayerGravityCode.Bridge(p)),"Unsupported standalone gravity bridge.");int h=p-16;Bin.Require(Bin.Matches(b,h,System.Text.Encoding.ASCII.GetBytes("DSTENG01"))&&Bin.U16(b,h+8)==EngineStorage.GravityKind&&Bin.U16(b,h+10)==PlayerGravityCode.Size&&Bin.U16(b,h+12)==31&&Bin.U16(b,h+14)==1,"Invalid standalone gravity ownership.");return PlayerGravityCode.Read(b,p);}
  static int Read(byte[] b){Bin.Require(!RomLayout.SourceBuilt(b),"Player gravity mapping for relocated engines is not verified.");byte[] prefix={0xef,0x3e,0x74,8,0x15},tail={0xb1,0x66,0x3f,0x62,6,2,0x20,0xb2,0x90,0x9b,1};Bin.Require(Bin.Matches(b,0x12b8,prefix)&&Bin.Matches(b,0x12c8,tail),"Native gravity context differs from mapped source.");if(Bin.Matches(b,PlayerGravityCode.Hook,Native))return 16;var jump=EngineStorage.Owned(b).FirstOrDefault(v=>v.Kind==EngineStorage.JumpKind&&v.Pointers.Length>0);if(jump!=null)return PlayerJumpProgramCode.Gravity(b,jump.InitialAddress+16);var blob=EngineStorage.Owned(b).FirstOrDefault(v=>v.Kind==EngineStorage.GravityKind&&v.Pointers.Length>0);Bin.Require(blob!=null,"Unsupported player gravity bridge.");return PlayerGravityCode.Read(b,blob.InitialAddress+16);}
  public static int Get(EngineSettings s,byte[] b){int original=Read(b),value;return s.Values!=null&&s.Values.TryGetValue(Key,out value)?value:original;}
  public static void Set(EngineSettings s,byte[] b,int value){int original=Read(b);Bin.Require(value>=-127&&value<=127,"Gravity step must be -127..127.");if(s.Values==null)s.Values=new Dictionary<string,int>();if(value==original)s.Values.Remove(Key);else s.Values[Key]=value;}
  public static void Apply(Rom rom,byte[] target,List<Section> free){
   bool changed=rom.Project.Engine.Values.ContainsKey(Key);var jump=EngineStorage.Owned(rom.Bytes).FirstOrDefault(b=>b.Kind==EngineStorage.JumpKind);bool enabled=rom.Project.Engine.Values.ContainsKey(PlayerJumpSettings.Key)?PlayerJumpSettings.Get(rom.Project.Engine,rom.Bytes):jump!=null;
   if(enabled||jump!=null||!changed)return;int value=Get(rom.Project.Engine,rom.Bytes);
   EngineStorage.Allocate(rom,target,free,PlayerGravityCode.Build(value),EngineStorage.GravityKind,31,PlayerGravityCode.Hook+3);
  }
 }
}
