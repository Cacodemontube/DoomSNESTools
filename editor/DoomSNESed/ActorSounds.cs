using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public enum ActorVoice {None=0xfeff,Noway=0xfe00,PlayerPain=0xfe08,PlayerDeath=0xfe29,FormerHumanAlert=0xd7b0,FormerHumanPain=0xd7c2,FormerHumanDeath=0xd7c8,ImpAlert=0xd7ce,DemonAlert=0xd7d4,CacodemonAlert=0xd7e0,MonsterPain=0xd81c,BaronBossDeath=0xd822}
 public static class ActorSounds {
  public static bool Direct(int value){return Direct(value,107);}
  internal static bool Direct(int value,int count){Bin.Require(count>=107&&count<=120,"Invalid actor sound context.");return value>=0xfe00&&value<0xfe00+count;}
  public static WeaponEffect Attack(byte[] source,MarineActorProgram program,bool melee){return Attack(source,program,melee,107);}
  internal static WeaponEffect Attack(byte[] source,MarineActorProgram program,bool melee,int count){int value=Bin.U16(program.Bytes,melee?17:19);return (WeaponEffect)(value==(int)ActorVoice.None?-1:Direct(value,count)?value-0xfe00:EnemySounds.IsProgram(value)?EnemySounds.Effect(source,value,255):melee?20:25);}
  public static void SetAttack(MarineActorProgram program,bool melee,WeaponEffect effect){SetAttack(program,melee,effect,107);}
  internal static void SetAttack(MarineActorProgram program,bool melee,WeaponEffect effect,int count){Bin.Require(count>=107&&count<=120,"Invalid actor sound context.");int value=(int)effect;Bin.Require(value>=-1&&value<count,"Choose a valid native sound effect or None.");Bin.W16(program.Bytes,melee?17:19,value<0?(int)ActorVoice.None:0xfe00+value);}
  public static void Set(MarineActorProgram program,int offset,ActorVoice voice){Set(program,offset,voice,107);}
  internal static void Set(MarineActorProgram program,int offset,ActorVoice voice,int count){int value=(int)voice;Bin.Require(new[]{15,21,23}.Contains(offset)&&(value==(int)ActorVoice.None||Direct(value,count)||EnemySounds.IsProgram(value)),"Choose a valid native actor voice.");Bin.W16(program.Bytes,offset,value);}
  public static void MarineDefaults(MarineActorProgram program){Set(program,15,ActorVoice.Noway);Set(program,21,ActorVoice.PlayerPain);Set(program,23,ActorVoice.PlayerDeath);}
 }
 internal static class ActorSoundCode {
  internal const int Kind=40,Hook=0x573c,Size=128,Queue=0xd74a;
  internal static readonly byte[] Native={0xa0,0,0x3f,0xdf,0x23,0x1e,0xde,0xef,0xde,0x61,0x07,0xfa,0x13,0xef};
  internal static byte[] Bridge(int payload){return BridgeFor(payload,false);}
  // Version4 returns through bank0 before testing Z: the silent path skips
  // the queue via its original JMP R11. R8 is restored in the bridge first.
  internal static byte[] BridgeFor(int payload,bool silence){Bin.Require(payload>=0x1f0010&&payload<=0x200000-Size,"Actor voice helper exceeds bank5F.");return new byte[]{0x28,0x14,0xf0,(byte)payload,(byte)(payload>>8),0xa8,0x5f,0x3d,0x98,1,0x24,0x18,(byte)(silence?9:1),(byte)(silence?0x30:1)};}
  static void Return(AutomapSectorPolygonCode.Code c){c.Emit(0x28,0x14);c.Word(0,0xd746);c.Emit(0xa8,0,0x3d,0x98,1);}
  internal static byte[] Build(int payload){return Build(payload,107);}
  internal static byte[] Build(int payload,int count){return Build(payload,count,false);}
  internal static byte[] Build(int payload,int count,bool silence){Bin.Require(count>=107&&count<=120,"Unsupported actor sound effect count.");Bridge(payload);var c=new AutomapSectorPolygonCode.Code(payload&65535);c.Emit(0x24,0x18);
   // R3 is the native table address minus one. FE00..FE6A instead encode a
   // direct native effect; R1 retains the distance-derived volume.
   c.Emit(0x23,0x10,0xd0,0xc0);c.Word(4,0xfe);c.Emit(0x3f,0x64);c.If(8,"legacy");
   // INC R4 below forces Z clear for audible returns: R4 is either FE or
   // the bounded sample count. The None comparison leaves Z set.
   c.Emit(0x23,0x10,0xd0,0x9e,0x20,0x13);if(silence){c.Word(4,255);c.Emit(0x23,0x3f,0x64);c.If(9,"silence");}c.Emit(0xa4,(byte)count,0x23,0x3f,0x64);c.If(6,"invalid");c.Jump("direct");c.Mark("invalid");c.Emit(0xa3,0);c.Mark("direct");c.Emit(0xa0,0,0x3f,0xdf);if(silence)c.Emit(0xd4);Return(c);
   c.Mark("legacy");c.Emit(Native);if(silence)c.Emit(0xd4);Return(c);if(silence){c.Mark("silence");c.Emit(0xa0,0,0x3f,0xdf);Return(c);}c.Finish();Bin.Require(c.Bytes.Count<=112,"Actor sound helper exceeds its reservation: "+c.Bytes.Count+".");while(c.Bytes.Count<Size)c.Emit(1);var bytes=c.Bytes.ToArray();Buffer.BlockCopy(System.Text.Encoding.ASCII.GetBytes("DSTSND01"),0,bytes,112,8);Bin.W16(bytes,120,silence?4:count==107?1:2);for(int i=122;i<Size;i++)bytes[i]=0;if(count!=107||silence)Bin.W16(bytes,122,count);return bytes;
  }
  internal static int Count(byte[] bytes,int payload){Bin.Require(bytes!=null&&payload>=0&&payload<=bytes.Length-Size,"Truncated actor sound helper.");int version=Bin.U16(bytes,payload+120),count=version==1?107:Bin.U16(bytes,payload+122);Bin.Require(version==1||version==2&&count>107&&count<=120||version==4&&count>=107&&count<=120,"Unsupported actor sound helper version/count.");return count;}
  internal static EngineBlob Find(byte[] rom){if(RomLayout.SourceBuilt(rom)||Bin.Matches(rom,Hook,Native))return null;if(rom[Hook]!=0x28||rom[Hook+1]!=0x14||rom[Hook+2]!=0xf0||rom[Hook+5]!=0xa8||rom[Hook+6]!=0x5f)return null;int payload=0x1f0000+Bin.U16(rom,Hook+3),address=payload-16;Bin.Require((Bin.U16(rom,payload+120)!=4||Bin.Matches(rom,0x577a,new byte[]{0x9b,1})&&rom[0x574a]==0x23)&&Bin.Matches(rom,Hook,BridgeFor(payload,Bin.U16(rom,payload+120)==4))&&Bin.Matches(rom,address,EngineStorage.Wrap(Build(payload,Count(rom,payload),Bin.U16(rom,payload+120)==4),Kind,31)),"Actor voice helper ownership differs.");return new EngineBlob{InitialAddress=address,RequiredBank=31,Kind=Kind,Data=Bin.Slice(rom,address,Size+16),Pointers=new[]{Hook+3}};}
  internal static void Apply(Rom rom,byte[] target,List<Section> free){bool stepSound=SteppedEnemySettings.NeedsSound(rom);var direct=(rom.Project.ActorDraft==null?Enumerable.Empty<ActorDraftEntry>():rom.Project.ActorDraft.Actors).SelectMany(a=>new[]{15,17,19,21,23}.Select(p=>Bin.U16(a.Program.Bytes,p))).Concat(RomLayout.SourceBuilt(rom.Bytes)?Enumerable.Empty<int>():EnemyEngine.Enemies.SelectMany(e=>new[]{15,17,19,21,23}.Select(offset=>Bin.U16(target,e.Address+offset)))).Concat(NativeProjectileCatalog.SoundSelectors(target)).Where(v=>v>=0xfe00&&v<0xff00).ToArray();if(direct.Length==0&&!stepSound&&!ActorFollowupExport.DraftNeeds(rom))return;var catalog=AddedSoundCatalog.Find(target);int count=catalog==null?107:107+catalog.Sounds.Length;Bin.Require(direct.All(v=>v==(int)ActorVoice.None||v<0xfe00+count),"Actor voice references a sound outside the installed catalog.");bool silence=direct.Contains((int)ActorVoice.None);if(silence)Bin.Require(Bin.Matches(target,0x577a,new byte[]{0x9b,1})&&target[0x574a]==0x23,"Native silent sound return differs.");var existing=Find(target);if(existing!=null){silence|=Bin.U16(existing.Data,136)==4;if(Count(existing.Data,16)!=count||silence&&Bin.U16(existing.Data,136)!=4){var updated=EngineStorage.Wrap(Build(existing.InitialAddress+16,count,silence),Kind,31);Buffer.BlockCopy(updated,0,target,existing.InitialAddress,updated.Length);var retained=Find(target);Bin.Require(retained!=null,"Updated actor sound dispatcher did not reopen.");rom.EngineBlocks.RemoveAll(block=>block.Kind==Kind);rom.EngineBlocks.Add(retained);rom.Budget.EnginePatched++;EngineStorage.AccountRetained(rom,target);}return;}Bin.Require(Bin.Matches(target,Hook,Native),"The ROM uses an unsupported custom native sound dispatcher.");if(!free.Any(s=>(s.Start>>16)==31&&s.Size>=Size+16)){bool compact=rom.Project.CompactAssets;rom.Project.CompactAssets=true;try{Bin.Require(EngineBankReservation.TryPack(rom,target,free,new[]{Size+16},new[]{31}),"Marine voice support needs144bytes in bank5F. "+rom.Budget.EnginePackingError);}finally{rom.Project.CompactAssets=compact;}}
   EngineStorage.Allocate(rom,target,free,Build(0x1f0010,count,silence),Kind,31,Hook+3);EngineStorage.AccountRetained(rom,target);
  }
  internal static void Rebase(EngineBlob blob,byte[] target,int address){int payload=address+16;byte[] data=EngineStorage.Wrap(Build(payload,Count(blob.Data,16),Bin.U16(blob.Data,136)==4),Kind,31);Buffer.BlockCopy(data,0,blob.Data,0,data.Length);Buffer.BlockCopy(data,0,target,address,data.Length);Buffer.BlockCopy(BridgeFor(payload,Bin.U16(blob.Data,136)==4),0,target,Hook,Native.Length);}
 }
}





