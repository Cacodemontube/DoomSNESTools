using System;using System.Collections.Generic;using System.IO;using System.IO.Compression;using System.Linq;using System.Text;
namespace DoomSNESed {
 internal sealed class NativeMessageDocument {
  public NativeMessageProject Messages;public Dictionary<string,int> WeaponSlots=new Dictionary<string,int>();public byte[] NativePointers;
 }
 // ROM text must live in the upper half of the GSU bank: RLText uses bit 15
 // to distinguish ROM strings from RAM strings used by the counter overlay.
 internal sealed class NativeMessageAllocation {
  internal const int Kind=64,Prefix=48,MinimumAddress=0x1f8000;
  static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTMSG01"),Header=Encoding.ASCII.GetBytes("DSTENG01");
  static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
  internal int Address;internal byte[] Data;internal NativeMessageDocument Document;internal string[] Keys;
  static IEnumerable<string> NativeKeys(){return new[]{6,7}.Concat(Enumerable.Range(15,34)).Select(t=>"object:"+t).Concat(new[]{"door:blue","door:red","door:yellow"});}
  static string[] TargetKeys(NativeMessageDocument doc){return doc.Messages.Defaults.Keys.Concat(doc.WeaponSlots.Keys).OrderBy(k=>k,StringComparer.Ordinal).ToArray();}
  static void Validate(NativeMessageDocument doc){
   Bin.Require(doc!=null&&doc.Messages!=null&&doc.NativePointers!=null&&doc.NativePointers.Length==331&&doc.WeaponSlots!=null&&doc.WeaponSlots.Count<=2,"Incomplete native message document.");
   var m=doc.Messages;Bin.Require(m.Version==1&&m.Defaults!=null&&m.Overrides!=null&&m.Assignments!=null&&m.Added!=null&&m.Defaults.Count==39&&NativeKeys().All(k=>m.Defaults.ContainsKey(k)),"Invalid native message library.");
   foreach(string s in m.Defaults.Values)NativeMessageCatalog.ValidateText(s);
   foreach(var change in m.Overrides){Bin.Require(m.Defaults.ContainsKey(change.Key),"Unknown native message override.");NativeMessageCatalog.ValidateText(change.Value);}
   var ids=new HashSet<string>();var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var e in m.Added){Guid id;Bin.Require(e!=null&&Guid.TryParseExact(e.Key,"N",out id)&&e.Key==id.ToString("N")&&ids.Add(e.Key)&&!String.IsNullOrWhiteSpace(e.Name)&&e.Name==e.Name.Trim()&&e.Name.Length<=64&&!e.Name.Any(Char.IsControl)&&names.Add(e.Name),"Invalid named message identity/name.");NativeMessageCatalog.ValidateText(e.Text);}
   var slots=new HashSet<int>();foreach(var pair in doc.WeaponSlots){Guid id;Bin.Require(pair.Key.StartsWith("weapon:",StringComparison.Ordinal)&&Guid.TryParseExact(pair.Key.Substring(7),"N",out id)&&pair.Key.Substring(7)==id.ToString("N")&&pair.Value>=8&&pair.Value<=9&&slots.Add(pair.Value),"Invalid weapon message binding.");}
   foreach(var pair in m.Assignments){Bin.Require(m.Defaults.ContainsKey(pair.Key)||doc.WeaponSlots.ContainsKey(pair.Key),"Message target is unavailable.");m.Text(pair.Value);}
   Bin.Require(doc.NativePointers[330]==0,"Native message baseline font bank must be zero.");
   for(int strip=0;strip<3;strip++)for(int slot=0;slot<2;slot++)Bin.Require(Bin.U16(doc.NativePointers,strip*98+slot*2)==0,"Additional weapon messages require the unused native player-start message entries.");
  }
  static byte[] Encode(NativeMessageDocument document){
   // The input ROM hash binds the editing session, not the compiled asset.
   var copy=ProjectJson.Create().Deserialize<NativeMessageDocument>(ProjectJson.Create().Serialize(document));copy.Messages.SourceSha256=null;
   byte[] plain=Utf8.GetBytes(ProjectJson.Create().Serialize(copy));Bin.Require(plain.Length<=65536,"Message metadata exceeds its bounded native format.");
   using(var output=new MemoryStream()){using(var zip=new DeflateStream(output,CompressionMode.Compress,true))zip.Write(plain,0,plain.Length);return output.ToArray();}
  }
  static NativeMessageDocument Decode(byte[] data,int offset,int size){
   using(var input=new MemoryStream(data,offset,size,false))using(var zip=new DeflateStream(input,CompressionMode.Decompress))using(var output=new MemoryStream()){
    byte[] buffer=new byte[4096];int count;while((count=zip.Read(buffer,0,buffer.Length))>0){Bin.Require(output.Length+count<=65536,"Message metadata expands beyond its format limit.");output.Write(buffer,0,count);}return ProjectJson.Create().Deserialize<NativeMessageDocument>(Utf8.GetString(output.ToArray()));
   }
  }
  static uint Checksum(byte[] data){uint hash=2166136261;for(int i=16;i<data.Length;i++)if(i<32||i>=36)hash=unchecked((hash^data[i])*16777619);return hash;}
  internal static byte[] Build(int address,NativeMessageDocument document){
   Validate(document);string[] keys=TargetKeys(document);byte[] metadata=Encode(document);var pool=new List<byte>();var offsets=new Dictionary<string,int>(StringComparer.Ordinal);var pointers=new List<int>();
   foreach(string key in keys)foreach(string strip in NativeMessageCatalog.Strips(document.Messages.ForTarget(key))){int offset;if(!offsets.TryGetValue(strip,out offset)){offset=pool.Count;offsets.Add(strip,offset);pool.AddRange(Encoding.ASCII.GetBytes(strip));pool.Add(0);}pointers.Add(offset);}
   int poolStart=Prefix+keys.Length*6+metadata.Length,length=poolStart+pool.Count;Bin.Require(address>=MinimumAddress&&address<=0x200000-length&&metadata.Length<=65535,"Native messages need upper-half bank 5F ROM space.");
   byte[] payload=new byte[length-16];Buffer.BlockCopy(Tag,0,payload,0,8);Bin.W16(payload,8,1);Bin.W16(payload,10,keys.Length);Bin.W16(payload,12,metadata.Length);Bin.W16(payload,14,poolStart);Bin.W16(payload,20,keys.Length*3);
   for(int i=0;i<pointers.Count;i++)Bin.W16(payload,Prefix-16+i*2,address+poolStart+pointers[i]);
   Buffer.BlockCopy(metadata,0,payload,Prefix-16+keys.Length*6,metadata.Length);Buffer.BlockCopy(pool.ToArray(),0,payload,poolStart-16,pool.Count);
   byte[] data=EngineStorage.Wrap(payload,Kind,31);uint hash=Checksum(data);Bin.W16(data,32,(int)hash);Bin.W16(data,34,(int)(hash>>16));return data;
  }
  internal static NativeMessageAllocation Read(byte[] data,int address){
   Bin.Require(data!=null&&data.Length>=Prefix+39*6&&address>=MinimumAddress&&address<=0x200000-data.Length&&Bin.Matches(data,0,Header)&&Bin.U16(data,8)==Kind&&Bin.U16(data,10)==data.Length-16&&Bin.U16(data,12)==31&&Bin.U16(data,14)==1&&Bin.Matches(data,16,Tag)&&Bin.U16(data,24)==1,"Invalid native message ownership.");
   Bin.Require(((uint)Bin.U16(data,32)|((uint)Bin.U16(data,34)<<16))==Checksum(data),"Native message checksum differs.");
   int count=Bin.U16(data,26),size=Bin.U16(data,28),pool=Bin.U16(data,30);Bin.Require(count>=39&&count<=41&&pool==Prefix+count*6+size&&pool<data.Length&&Bin.U16(data,36)==count*3,"Invalid native message directory.");
   var document=Decode(data,Prefix+count*6,size);Validate(document);string[] keys=TargetKeys(document);Bin.Require(keys.Length==count&&data.SequenceEqual(Build(address,document)),"Native message bytes differ from their canonical layout.");
   return new NativeMessageAllocation{Address=address,Data=data,Document=document,Keys=keys};
  }
  internal int[] Pointers(string key){int index=Array.IndexOf(Keys,key);Bin.Require(index>=0,"Message target is not in this allocation.");return Enumerable.Range(0,3).Select(i=>Bin.U16(Data,Prefix+index*6+i*2)).ToArray();}
  internal static NativeMessageDocument Capture(Rom rom,NativeMessageProject messages,AdditionalWeaponProject weapons){
   messages.Validate(rom,weapons);var existing=Find(rom.Bytes);byte[] baseline;
   if(existing!=null)baseline=(byte[])existing.Document.NativePointers.Clone();else{baseline=new byte[331];int i=0;foreach(int p in NativeMessageCatalog.AllPointerSites()){Bin.W16(baseline,i,Bin.U16(rom.Bytes,p));i+=2;}baseline[330]=rom.Bytes[NativeMessageCatalog.FontBank];}
   var copy=ProjectJson.Create().Deserialize<NativeMessageProject>(ProjectJson.Create().Serialize(messages));
   return new NativeMessageDocument{Messages=copy,NativePointers=baseline,WeaponSlots=weapons==null?new Dictionary<string,int>():weapons.Entries.ToDictionary(e=>"weapon:"+e.Key,e=>e.Slot)};
  }
  internal void WritePointers(byte[] target){
   foreach(string key in NativeKeys()){int[] pointers=Pointers(key),sites=NativeMessageCatalog.PointerSites(key);for(int i=0;i<sites.Length;i++)Bin.W16(target,sites[i],pointers[i%3]);}target[NativeMessageCatalog.FontBank]=0x5f;
   for(int slot=8;slot<10;slot++){int[] values=WeaponPointers(slot),sites=NativeMessageCatalog.WeaponPointerSites(slot);for(int i=0;i<3;i++)Bin.W16(target,sites[i],values[i]);}
  }
  internal int[] WeaponPointers(int slot){var binding=Document.WeaponSlots.FirstOrDefault(p=>p.Value==slot);return binding.Key!=null&&Document.Messages.Assignments.ContainsKey(binding.Key)?Pointers(binding.Key):new int[3];}
  internal void Restore(byte[] target){int i=0;foreach(int p in NativeMessageCatalog.AllPointerSites()){Bin.W16(target,p,Bin.U16(Document.NativePointers,i));i+=2;}target[NativeMessageCatalog.FontBank]=Document.NativePointers[330];}
  internal void VerifyPointers(byte[] target){
   Bin.Require(target[NativeMessageCatalog.FontBank]==0x5f,"Owned native message font bank differs.");
   foreach(string key in NativeKeys()){int[] pointers=Pointers(key),sites=NativeMessageCatalog.PointerSites(key);for(int i=0;i<sites.Length;i++)Bin.Require(Bin.U16(target,sites[i])==pointers[i%3],"Owned message pointer differs for "+key+".");}
   for(int slot=8;slot<10;slot++){int[] values=WeaponPointers(slot),sites=NativeMessageCatalog.WeaponPointerSites(slot);for(int i=0;i<3;i++)Bin.Require(Bin.U16(target,sites[i])==values[i],"Owned additional weapon message pointer differs.");}
  }
  internal static NativeMessageAllocation Find(byte[] rom){
   if(rom==null||rom.Length<0x200000||rom[NativeMessageCatalog.FontBank]==0)return null;
   Bin.Require(rom[NativeMessageCatalog.FontBank]==0x5f,"Unrecognized native message font bank.");NativeMessageAllocation found=null;
   for(int p=MinimumAddress;p+Prefix<=0x200000;p++)if(rom[p]==Header[0]&&Bin.Matches(rom,p,Header)&&Bin.U16(rom,p+8)==Kind){int size=Bin.U16(rom,p+10)+16;Bin.Require(p+size<=0x200000,"Native message ownership exceeds ROM.");var allocation=Read(Bin.Slice(rom,p,size),p);allocation.VerifyPointers(rom);Bin.Require(found==null,"More than one active message allocation.");found=allocation;p+=size-1;}
   Bin.Require(found!=null,"Native message font bank changed without valid message ownership.");return found;
  }
  internal EngineBlob Blob(){return new EngineBlob{Kind=Kind,RequiredBank=31,MinimumAddress=MinimumAddress,InitialAddress=Address,Data=(byte[])Data.Clone(),Pointers=NativeMessageCatalog.AllPointerSites().Concat(new[]{NativeMessageCatalog.FontBank}).ToArray()};}
  internal static int Rebase(EngineBlob blob,Rom source,byte[] target,int address){
   int count=Bin.U16(blob.Data,26),pool=Bin.U16(blob.Data,30),previous=0x1f0000+Enumerable.Range(0,count*3).Select(i=>Bin.U16(blob.Data,Prefix+i*2)).Min()-pool;
   var owner=Read(blob.Data,previous);byte[] data=Build(address,owner.Document);Buffer.BlockCopy(data,0,blob.Data,0,data.Length);Buffer.BlockCopy(data,0,target,address,data.Length);var moved=Read(data,address);moved.WritePointers(target);
   return blob.Pointers.Sum(p=>p==NativeMessageCatalog.FontBank?(source.Bytes[p]==target[p]?0:1):(source.Bytes[p]==target[p]?0:1)+(source.Bytes[p+1]==target[p+1]?0:1));
  }
  internal static AdditionalWeaponProject Weapons(Rom rom,EngineSettings settings){if(settings!=null&&settings.Weapons!=null)return settings.Weapons;var owner=AdditionalWeaponCatalog.Find(rom.Bytes);return owner==null?null:owner.Capture(rom);}
  internal static void ValidateDraft(Rom rom,EngineSettings settings){if(settings!=null&&settings.Messages!=null)settings.Messages.Validate(rom,Weapons(rom,settings));}
  internal static void ValidateInstalled(byte[] bytes){
   var messages=Find(bytes);if(messages==null)return;var weapons=AdditionalWeaponCatalog.Find(bytes);
   foreach(var binding in messages.Document.WeaponSlots)Bin.Require(weapons!=null&&weapons.Project.Entries.Any(e=>binding.Key=="weapon:"+e.Key&&binding.Value==e.Slot),"Message metadata references an unavailable additional weapon.");
   if(messages.Document.Messages.Assignments.Keys.Any(k=>k.StartsWith("weapon:",StringComparison.Ordinal)))Bin.Require(weapons!=null&&weapons.Version>=3,"Additional weapon messages require the message-aware pickup runtime.");
  }
  internal static void Prepare(Rom rom,byte[] target,List<Section> free){
   var old=Find(target);if(old==null)return;var settings=rom.Project.Engine;var project=settings==null?null:settings.Messages;if(project==null)project=NativeMessageProject.Capture(rom);var weapons=Weapons(rom,settings);project.Validate(rom,weapons);
   if(project.Any&&old.Data.SequenceEqual(Build(old.Address,Capture(rom,project,weapons))))return;
   old.Restore(target);Array.Clear(target,old.Address,old.Data.Length);free.Add(new Section{Start=old.Address,Size=old.Data.Length});rom.EngineBlocks.RemoveAll(b=>b.Kind==Kind);
  }
  internal static void Apply(Rom rom,byte[] target,List<Section> free){
   var settings=rom.Project.Engine;var project=settings==null?null:settings.Messages;var source=Find(rom.Bytes);if(project==null&&source==null)return;if(project==null)project=NativeMessageProject.Capture(rom);var weapons=Weapons(rom,settings);project.Validate(rom,weapons);
   var old=Find(target);NativeMessageDocument document=project.Any?Capture(rom,project,weapons):null;
   if(old!=null&&document!=null&&old.Data.SequenceEqual(Build(old.Address,document)))return;
   if(old!=null){old.Restore(target);Array.Clear(target,old.Address,old.Data.Length);free.Add(new Section{Start=old.Address,Size=old.Data.Length});rom.EngineBlocks.RemoveAll(b=>b.Kind==Kind);}
   if(document==null){EngineStorage.AccountRetained(rom,target);return;}
   int size=Build(MinimumAddress,document).Length;
   Func<Section,int> start=s=>Math.Max(s.Start,MinimumAddress);
   Func<Section,bool> fits=s=>s.Start>=0x1f0000&&s.Start+s.Size<=0x200000&&s.Start+s.Size-start(s)>=size;
   if(!free.Any(fits))Bin.Require(EngineBankReservation.TryPackWorld(rom,target,free,new[]{size},new[]{31},new[]{MinimumAddress}),"In-game messages need "+size+" bytes in upper bank 5F. "+rom.Budget.EnginePackingError);
   var span=free.Where(fits).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(span!=null,"In-game message text cannot fit its native ROM address range.");int address=start(span),prefix=address-span.Start;
   if(prefix>0)free.Add(new Section{Start=span.Start,Size=prefix});span.Size-=prefix+size;span.Start=address+size;
   byte[] data=Build(address,document);Buffer.BlockCopy(data,0,target,address,size);var installed=Read(data,address);installed.WritePointers(target);rom.EngineBlocks.RemoveAll(b=>b.Kind==Kind);rom.EngineBlocks.Add(installed.Blob());EngineStorage.AccountRetained(rom,target);
  }
 }
}
