using System;using System.Collections.Generic;using System.Linq;using System.Text;
namespace DoomSNESed {
 public sealed class NativeMessageTarget {
  public string Key,Name,Text;public int[] PointerOffsets;
 }
 public static class NativeMessageCatalog {
  public const int Characters=27,StripCharacters=9,ItemCount=49,ItemTable=0x2dc9,FontBank=0x657e;
  static readonly int[] DoorOffsets={0x37bf,0x37cd,0x37db,0x37fa,0x3808,0x3816};
  static readonly string[] DoorKeys={"blue","red","yellow"};
  internal static int[] PointerSites(string key){
   int type;if(key!=null&&key.StartsWith("object:",StringComparison.Ordinal)&&Int32.TryParse(key.Substring(7),out type)&&new[]{6,7}.Concat(Enumerable.Range(15,34)).Contains(type))return Enumerable.Range(0,3).Select(i=>ItemTable+i*ItemCount*2+type*2).ToArray();
   int colour=Array.IndexOf(DoorKeys,key!=null&&key.StartsWith("door:",StringComparison.Ordinal)?key.Substring(5):"");Bin.Require(colour>=0,"Unknown native message target.");return new[]{DoorOffsets[colour],DoorOffsets[colour+3]}.SelectMany(p=>new[]{p+1,p+4,p+7}).ToArray();
  }
  internal static int[] AllPointerSites(){return Enumerable.Range(ItemTable,ItemCount*6).Where(p=>(p-ItemTable)%2==0).Concat(DoorOffsets.SelectMany(p=>new[]{p+1,p+4,p+7})).ToArray();}
  internal static int[] WeaponPointerSites(int slot){Bin.Require(slot==8||slot==9,"Unknown additional weapon message slot.");return Enumerable.Range(0,3).Select(i=>ItemTable+i*ItemCount*2+(slot-8)*2).ToArray();}
  public static void ValidateText(string text){Bin.Require(text!=null&&text.Length<=Characters&&text.All(c=>c>=32&&c<=90),"Messages use one line of up to 27 characters: spaces, punctuation, numbers and uppercase letters through Z.");}
  public static string[] Strips(string text){ValidateText(text);return Enumerable.Range(0,3).Select(i=>text.Length<=i*9?"":text.Substring(i*9,Math.Min(9,text.Length-i*9))).ToArray();}
  static string ReadStrip(byte[] bytes,int bank,int pointer){
   if(pointer==0)return "";Bin.Require(pointer>=0x8000,"Message points outside native ROM text.");
   int address=bank*65536+(pointer&65535);if(bank==0)address=pointer&32767;
   Bin.Require(address>=0&&address+10<=bytes.Length,"Message points outside the ROM.");
   int end=address;while(end<address+10&&bytes[end]!=0)end++;
   Bin.Require(end<=address+9&&bytes[end]==0,"Native message strip exceeds nine characters.");
   string text=Encoding.ASCII.GetString(bytes,address,end-address);ValidateText(text);return text;
  }
  static string Read(byte[] bytes,int bank,int[] offsets){return String.Concat(offsets.Select(p=>ReadStrip(bytes,bank,Bin.U16(bytes,p))).ToArray());}
  public static List<NativeMessageTarget> Read(Rom rom){
   byte[] b=rom.Bytes;Bin.Require(!RomLayout.SourceBuilt(b)&&b.Length>=0x200000,"This source-built engine's message addresses are not verified.");
   Bin.Require(Bin.Matches(b,0x2c2e,new byte[]{0xa0,0xa6,0xf1,0xc9,0xad,0x50,0x1e,0x51,0xa1,0x61})&&b[FontBank-1]==0xad&&b[FontBank+1]==2&&(b[FontBank]==0||b[FontBank]==0x5f&&NativeMessageAllocation.Find(b)!=null),"Native message dispatch or font bank differs from the verified layout.");int bank=b[FontBank]==0?0:31;
   var result=new List<NativeMessageTarget>();
   foreach(int type in new[]{6,7}.Concat(Enumerable.Range(15,34))){int[] offsets=Enumerable.Range(0,3).Select(i=>ItemTable+i*ItemCount*2+type*2).ToArray();result.Add(new NativeMessageTarget{Key="object:"+type,Name=rom.ObjectNames[type],Text=Read(b,bank,offsets),PointerOffsets=offsets});}
   for(int colour=0;colour<3;colour++){
    int start=DoorOffsets[colour],other=DoorOffsets[colour+3];
    foreach(int p in new[]{start,other})Bin.Require(b[p]==0xf6&&b[p+3]==0xf7&&b[p+6]==0xf8,"Native locked-door message instructions differ.");
    int[] offsets={start+1,start+4,start+7};string text=Read(b,bank,offsets);
    Bin.Require(text==Read(b,bank,new[]{other+1,other+4,other+7}),"Open and open/close doors have different text; preserve the ROM until separate targets are supported.");
    result.Add(new NativeMessageTarget{Key="door:"+DoorKeys[colour],Name=DoorKeys[colour]+" key required",Text=text,PointerOffsets=offsets.Concat(new[]{other+1,other+4,other+7}).ToArray()});
   }
   return result;
  }
 }
 public sealed class NamedGameMessage {public string Key,Name,Text;}
 public sealed class NativeMessageProject {
  public int Version=1;public string SourceSha256;
  public Dictionary<string,string> Defaults=new Dictionary<string,string>(),Overrides=new Dictionary<string,string>(),Assignments=new Dictionary<string,string>();
  public List<NamedGameMessage> Added=new List<NamedGameMessage>();
  public bool Any {get{return Overrides!=null&&Overrides.Count>0||Assignments!=null&&Assignments.Count>0||Added!=null&&Added.Count>0;}}
  public static NativeMessageProject Capture(Rom rom){var owner=NativeMessageAllocation.Find(rom.Bytes);if(owner!=null){var project=ProjectJson.Create().Deserialize<NativeMessageProject>(ProjectJson.Create().Serialize(owner.Document.Messages));project.SourceSha256=rom.SourceHash;return project;}return new NativeMessageProject{SourceSha256=rom.SourceHash,Defaults=NativeMessageCatalog.Read(rom).ToDictionary(t=>t.Key,t=>t.Text)};}
  public string Text(string key){string text;if(Overrides.TryGetValue(key,out text))return text;if(Defaults.TryGetValue(key,out text))return text;var entry=Added.SingleOrDefault(e=>e.Key==key);Bin.Require(entry!=null,"The assigned message is unavailable.");return entry.Text;}
  public string ForTarget(string target){string key;return Assignments.TryGetValue(target,out key)?Text(key):Defaults.ContainsKey(target)?Text(target):"";}
  public void SetText(string key,string text){NativeMessageCatalog.ValidateText(text);if(Defaults.ContainsKey(key)){if(text==Defaults[key])Overrides.Remove(key);else Overrides[key]=text;}else{var entry=Added.SingleOrDefault(e=>e.Key==key);Bin.Require(entry!=null,"Choose an existing message.");entry.Text=text;}}
  public NamedGameMessage Add(string name,string text){NativeMessageCatalog.ValidateText(text);CheckName(name);Bin.Require(!Added.Any(e=>String.Equals(e.Name,name,StringComparison.OrdinalIgnoreCase)),"Message names must be distinct.");var item=new NamedGameMessage{Key=Guid.NewGuid().ToString("N"),Name=name,Text=text};Added.Add(item);return item;}
  static void CheckName(string name){Bin.Require(!String.IsNullOrWhiteSpace(name)&&name==name.Trim()&&name.Length<=64&&!name.Any(Char.IsControl),"Message names require 1..64 trimmed characters.");}
  public void Assign(string target,string key){Bin.Require(Defaults.ContainsKey(target)||target!=null&&target.StartsWith("weapon:",StringComparison.Ordinal),"Choose an available pickup or locked door.");if(key==null||key==target){Assignments.Remove(target);return;}Text(key);Assignments[target]=key;}
  public void Remove(string key){Bin.Require(Added.Any(e=>e.Key==key),"Only added messages can be removed.");Added.RemoveAll(e=>e.Key==key);foreach(string target in Assignments.Where(p=>p.Value==key).Select(p=>p.Key).ToArray())Assignments.Remove(target);}
  public void Validate(Rom rom,AdditionalWeaponProject weapons){
   Bin.Require(Version==1&&rom!=null&&SourceSha256==rom.SourceHash&&Defaults!=null&&Overrides!=null&&Assignments!=null&&Added!=null,"Messages belong to another ROM or are incomplete.");
   var targets=NativeMessageCatalog.Read(rom);Bin.Require(Defaults.Count==targets.Count&&targets.All(t=>Defaults.ContainsKey(t.Key)),"The native message catalog is incomplete.");
   foreach(string text in Defaults.Values)NativeMessageCatalog.ValidateText(text);
   foreach(var change in Overrides){Bin.Require(Defaults.ContainsKey(change.Key),"Unknown native message override.");NativeMessageCatalog.ValidateText(change.Value);}
   var ids=new HashSet<string>();var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var entry in Added){Guid id;Bin.Require(entry!=null&&Guid.TryParseExact(entry.Key,"N",out id)&&entry.Key==id.ToString("N")&&ids.Add(entry.Key),"Added message identities must be distinct.");CheckName(entry.Name);Bin.Require(names.Add(entry.Name),"Added message names must be distinct.");NativeMessageCatalog.ValidateText(entry.Text);}
   foreach(var assignment in Assignments){Bin.Require(Defaults.ContainsKey(assignment.Key)||weapons!=null&&weapons.Entries.Any(e=>assignment.Key=="weapon:"+e.Key),"A message is assigned to an unavailable pickup.");Text(assignment.Value);}
  }
 }
}

