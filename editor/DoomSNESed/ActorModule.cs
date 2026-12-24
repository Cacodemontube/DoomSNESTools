using System;using System.IO;using System.Linq;using System.Text;using System.Collections.Generic;
namespace DoomSNESed {
 // Owned format for imported actors; project creation/editing UI is pending.
 // Runtime tables, names, programs and their relocation manifests share one
 // allocation and checksum. No program pointer may escape to an unowned clone.
 public sealed class AdditionalActorDefinition {
  public string Name;public int ScenerySource;
  public byte[] Definition;
  public MarineActorProgram Program;
 }
 public sealed class AdditionalPickupDefinition {public string Name,Key;public int WeaponSlot;public byte[] Definition;}
 public static class ActorModule {
  const int DirectoryEntry=16;
  static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
  static byte[] NameBytes(string name){
   Bin.Require(!String.IsNullOrWhiteSpace(name)&&name==name.Trim()&&name.Length<=64&&!name.Any(Char.IsControl),"Actor names must contain1..64 characters without surrounding spaces or controls.");
   try{byte[] bytes=Utf8.GetBytes(name);Bin.Require(bytes.Length<=192,"Actor name exceeds192 UTF-8 bytes.");return bytes;}catch(EncoderFallbackException){throw new InvalidDataException("Actor name contains invalid Unicode.");}
  }
  static void CheckNames(IEnumerable<string> names){var unique=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(string name in names)Bin.Require(unique.Add(name),"Additional actor names must be distinct.");}
  static void Seal(byte[] payload){uint hash=ActorObjectTables.Hash(payload,32,payload.Length-32);for(int i=0;i<4;i++)payload[24+i]=(byte)(hash>>(8*i));}
  public static ActorObjectTableLayout Find(byte[] rom){
   if(rom==null||rom.Length<0x200000||RomLayout.SourceBuilt(rom)||GraphicsAssets.Address(rom,0x1f3a8c)==ActorObjectTables.NativeObjects)return null;
   var found=ActorObjectTables.Read(rom);return found!=null&&found.Version>=2?found:null;
  }
  internal static EngineBlob Blob(byte[] rom,ActorObjectTableLayout layout){return new EngineBlob{InitialAddress=layout.Address,RequiredBank=31,Kind=ActorObjectTables.Kind,Data=Bin.Slice(rom,layout.Address,layout.Length),Pointers=new[]{0x1f3a7e,0x1f3a83,0x1f3a8c,0x1f3b56},ActorModuleAddress=layout.Address,ActorModuleContext=(byte[])rom.Clone()};}
  internal static int Rebase(EngineBlob blob,Rom source,byte[] target,int address){
   // Read the immutable capture, not a partially relocated graph. A placement
   // attempt may reuse the old sprite directory's bytes for the moved actor.
   byte[] working=blob.ActorModuleContext;ActorObjectTableLayout old;
   if(working!=null)old=Find(working);else{int previous=blob.ActorModuleAddress==0?blob.InitialAddress:blob.ActorModuleAddress;working=(byte[])source.Bytes.Clone();Bin.Require(previous>=0x1f0000&&previous<=0x200000-blob.Data.Length,"Actor module relocation source exceeds bank5F.");Buffer.BlockCopy(blob.Data,0,working,previous,blob.Data.Length);ActorObjectTables.Point(working,previous);old=Find(working);}Bin.Require(old!=null,"Missing actor module during relocation.");
   byte[] relocated=Build(working,address,old.Actors,0,0,old.Pickups);Bin.Require(relocated.Length==blob.Data.Length,"Actor module size changed during relocation.");Buffer.BlockCopy(relocated,0,blob.Data,0,relocated.Length);Buffer.BlockCopy(relocated,0,target,address,relocated.Length);ActorObjectTables.Point(target,address);blob.ActorModuleAddress=address;
   return ActorObjectTables.ReferenceBytes().Count(p=>source.Bytes[p]!=target[p]);
  }
  public static byte[] Build(byte[] source,int address,AdditionalActorDefinition[] actors){return Build(source,address,actors,0);}
  public static byte[] Build(byte[] source,int address,AdditionalActorDefinition[] actors,int spriteCount){return Build(source,address,actors,spriteCount,ActorSoundContext.Declared(source));}
  internal static byte[] Build(byte[] source,int address,AdditionalActorDefinition[] actors,int spriteCount,int soundCount){return Build(source,address,actors,spriteCount,soundCount,null);}
  internal static byte[] Build(byte[] source,int address,AdditionalActorDefinition[] actors,int spriteCount,int soundCount,AdditionalPickupDefinition[] pickups){
   if(soundCount==0)soundCount=ActorSoundContext.Declared(source);var prior=Find(source);pickups=pickups??(prior==null?null:prior.Pickups)??new AdditionalPickupDefinition[0];ValidatePickups(source,pickups,spriteCount);
   Bin.Require(actors!=null&&actors.Length>=0&&actors.Length+pickups.Length>0&&actors.Length+pickups.Length<=186&&actors.All(a=>a!=null&&a.Program!=null&&a.Definition!=null&&a.Definition.Length==5),"Specify1..186 complete additional actor definitions.");
   byte[][] names=actors.Select(a=>NameBytes(a.Name)).ToArray();CheckNames(actors.Select(a=>a.Name));Bin.Require(actors.All(a=>a.ScenerySource==0||a.ScenerySource>=49&&a.ScenerySource<=63)&&actors.Where(a=>a.ScenerySource!=0).Select(a=>a.ScenerySource).Distinct().Count()==actors.Count(a=>a.ScenerySource!=0),"Invalid or duplicated scenery origin in actor metadata.");
   // Validate all mutable program inputs before using their sizes/offsets.
   var programs=actors.Select(a=>a.Program.Relocate(a.Program.Address,soundCount)).ToArray();foreach(var program in programs){if(spriteCount==0)ActorSpriteFrames.Validate(source,program);else ActorSpriteFrames.Validate(source,program,spriteCount);}
   byte[][] pickupNames=pickups.Select(p=>NameBytes(p.Name)).ToArray();int count=70+actors.Length+pickups.Length,directory=32+count*9,length=directory+(actors.Length+pickups.Length)*DirectoryEntry;length+=pickupNames.Sum(n=>n.Length+16);
   for(int i=0;i<actors.Length;i++)length=checked(length+names[i].Length+programs[i].Bytes.Length+programs[i].Relocations.Length*2);
   Bin.Require(address>=0x1f0000&&address<=0x200000-16-length&&length<=65519,"Additional actor module does not fit native bank5F.");
   byte[] table=ActorObjectTables.Build(source,address,actors.Select(a=>a.Definition).Concat(pickups.Select(p=>p.Definition)).ToArray(),Enumerable.Repeat(0xda45,actors.Length+pickups.Length).ToArray());
   var payload=new byte[length];Buffer.BlockCopy(table,16,payload,0,table.Length-16);Bin.W16(payload,8,pickups.Length==0?2:3);if(pickups.Length>0){Bin.W16(payload,28,actors.Length);Bin.W16(payload,30,pickups.Length);}Bin.W16(payload,18,length);Bin.W16(payload,20,DirectoryEntry);Bin.W16(payload,22,directory);
   int cursor=directory+(actors.Length+pickups.Length)*DirectoryEntry,movable=Bin.U16(payload,16);
   for(int i=0;i<actors.Length;i++){
    int entry=directory+i*DirectoryEntry;Bin.W16(payload,entry,cursor);Bin.W16(payload,entry+2,names[i].Length);Buffer.BlockCopy(names[i],0,payload,cursor,names[i].Length);cursor+=names[i].Length;
    var program=programs[i].Relocate(address+16+cursor);Bin.W16(payload,entry+4,cursor);Bin.W16(payload,entry+6,program.Bytes.Length);Bin.W16(payload,movable+(70+i)*2,program.Address);
    Buffer.BlockCopy(program.Bytes,0,payload,cursor,program.Bytes.Length);cursor+=program.Bytes.Length;
    Bin.W16(payload,entry+8,cursor);Bin.W16(payload,entry+10,program.Relocations.Length);Bin.W16(payload,entry+12,program.OldScripts);Bin.W16(payload,entry+14,actors[i].ScenerySource==0?1:2|(actors[i].ScenerySource<<8));
    foreach(int offset in program.Relocations){Bin.W16(payload,cursor,offset);cursor+=2;}
   }
   for(int i=0;i<pickups.Length;i++){var pickup=pickups[i];int entry=directory+(actors.Length+i)*DirectoryEntry;Bin.W16(payload,entry,cursor);Bin.W16(payload,entry+2,pickupNames[i].Length);Buffer.BlockCopy(pickupNames[i],0,payload,cursor,pickupNames[i].Length);cursor+=pickupNames[i].Length;Bin.W16(payload,entry+4,cursor);Bin.W16(payload,entry+6,16);Buffer.BlockCopy(new Guid(pickup.Key).ToByteArray(),0,payload,cursor,16);cursor+=16;payload[entry+14]=3;payload[entry+15]=(byte)pickup.WeaponSlot;Bin.W16(payload,movable+(70+actors.Length+i)*2,0);}
   Bin.Require(cursor==length,"Actor module sizing differs.");Seal(payload);return EngineStorage.Wrap(payload,ActorObjectTables.Kind,31);
  }
  internal static AdditionalActorDefinition[] ReadPayload(byte[] rom,ActorObjectTableLayout layout){
   int payload=layout.Address+16,end=layout.Address+layout.Length,amount=layout.ActorCount,directory=payload+Bin.U16(rom,payload+22),cursor=directory+(layout.Count-70)*DirectoryEntry;
   int soundCount=ActorSoundContext.Declared(rom);var result=new AdditionalActorDefinition[amount];
   for(int i=0;i<amount;i++){
    int entry=directory+i*DirectoryEntry,name=payload+Bin.U16(rom,entry),nameSize=Bin.U16(rom,entry+2),program=payload+Bin.U16(rom,entry+4),programSize=Bin.U16(rom,entry+6),manifest=payload+Bin.U16(rom,entry+8),links=Bin.U16(rom,entry+10);
    Bin.Require(name==cursor&&nameSize>0&&nameSize<=192&&program==name+nameSize&&programSize>25&&manifest==program+programSize&&links>=3&&links<=programSize/2&&manifest+links*2<=end&&((rom[entry+14]==1&&rom[entry+15]==0)||(rom[entry+14]==2&&rom[entry+15]>=49&&rom[entry+15]<=63)),"Actor module directory overlaps, escapes its allocation or differs.");
    string label;try{label=Utf8.GetString(rom,name,nameSize);}catch(DecoderFallbackException){throw new InvalidDataException("Actor name contains invalid UTF-8.");}
    Bin.Require(NameBytes(label).SequenceEqual(Bin.Slice(rom,name,nameSize)),"Actor name encoding differs.");
    int oldScripts=0x1f0000+Bin.U16(rom,entry+12);Bin.Require(oldScripts>=0x1f0000&&oldScripts<=0x200000-(programSize-25),"Actor source script provenance exceeds bank5F.");
    var data=new MarineActorProgram{SoundCount=soundCount,Address=program,NewScripts=program+25,OldScripts=oldScripts,ScriptLength=programSize-25,InternalPointers=links-3,Bytes=Bin.Slice(rom,program,programSize),Relocations=Enumerable.Range(0,links).Select(n=>Bin.U16(rom,manifest+n*2)).ToArray()};
    data.Relocate(program);ActorSpriteFrames.Validate(rom,data);Bin.Require(Bin.U16(rom,layout.Movable+(70+i)*2)==(program&65535),"Actor runtime vector does not point to its owned program.");
    result[i]=new AdditionalActorDefinition{Name=label,ScenerySource=rom[entry+15],Definition=Bin.Slice(rom,layout.Objects+(70+i)*5,5),Program=data};cursor=manifest+links*2;
   }
   var pickups=new List<AdditionalPickupDefinition>();for(int i=amount;i<layout.Count-70;i++){int entry=directory+i*DirectoryEntry,name=payload+Bin.U16(rom,entry),size=Bin.U16(rom,entry+2),key=payload+Bin.U16(rom,entry+4);Bin.Require(layout.Version==3&&name==cursor&&size>0&&size<=192&&key==name+size&&key+16<=end&&Bin.U16(rom,entry+6)==16&&Enumerable.Range(8,6).All(n=>rom[entry+n]==0)&&rom[entry+14]==3,"Static pickup directory differs.");string label;try{label=Utf8.GetString(rom,name,size);}catch(DecoderFallbackException){throw new InvalidDataException("Invalid pickup name encoding.");}pickups.Add(new AdditionalPickupDefinition{Name=label,Key=new Guid(Bin.Slice(rom,key,16)).ToString("N"),WeaponSlot=rom[entry+15],Definition=Bin.Slice(rom,layout.Objects+(70+i)*5,5)});cursor=key+16;}layout.Pickups=pickups.ToArray();ValidatePickups(rom,layout.Pickups,0);
   Bin.Require(cursor==end,"Actor module has trailing unowned bytes.");CheckNames(result.Select(a=>a.Name));Bin.Require(result.Where(a=>a.ScenerySource!=0).Select(a=>a.ScenerySource).Distinct().Count()==result.Count(a=>a.ScenerySource!=0),"Duplicate scenery origin in actor metadata.");return result;
  }
  static void ValidatePickups(byte[] source,AdditionalPickupDefinition[] pickups,int spriteCount){Bin.Require(pickups!=null&&pickups.Length<=2,"At most two additional weapon pickups are supported.");var directory=SpriteCatalogHooks.FindDirectory(source);int count=spriteCount!=0?spriteCount:directory==null?232:directory.Count;var keys=new HashSet<string>();var slots=new HashSet<int>();foreach(var pickup in pickups){Guid key;Bin.Require(pickup!=null&&Guid.TryParseExact(pickup.Key,"N",out key)&&pickup.Key==key.ToString("N")&&keys.Add(pickup.Key)&&pickup.WeaponSlot>=8&&pickup.WeaponSlot<=9&&slots.Add(pickup.WeaponSlot)&&pickup.Definition!=null&&pickup.Definition.Length==5,"Invalid additional weapon pickup identity/slot.");NameBytes(pickup.Name);int flags=Bin.U16(pickup.Definition,0);Bin.Require((flags&0x10)!=0&&(flags&~0x1830)==0&&pickup.Definition[2]>0&&pickup.Definition[3]>0&&pickup.Definition[4]<count,"Weapon pickups require fixed item flags and an available sprite.");}CheckNames(pickups.Select(p=>p.Name));}
  public static byte[] InstallPrivate(byte[] source,int address,AdditionalActorDefinition[] actors,IEnumerable<Section> free){
   var movement=ActorMovementAllocation.Find(source);Bin.Require(movement==null||movement.Tables.Length==actors.Length,"Changing an actor count also requires allocating its independent movement vectors.");
   byte[] bytes=Build(source,address,actors);Bin.Require(free!=null&&free.Any(s=>s.Start<=address&&s.Size>=bytes.Length&&address<=s.Start+s.Size-bytes.Length),"Actor module destination is not in an explicitly reserved free extent.");
   var old=ActorObjectTables.Read(source);Bin.Require(old==null||old.Address==address||address+bytes.Length<=old.Address||old.Address+old.Length<=address,"Actor module destination partially overlaps its old allocation.");
   var target=(byte[])source.Clone();Buffer.BlockCopy(bytes,0,target,address,bytes.Length);ActorObjectTables.Point(target,address);ActorObjectTables.Read(target);RendererAllocation.RetargetObjects(target,old==null?ActorObjectTables.NativeObjects:old.Objects);
   ActorMovementAllocation.RetargetOwner(target,movement,address);
   foreach(var jump in EngineStorage.Owned(target).Where(b=>b.Kind==EngineStorage.JumpKind)){
    int payload=jump.InitialAddress+16;byte[] oldPayload=Bin.Slice(target,payload,PlayerJumpProgramCode.Size);int gravity=PlayerJumpGravityFormat.ReadPayload(oldPayload,payload);byte[] upgraded=EngineStorage.Wrap(PlayerJumpGravityFormat.Build(payload,gravity,PlayerJumpGravityFormat.EnabledPayload(oldPayload,payload),true),EngineStorage.JumpKind,31);Buffer.BlockCopy(upgraded,0,target,jump.InitialAddress,upgraded.Length);
   }
   return target;
  }
  public static byte[] MovePrivate(byte[] source,int address,IEnumerable<Section> free){
   var old=ActorObjectTables.Read(source);Bin.Require(old!=null&&old.Version>=2,"No complete additional actor module to relocate.");byte[] target=InstallPrivate(source,address,old.Actors,free);
   if(address!=old.Address)Array.Clear(target,old.Address,old.Length);ActorObjectTables.Read(target);return target;
  }
 }
}



