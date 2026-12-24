using System;using System.Linq;using System.Runtime.InteropServices;
namespace DoomSNESed {
 // Immutable verified source context. Internal until normal Compile and the
 // property-grid catalog/compactor pipeline can preserve added sound ownership.
 internal sealed class VerifiedSoundAssignments {
  readonly byte[] source;readonly string[] names;readonly AddedSoundManifest catalog;
  internal int Count{get{return names.Length;}}
  internal string[] Labels{get{return (string[])names.Clone();}}
  internal VerifiedSoundAssignments(Rom rom){source=(byte[])rom.Bytes.Clone();catalog=AddedSoundCatalog.Find(source);names=Enum.GetValues(typeof(WeaponEffect)).Cast<WeaponEffect>().Select(e=>e.ToString()).Concat(catalog==null?new string[0]:catalog.Sounds.Select(s=>s.Name)).ToArray();}
  internal int Weapon(EngineSettings s,int weapon){return WeaponSounds.Get(s,source,weapon,Count);}
  internal void Weapon(EngineSettings s,int weapon,int effect){WeaponSounds.Set(s,source,weapon,effect,Count);}
  internal int Player(EngineSettings s,int field){return PlayerSounds.Get(s,source,field,Count);}
  internal void Player(EngineSettings s,int field,int effect){PlayerSounds.Set(s,source,field,effect,Count);}
  internal void Voice(MarineActorProgram program,int field,int effect){Bin.Require(effect>=0&&effect<Count,"Actor voice is outside this catalog.");ActorSounds.Set(program,field,(ActorVoice)(0xfe00+effect),Count);program.SoundCount=Count;}
  internal void Attack(MarineActorProgram program,bool melee,int effect){ActorSounds.SetAttack(program,melee,(WeaponEffect)effect,Count);program.SoundCount=Count;}
  internal MarineActorProgram Followup(MarineActorProgram program,int effect){Bin.Require(effect>=0&&effect<Count,"Actor follow-up is outside this catalog.");return ActorFollowupProfile.Enable(source,program.Relocate(program.Address,Count),effect);}
  internal int Attack(MarineActorProgram program,bool melee){return (int)ActorSounds.Attack(source,program,melee,Count);}
  internal byte[] Apply(EngineSettings s){var target=(byte[])source.Clone();for(int weapon=0;weapon<8;weapon++){int value=Weapon(s,weapon);foreach(int p in WeaponSounds.Addresses[weapon])target[p]=(byte)value;}for(int field=0;field<PlayerSounds.Keys.Length;field++)target[PlayerSounds.Addresses[field]]=(byte)Player(s,field);WadConverter.Checksum(target);return target;}
  [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern IntPtr DoomAudioOpen(byte[] driver,int length,byte[] ram,int song);
  [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomAudioCommand(IntPtr s,int command,int parameter);
  [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomAudioRead(IntPtr s,int frames,[Out]short[] pcm,[Out]int[] levels,int capacity);
  [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern void DoomAudioClose(IntPtr s);
  internal byte[] Preview(int effect){Bin.Require(catalog!=null&&effect>=107&&effect<Count,"Choose a verified added sound.");var sample=catalog.Sounds[effect-107];var data=Bin.Slice(source,sample.Address,sample.Length);var ram=AudioRom.Module(source,0);Buffer.BlockCopy(data,0,ram,AudioRom.BlastStart,data.Length);int wave=243+effect-107;Bin.W16(ram,0x1f00+wave*4,AudioRom.BlastStart+3);Bin.W16(ram,0x1f02+wave*4,AudioRom.BlastStart+3);var driver=NativeMusicGate.Driver(source);IntPtr session=DoomAudioOpen(driver,driver.Length,ram,0);Bin.Require(session!=IntPtr.Zero,"Added sound preview could not start.");try{var pcm=new short[64000];Bin.Require(DoomAudioCommand(session,26,0)==1&&DoomAudioRead(session,32000,pcm,null,0)==32000&&DoomAudioCommand(session,4,effect)==1&&DoomAudioRead(session,32000,pcm,null,0)==32000,"Added sound preview failed.");return NativeAudio.Wave(pcm);}finally{DoomAudioClose(session);}}
 }
}
