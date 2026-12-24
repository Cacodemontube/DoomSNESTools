using System;using System.Collections.Generic;using System.Linq;using System.Text;
namespace DoomSNESed {
 public sealed class NativeProjectileEntry {
  public string Key,Name;public NativeProjectileProgram Program;
 }
 public sealed class NativeProjectileProject {
  public int Version=1;public string SourceSha256;
  public List<NativeProjectileEntry> Entries=new List<NativeProjectileEntry>();
  public string[] Assignments=new string[3];
  public static NativeProjectileProject Capture(Rom rom){
   return Capture(rom.Bytes,rom.SourceHash);
  }
  internal static NativeProjectileProject Capture(byte[] bytes,string hash=null){
   var catalog=NativeProjectileCatalog.Find(bytes);var project=new NativeProjectileProject{SourceSha256=hash??Bin.Hex(Bin.Hash(bytes))};if(catalog==null)return project;
   project.Entries.AddRange(catalog.Entries.Select(e=>new NativeProjectileEntry{Key=e.Key,Name=e.Name,Program=e.Program.Relocate(e.Program.Address,256,120)}));
   for(int i=0;i<3;i++)if(catalog.Selected[i]>0)project.Assignments[i]=project.Entries[catalog.Selected[i]-1].Key;return project;
  }
  internal NativeProjectileProject Copy(){return ProjectJson.Create().Deserialize<NativeProjectileProject>(ProjectJson.Create().Serialize(this));}
  internal void Validate(Rom rom,int sprites,int sounds){
   Bin.Require(Version==1&&rom!=null&&!RomLayout.SourceBuilt(rom.Bytes)&&SourceSha256==rom.SourceHash&&Entries!=null&&Entries.Count<=32&&Assignments!=null&&Assignments.Length==3,"Projectile project belongs to a different or unsupported ROM.");
   NativeProjectileCatalog.ValidateEntries(Entries);foreach(var entry in Entries)entry.Program.Relocate(0x1f0010,sprites,sounds);
   Bin.Require(Assignments.All(key=>key==null||Entries.Any(e=>e.Key==key)),"Projectile assignment refers to an unavailable weapon or definition.");
  }
 }
 internal sealed class NativeProjectileCatalog {
  internal const int Kind=62,Prefix=32,EntrySize=32;
  static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTPJC01"),Header=Encoding.ASCII.GetBytes("DSTENG01");
  static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
  internal int Address;internal byte[] Data;internal NativeProjectileEntry[] Entries;internal int[] Selected,Native,ProgramOffsets;
  static byte[] Label(string name){Bin.Require(!String.IsNullOrWhiteSpace(name)&&name==name.Trim()&&name.Length<=64&&!name.Any(Char.IsControl),"Projectile names require1..64 characters without controls or surrounding spaces.");byte[] result;try{result=Utf8.GetBytes(name);}catch(EncoderFallbackException){throw new System.IO.InvalidDataException("Invalid projectile name encoding.");}Bin.Require(result.Length<=192,"Projectile name exceeds192 UTF-8 bytes.");return result;}
  internal static void ValidateEntries(IEnumerable<NativeProjectileEntry> entries){
   Bin.Require(entries!=null,"Projectile entries are missing.");var keys=new HashSet<string>(StringComparer.Ordinal);var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var entry in entries){Guid id;Bin.Require(entry!=null&&entry.Program!=null&&entry.Key!=null&&Guid.TryParseExact(entry.Key,"N",out id)&&id.ToString("N")==entry.Key&&keys.Add(entry.Key),"Projectile identity is missing or duplicated.");Label(entry.Name);Bin.Require(names.Add(entry.Name),"Projectile names must be distinct.");}
  }
  static uint Hash(byte[] bytes){uint value=2166136261;for(int i=16;i<bytes.Length;i++)if(i<40||i>=44)value=unchecked((value^bytes[i])*16777619);return value;}
  internal static byte[] Build(int address,NativeProjectileEntry[] entries,int[] selected,int[] native){
   Bin.Require(entries!=null&&entries.Length>0&&entries.Length<=32,"Specify1..32 additional projectiles.");ValidateEntries(entries);
   Bin.Require(selected!=null&&selected.Length==3&&selected.All(i=>i>=0&&i<=entries.Length)&&native!=null&&native.Length==3&&native.All(i=>Enum.IsDefined(typeof(WeaponProjectile),i)),"Invalid projectile launcher selection.");
   byte[][] names=entries.Select(e=>Label(e.Name)).ToArray();var programs=entries.Select(e=>e.Program.Relocate(0x1f0010,256,120)).ToArray();int length=16+Prefix+entries.Length*EntrySize+names.Sum(n=>n.Length)+programs.Sum(p=>p.Bytes.Length);
   Bin.Require(address>=0x1f0000&&address<=0x200000-length,"Additional projectile catalog exceeds bank5F.");
   var payload=new byte[length-16];Buffer.BlockCopy(Tag,0,payload,0,8);Bin.W16(payload,8,1);Bin.W16(payload,10,entries.Length);for(int i=0;i<3;i++){Bin.W16(payload,12+i*2,selected[i]);Bin.W16(payload,18+i*2,native[i]);}
   int cursor=Prefix+entries.Length*EntrySize;
   for(int i=0;i<entries.Length;i++){
    int item=Prefix+i*EntrySize;Buffer.BlockCopy(new Guid(entries[i].Key).ToByteArray(),0,payload,item,16);Bin.W16(payload,item+16,cursor);Bin.W16(payload,item+18,names[i].Length);Buffer.BlockCopy(names[i],0,payload,cursor,names[i].Length);cursor+=names[i].Length;
    var program=programs[i].Relocate(address+16+cursor,256,120);Bin.W16(payload,item+20,cursor);Bin.W16(payload,item+22,program.Bytes.Length);Bin.W16(payload,item+24,program.Template);Buffer.BlockCopy(program.Bytes,0,payload,cursor,program.Bytes.Length);cursor+=program.Bytes.Length;
   }
   Bin.Require(cursor==payload.Length,"Projectile catalog sizing differs.");byte[] data=EngineStorage.Wrap(payload,Kind,31);uint hash=Hash(data);Bin.W16(data,40,(int)hash);Bin.W16(data,42,(int)(hash>>16));return data;
  }
  internal static NativeProjectileCatalog ReadAllocation(byte[] data,int address){
   Bin.Require(data!=null&&data.Length>=16+Prefix+EntrySize+40&&address>=0x1f0000&&address<=0x200000-data.Length&&Bin.Matches(data,0,Header)&&Bin.U16(data,8)==Kind&&Bin.U16(data,10)==data.Length-16&&Bin.U16(data,12)==31&&Bin.U16(data,14)==1&&Bin.Matches(data,16,Tag)&&Bin.U16(data,24)==1,"Invalid additional projectile ownership.");
   Bin.Require(((uint)Bin.U16(data,40)|((uint)Bin.U16(data,42)<<16))==Hash(data),"Additional projectile checksum differs.");
   int count=Bin.U16(data,26);Bin.Require(count>0&&count<=32&&data.Length>=16+Prefix+count*EntrySize,"Invalid additional projectile directory.");
   var entries=new NativeProjectileEntry[count];var offsets=new int[count];int cursor=Prefix+count*EntrySize;
   for(int i=0;i<count;i++){
    int item=16+Prefix+i*EntrySize,name=Bin.U16(data,item+16),nameSize=Bin.U16(data,item+18),program=Bin.U16(data,item+20),programSize=Bin.U16(data,item+22);
    Bin.Require(name==cursor&&nameSize>0&&nameSize<=192&&program==name+nameSize&&programSize>=40&&program<=data.Length-16-programSize,"Projectile directory overlaps or escapes its allocation.");string label;try{label=Utf8.GetString(data,16+name,nameSize);}catch(DecoderFallbackException){throw new System.IO.InvalidDataException("Invalid projectile name encoding.");}
    entries[i]=new NativeProjectileEntry{Key=new Guid(Bin.Slice(data,item,16)).ToString("N"),Name=label,Program=NativeProjectileProgram.ReadOwned(data,16+program,programSize,address+16+program,Bin.U16(data,item+24),256,120)};offsets[i]=16+program;cursor=program+programSize;
   }
   var selected=Enumerable.Range(0,3).Select(i=>Bin.U16(data,28+i*2)).ToArray();var native=Enumerable.Range(0,3).Select(i=>Bin.U16(data,34+i*2)).ToArray();
   Bin.Require(cursor==data.Length-16&&data.SequenceEqual(Build(address,entries,selected,native)),"Additional projectile catalog differs from its canonical format.");return new NativeProjectileCatalog{Address=address,Data=data,Entries=entries,Selected=selected,Native=native,ProgramOffsets=offsets};
  }
  internal int Launcher(int index){return Selected[index]==0?Native[index]:(Address+ProgramOffsets[Selected[index]-1])&65535;}
  internal EngineBlob Blob(){return new EngineBlob{Kind=Kind,RequiredBank=31,InitialAddress=Address,ProjectileCatalogAddress=Address,Data=(byte[])Data.Clone(),Pointers=Enumerable.Range(0,3).Where(i=>Selected[i]!=0).Select(i=>WeaponProjectiles.Operands[i]).ToArray()};}
  internal static NativeProjectileCatalog Read(byte[] bytes,int address,bool checkLaunchers=true){
   Bin.Require(bytes!=null&&address>=0x1f0000&&address<=Math.Min(bytes.Length,0x200000)-16,"Projectile owner is outside native ROM.");int length=16+Bin.U16(bytes,address+10);Bin.Require(address<=Math.Min(bytes.Length,0x200000)-length,"Projectile ownership is truncated.");var catalog=ReadAllocation(Bin.Slice(bytes,address,length),address);
   // Structural reads also run during normalized audio and sprite packing. Final imports/exports validate actual runtime dependencies separately.
   if(checkLaunchers)for(int i=0;i<3;i++){int actual=Bin.U16(bytes,WeaponProjectiles.Operands[i]);Bin.Require(catalog.Selected[i]==0?Enum.IsDefined(typeof(WeaponProjectile),actual):actual==catalog.Launcher(i),"Projectile launcher differs from its owned catalog.");}return catalog;
  }
  internal static NativeProjectileCatalog Find(byte[] bytes){
   if(bytes==null||bytes.Length<0x200000||RomLayout.SourceBuilt(bytes))return null;NativeProjectileCatalog found=null;
   for(int at=0x1f0000;at<=0x200000-16;at++){if(bytes[at]!=Header[0]||!Bin.Matches(bytes,at,Header)||Bin.U16(bytes,at+8)!=Kind)continue;Bin.Require(found==null,"Multiple additional projectile catalogs are present.");found=Read(bytes,at);at+=found.Data.Length-1;}return found;
  }
  internal static IEnumerable<int> SoundSelectors(byte[] bytes){var catalog=Find(bytes);return catalog==null?Enumerable.Empty<int>():catalog.Entries.SelectMany(e=>new[]{e.Program.LaunchSound,e.Program.ImpactSound});}
  internal static void ValidateInstalled(byte[] bytes){
   var catalog=Find(bytes);if(catalog==null)return;var added=AddedSoundCatalog.Find(bytes);int count=added==null?107:107+added.Sounds.Length;var sprites=SpriteCatalogHooks.FindDirectory(bytes);foreach(var entry in catalog.Entries)entry.Program.Relocate(entry.Program.Address,sprites==null?232:sprites.Count,count);var selectors=catalog.Entries.SelectMany(e=>new[]{e.Program.LaunchSound,e.Program.ImpactSound}).Where(s=>s>=0xfe00&&s<=0xfeff).ToArray();
   Bin.Require(selectors.All(s=>s==(int)ActorVoice.None||s<0xfe00+count),"A projectile references a sample absent from this ROM.");if(selectors.Length==0)return;var dispatcher=ActorSoundCode.Find(bytes);Bin.Require(dispatcher!=null&&selectors.All(s=>s==(int)ActorVoice.None||s<0xfe00+ActorSoundCode.Count(dispatcher.Data,16)),"Projectile direct sounds require their native sound dispatcher.");if(selectors.Contains((int)ActorVoice.None))Bin.Require(Bin.U16(dispatcher.Data,136)==4,"Projectile silence requires the owned silent sound dispatcher.");
  }
  internal static void RemapSounds(byte[] source,byte[] target,EngineSettings settings,int oldCount,int stagedCount,int newCount,Func<int,string,int> oldMap,Func<int,string,int> stagedMap){
   var catalog=Find(source);if(catalog==null&&settings.Projectiles==null)return;
   Func<int,string,Func<int,string,int>,int> selector=(value,label,map)=>value>=0xfe00&&value<0xfeff?0xfe00+map(value-0xfe00,label):value;
   if(settings.Projectiles==null)settings.Projectiles=NativeProjectileProject.Capture(source);
   Bin.Require(settings.Projectiles.Entries!=null&&settings.Projectiles.SourceSha256==Bin.Hex(Bin.Hash(source)),"Projectile sound edits belong to a different source ROM.");
   foreach(var entry in settings.Projectiles.Entries){var p=entry.Program.Relocate(entry.Program.Address,256,stagedCount);p.LaunchSound=selector(p.LaunchSound,"Projectile "+entry.Name+" launch",stagedMap);p.ImpactSound=selector(p.ImpactSound,"Projectile "+entry.Name+" impact",stagedMap);entry.Program=p.Relocate(p.Address,256,newCount);}
   // A growing audio graph still authorizes only the old compiled IDs until
   // placeholder audio exists. Its mapped draft is installed by the compiler.
   if(catalog==null||newCount>oldCount)return;
   foreach(var entry in catalog.Entries){var p=entry.Program;p.LaunchSound=selector(p.LaunchSound,"Compiled projectile "+entry.Name+" launch",oldMap);p.ImpactSound=selector(p.ImpactSound,"Compiled projectile "+entry.Name+" impact",oldMap);entry.Program=p.Relocate(p.Address,256,newCount);}
   byte[] data=Build(catalog.Address,catalog.Entries,catalog.Selected,catalog.Native);Bin.Require(data.Length==catalog.Data.Length,"Sound mapping changed projectile storage size.");Buffer.BlockCopy(data,0,target,catalog.Address,data.Length);
  }
  internal static void ValidateDraft(Rom rom,EngineSettings settings,SpriteProjectDraft sprites,AudioProject audio){
   if(settings==null||settings.Projectiles==null)return;var installed=SpriteCatalogHooks.FindDirectory(rom.Bytes);int count=sprites==null?(installed==null?232:installed.Count):sprites.Count;settings.Projectiles.Validate(rom,count,SoundChoiceCatalog.For(rom.Bytes,audio==null?null:audio.Added).Count);
  }
  internal static int Rebase(EngineBlob blob,Rom source,byte[] target,int address){
   int previous=blob.ProjectileCatalogAddress==0?blob.InitialAddress:blob.ProjectileCatalogAddress;var old=ReadAllocation(blob.Data,previous);byte[] data=Build(address,old.Entries,old.Selected,old.Native);Buffer.BlockCopy(data,0,blob.Data,0,data.Length);Buffer.BlockCopy(data,0,target,address,data.Length);blob.ProjectileCatalogAddress=address;var moved=ReadAllocation(data,address);int changed=0;
   for(int i=0;i<3;i++){int p=WeaponProjectiles.Operands[i],value=moved.Launcher(i);for(int j=0;j<2;j++){byte b=(byte)(value>>(j*8));if(source.Bytes[p+j]!=b)changed++;target[p+j]=b;}}return changed;
  }
  internal static void Apply(Rom rom,byte[] target,List<Section> free){
   var source=Find(rom.Bytes);var project=rom.Project.Engine.Projectiles;if(project==null&&source==null)return;if(project==null)project=NativeProjectileProject.Capture(rom);
   var spriteDirectory=SpriteCatalogHooks.FindDirectory(target);var sounds=AddedSoundCatalog.Find(target);int spriteCount=spriteDirectory==null?232:spriteDirectory.Count,soundCount=sounds==null?ActorSoundContext.Declared(target):107+sounds.Sounds.Length;project.Validate(rom,spriteCount,soundCount);
   int[] native=Enumerable.Range(5,3).Select(w=>WeaponProjectiles.Get(rom.Project.Engine,rom.Bytes,w)).ToArray();int[] selected=Enumerable.Range(5,3).Select(w=>project.Assignments[w-5]!=null?project.Entries.FindIndex(e=>e.Key==project.Assignments[w-5])+1:0).ToArray();var old=Find(target);
   if(project.Entries.Count==0){if(old==null)return;for(int i=0;i<3;i++)Bin.W16(target,WeaponProjectiles.Operands[i],native[i]);Array.Clear(target,old.Address,old.Data.Length);free.Add(new Section{Start=old.Address,Size=old.Data.Length});rom.EngineBlocks.RemoveAll(b=>b.Kind==Kind);EngineStorage.AccountRetained(rom,target);return;}
   var entries=project.Entries.ToArray();int size=Build(0x1f0000,entries,selected,native).Length;
   if(old!=null&&old.Data.SequenceEqual(Build(old.Address,entries,selected,native)))return;
   int address=old!=null&&old.Data.Length>=size?old.Address:-1;
   if(old!=null&&address<0){for(int i=0;i<3;i++)Bin.W16(target,WeaponProjectiles.Operands[i],native[i]);Array.Clear(target,old.Address,old.Data.Length);free.Add(new Section{Start=old.Address,Size=old.Data.Length});rom.EngineBlocks.RemoveAll(b=>b.Kind==Kind);}
   if(address<0){
    if(!free.Any(s=>s.Start>=0x1f0000&&s.Start+s.Size<=0x200000&&s.Size>=size))Bin.Require(EngineBankReservation.TryPackWorld(rom,target,free,new[]{size},new[]{31}),"Additional projectiles need "+size+" bytes in bank5F. "+rom.Budget.EnginePackingError);
    var span=free.Where(s=>s.Start>=0x1f0000&&s.Start+s.Size<=0x200000&&s.Size>=size).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(span!=null,"Additional projectile catalog cannot fit its native ROM bank.");address=span.Start;span.Start+=size;span.Size-=size;
   }
   byte[] data=Build(address,entries,selected,native);Buffer.BlockCopy(data,0,target,address,data.Length);if(old!=null&&old.Address==address&&old.Data.Length>size){Array.Clear(target,address+size,old.Data.Length-size);free.Add(new Section{Start=address+size,Size=old.Data.Length-size});}
   var installed=ReadAllocation(data,address);for(int i=0;i<3;i++)Bin.W16(target,WeaponProjectiles.Operands[i],installed.Launcher(i));rom.EngineBlocks.RemoveAll(b=>b.Kind==Kind);rom.EngineBlocks.Add(installed.Blob());EngineStorage.AccountRetained(rom,target);
  }
 }
}




