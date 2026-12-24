using System;using System.Linq;using System.Collections.Generic;using System.ComponentModel;using System.Globalization;
namespace DoomSNESed {
 [TypeConverter(typeof(FriendlyEnumConverter))]public enum NativeSectorDamage {None=0,Low=7,Medium=5,High=16,ExitDamage=11}
 [TypeConverter(typeof(FriendlyEnumConverter))]public enum NativeSectorLighting {None=0,RandomBlink=1,HalfSecondBlink=2,OneSecondBlink=3,Glow=8}
 public static class NativeSectorActions {
  public const int GsuTable=0x5656,TaskTable=0x1f3df5;
  public static readonly int[] Slots={6,10,14,15};
  static readonly int[] NativeCode={0xd69a,0xd69a,0xd69a,0xd69a,0xd6bb,0xd6c0,0xd69a,0xd6c5,0xd69a,0xd6ea,0xd69a,0xd6a3,0xd69a,0xd69a,0xd69a,0xd69a,0xd6bb};
  static readonly int[] NativeTasks={0,0xd89e,0xd8f1,0xd8e5,0xd8f1,0,0,0,0xd92e,0,0,0,0xd8e5,0xd8f1,0,0,0};
  static string Key(int slot,string field){Bin.Require(Slots.Contains(slot)&&(field=="damage"||field=="lighting"),"Choose custom sector slot6,10,14 or15 and a supported field.");return "actions.sector."+slot+"."+field;}
  public static bool Resolve(string key){if(key==null)return false;var parts=key.Split('.');int slot;return parts.Length==4&&parts[0]=="actions"&&parts[1]=="sector"&&int.TryParse(parts[2],out slot)&&Slots.Contains(slot)&&(parts[3]=="damage"||parts[3]=="lighting")&&key==Key(slot,parts[3]);}
  static int DamageFrom(int pointer){foreach(NativeSectorDamage effect in Enum.GetValues(typeof(NativeSectorDamage)))if(NativeCode[(int)effect]==pointer)return (int)effect;throw new System.IO.InvalidDataException("Custom sector damage uses an unmapped native callback.");}
  static int LightingFrom(int pointer){foreach(NativeSectorLighting effect in Enum.GetValues(typeof(NativeSectorLighting)))if(NativeTasks[(int)effect]==pointer)return (int)effect;throw new System.IO.InvalidDataException("Custom sector lighting uses an unmapped native task.");}
  public static void Verify(byte[] bytes){EnvironmentEngine.VerifyClock(bytes);for(int slot=0;slot<=16;slot++){int p=GsuTable+slot*4;Bin.Require(bytes[p]==0xff&&bytes[p+3]==1,"Native sector action jump table differs.");int code=Bin.U16(bytes,p+1),task=slot==0?0:Bin.U16(bytes,TaskTable+(slot-1)*2);if(Slots.Contains(slot)){DamageFrom(code);LightingFrom(task);}else Bin.Require(code==NativeCode[slot]&&task==NativeTasks[slot],"Native sector action table differs from the verified engine.");}}
  public static int Get(EngineSettings settings,byte[] bytes,int slot,string field){string key=Key(slot,field);Verify(bytes);int value;if(settings!=null&&settings.Values!=null&&settings.Values.TryGetValue(key,out value)){Validate(field,value);return value;}return field=="damage"?DamageFrom(Bin.U16(bytes,GsuTable+slot*4+1)):LightingFrom(Bin.U16(bytes,TaskTable+(slot-1)*2));}
  static void Validate(string field,int value){Bin.Require(Enum.IsDefined(field=="damage"?typeof(NativeSectorDamage):typeof(NativeSectorLighting),value),"Choose a supported native sector operation.");}
  public static void Set(EngineSettings settings,byte[] bytes,int slot,string field,int value){Validate(field,value);int original=Get(new EngineSettings(),bytes,slot,field);if(settings.Values==null)settings.Values=new Dictionary<string,int>();string key=Key(slot,field);if(original==value)settings.Values.Remove(key);else settings.Values[key]=value;}
  public static bool Enabled(EngineSettings settings,byte[] bytes,int slot){return Slots.Contains(slot)&&(Get(settings,bytes,slot,"damage")!=0||Get(settings,bytes,slot,"lighting")!=0);}
  public static bool HasLighting(EngineSettings settings,byte[] bytes,int slot){if(new[]{1,2,3,4,8,12,13}.Contains(slot))return true;return Slots.Contains(slot)&&!RomLayout.SourceBuilt(bytes)&&Get(settings,bytes,slot,"lighting")!=0;}
  public static void Apply(Rom rom,byte[] target){var settings=rom.Project.Engine;if(settings==null||settings.Values==null||!settings.Values.Keys.Any(Resolve))return;Verify(rom.Bytes);Verify(target);var changes=settings.Values.Where(v=>Resolve(v.Key)).ToArray();foreach(var change in changes)Validate(change.Key.Split('.')[3],change.Value);foreach(var change in changes){var parts=change.Key.Split('.');int slot=int.Parse(parts[2],CultureInfo.InvariantCulture),p=parts[3]=="damage"?GsuTable+slot*4+1:TaskTable+(slot-1)*2,value=parts[3]=="damage"?NativeCode[change.Value]:NativeTasks[change.Value];for(int i=0;i<2;i++){byte next=(byte)(value>>(i*8));if(target[p+i]!=next)rom.Budget.EnginePatched++;target[p+i]=next;}}Verify(target);}
 }
 [TypeConverter(typeof(ExpandableObjectConverter))]public sealed class NativeSectorActionProperties {
  readonly EngineSettings settings;readonly byte[] bytes;readonly int slot;
  public NativeSectorActionProperties(EngineSettings s,byte[] b,int type){settings=s;bytes=b;slot=type;NativeSectorActions.Verify(b);}
  [Category("Identity"),DisplayName("Sector effect number"),ReadOnly(true)]public int Number{get{return slot;}}
  [Category("Native operations"),DisplayName("Damage behavior"),Description("Combine a native damage handler with an independent lighting task. Damage retains native grounded-player, radiation-suit, armor and timing rules. Exit damage also retains the original low-health exit behavior. Secret counting remains on native sector9.")]
  public NativeSectorDamage Damage{get{return (NativeSectorDamage)NativeSectorActions.Get(settings,bytes,slot,"damage");}set{NativeSectorActions.Set(settings,bytes,slot,"damage",(int)value);}}
  [Category("Native operations"),DisplayName("Lighting behavior"),Description("Uses native light/dark levels from each sector. Custom blink phases can differ from stock sector types; random blinking uses the native random table. Lighting consumes one of the map's48 native task slots.")]
  public NativeSectorLighting Lighting{get{return (NativeSectorLighting)NativeSectorActions.Get(settings,bytes,slot,"lighting");}set{NativeSectorActions.Set(settings,bytes,slot,"lighting",(int)value);}}
  [Category("Storage"),ReadOnly(true)]public string Storage{get{return "Existing ROM bytes; lighting uses task slots.";}}
  public override string ToString(){return "Sector "+slot+": "+Damage+" / "+Lighting;}
 }
 public sealed class SectorActionEffectConverter:EnumConverter {
  public SectorActionEffectConverter():base(typeof(SectorEffect)){}
  public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context){var values=Enum.GetValues(typeof(SectorEffect)).Cast<object>().ToList();var rom=Context.Rom;if(rom!=null&&!RomLayout.SourceBuilt(rom.Bytes))foreach(int slot in NativeSectorActions.Slots)if(NativeSectorActions.Enabled(rom.Project.Engine,rom.Bytes,slot))values.Add((SectorEffect)slot);return new StandardValuesCollection(values.OrderBy(v=>Convert.ToInt32(v)).ToArray());}
  public override object ConvertTo(ITypeDescriptorContext context,CultureInfo culture,object value,Type type){if(type==typeof(string)&&value!=null&&NativeSectorActions.Slots.Contains(Convert.ToInt32(value)))return Convert.ToInt32(value)+" / Custom sector action";return new FriendlyEnumConverter(typeof(SectorEffect)).ConvertTo(context,culture,value,type);}
  public override object ConvertFrom(ITypeDescriptorContext context,CultureInfo culture,object value){var text=value as string;if(text!=null&&text.Contains(" / Custom sector action")){int slot=int.Parse(text.Split('/')[0],CultureInfo.InvariantCulture);Bin.Require(Context.Rom!=null&&NativeSectorActions.Enabled(Context.Rom.Project.Engine,Context.Rom.Bytes,slot),"Configure this custom sector action in DoomSNESconv first.");return (SectorEffect)slot;}return new FriendlyEnumConverter(typeof(SectorEffect)).ConvertFrom(context,culture,value);}
 }
 public sealed class NativeSectorDamageProperties {
  [Category("Damage timing"),DisplayName("Independent floor-damage clock"),Description("Use a separate per-map damage clock instead of the shared one-second timer. Lighting and other Timer1 users keep their native timing. Reserves1584 bytes in bank5e and one inactive movable state slot; if the pool is full, damage safely uses the native timer. Off by default. Disabling keeps its helper for reuse.")]
  public bool Independent{get{return NativeSectorDamageTimerSettings.Get(settings,bytes,0)!=0;}set{NativeSectorDamageTimerSettings.Set(settings,bytes,0,value?1:0);}}
  [Category("Damage timing"),DisplayName("Damage interval (ticks)"),Description("1..18000 ticks at60 ticks per nominal second; default60. Used when the independent clock is enabled. Advances once per active engine update using elapsed frame time, retains fractional phase, and resets with the map. At most one hit per engine update. Shared by stock/custom damaging floors; ground, radiation-suit and death checks remain.")]
  public int DamageInterval{get{return NativeSectorDamageTimerSettings.Get(settings,bytes,1);}set{NativeSectorDamageTimerSettings.Set(settings,bytes,1,value);}}
  [Category("Damage and exit sectors"),DisplayName("Exit below health"),Description("Exit-damage sectors finish the level below this health amount, after their native damage check. Default11; range1..127. The next-level command stays11 independently of this threshold. Shared by sector11 and custom Exit damage profiles. Changing this needs144 ROM bytes in bank5e; no extra RAM.")]
  public int ExitHealth{get{return NativeSectorExitSettings.Get(settings,bytes);}set{NativeSectorExitSettings.Set(settings,bytes,value);}}
  readonly EngineSettings settings;readonly byte[] bytes;
  public NativeSectorDamageProperties(EngineSettings s,byte[] b){settings=s;bytes=b;foreach(string name in new[]{"sector.damageLow","sector.damageMedium","sector.damageHigh"})EnvironmentEngine.Get(s,b,name);}
  [Category("Shared sector damage"),DisplayName("Low damage (health points)"),Description("Native low-damage amount, originally5. Shared by sector7 and custom slots using Low; radiation suit and grounded-player checks are retained.")]
  public int Low{get{return EnvironmentEngine.Get(settings,bytes,"sector.damageLow");}set{EnvironmentEngine.Set(settings,bytes,"sector.damageLow",value);}}
  [Category("Shared sector damage"),DisplayName("Medium damage (health points)")]
  public int Medium{get{return EnvironmentEngine.Get(settings,bytes,"sector.damageMedium");}set{EnvironmentEngine.Set(settings,bytes,"sector.damageMedium",value);}}
  [Category("Shared sector damage"),DisplayName("High damage (health points)"),Description("Native high-damage amount, originally20. Shared by sectors4/16, exit damage and custom High/Exit profiles. Existing native armor/timing rules apply.")]
  public int High{get{return EnvironmentEngine.Get(settings,bytes,"sector.damageHigh");}set{EnvironmentEngine.Set(settings,bytes,"sector.damageHigh",value);}}
 }
 public sealed class NativeSectorActionTarget {public int Number;}
 public sealed class NativeLinedefActionTarget {public int Number;}
 public sealed class NativeLinedefActionProperties:ICustomTypeDescriptor {
  readonly Rom source;readonly EngineSettings settings;readonly int number;readonly object parameters;
  public NativeLinedefActionProperties(Rom rom,EngineSettings settings,int id){source=rom;this.settings=settings;number=id;WorldEnvironmentGroup? group=EngineActions.Doors[id]!=0?(WorldEnvironmentGroup?)WorldEnvironmentGroup.Doors:EngineActions.Lifts[id]!="0"?WorldEnvironmentGroup.Lifts:EngineActions.Floors[id]!="0"?WorldEnvironmentGroup.Floors:EngineActions.Ceilings[id]!="0"?WorldEnvironmentGroup.Ceilings:new[]{13,35}.Contains(id)?(WorldEnvironmentGroup?)WorldEnvironmentGroup.Lighting:null;parameters=group.HasValue?EnvironmentEngine.Properties(group.Value,settings,rom.Bytes):null;}
  [Category("Identity"),DisplayName("Native linedef action"),ReadOnly(true)]public int Number{get{return number;}}
  [Category("Identity"),DisplayName("Native template name"),ReadOnly(true)]public string Name{get{return new FriendlyEnumConverter(typeof(NativeAction)).ConvertToString((NativeAction)number);}}
  [Category("Action definition"),DisplayName("Repeatable activation"),RefreshProperties(RefreshProperties.All),Description("Choose a compatible native once/repeat callback for this action number. Changes affect every linedef using this ID. Native switch debounce, tag rules and task limits still apply. Read-only when the source has no compatible pair.")]
  public bool Repeatable{get{return NativeLineActions.Repeatable(settings,source.Bytes,number);}set{NativeLineActions.SetRepeat(settings,source.Bytes,number,value);}}
  [Category("Action definition"),DisplayName("Tagged door behavior"),RefreshProperties(RefreshProperties.All),Description("For compatible tagged Use doors, choose native open-and-stay or open/wait/close behavior without changing tags or geometry. Repetition is independent. Uses the existing dispatch word; no new ROM allocation.")]
  public NativeDoorUseBehavior DoorBehavior{get{return NativeLineActions.DoorMode(settings,source.Bytes,number);}set{NativeLineActions.SetDoorMode(settings,source.Bytes,number,value);}}
  [Category("Usage"),DisplayName("Lines in loaded ROM"),ReadOnly(true)]public int Lines{get{return source.Project.Maps.Sum(m=>m.Walls.Count(w=>w.Type==number));}}
  [Category("Shared native behavior"),TypeConverter(typeof(ExpandableObjectConverter)),Description("Expand to edit this native action family's shared timings, speeds and damage. Changes also affect other actions using the same native routine. Teleport/exit actions have no invented timing parameters.")]
  public object Parameters{get{return parameters;}}
  public AttributeCollection GetAttributes(){return TypeDescriptor.GetAttributes(GetType());}
  public string GetClassName(){return TypeDescriptor.GetClassName(GetType());}
  public string GetComponentName(){return null;}
  public TypeConverter GetConverter(){return TypeDescriptor.GetConverter(GetType());}
  public EventDescriptor GetDefaultEvent(){return null;}
  public PropertyDescriptor GetDefaultProperty(){return null;}
  public object GetEditor(Type type){return null;}
  public EventDescriptorCollection GetEvents(){return TypeDescriptor.GetEvents(GetType());}
  public EventDescriptorCollection GetEvents(Attribute[] attributes){return TypeDescriptor.GetEvents(GetType(),attributes);}
  public PropertyDescriptorCollection GetProperties(){return GetProperties(new Attribute[0]);}
  public PropertyDescriptorCollection GetProperties(Attribute[] attributes){return new PropertyDescriptorCollection(TypeDescriptor.GetProperties(GetType(),attributes).Cast<PropertyDescriptor>().Where(p=>(p.Name!="DoorBehavior"||NativeLineActions.CanChangeDoorMode(number))&&(p.Name!="Parameters"||parameters!=null)).Select(p=>p.Name=="Repeatable"&&!NativeLineActions.CanRepeat(number)?TypeDescriptor.CreateProperty(GetType(),p,ReadOnlyAttribute.Yes):p).ToArray());}
  public object GetPropertyOwner(PropertyDescriptor property){return this;}

 }
}
