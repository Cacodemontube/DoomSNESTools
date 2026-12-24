using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
namespace DoomSNESed {
 // rlrgb.a native pointer/duration programs. The berserk base alias points
 // inside the same three-frame list and is deliberately kept intact.
 public static class NativePaletteAnimations {
  public const string Prefix="palette.animation.";
  public static readonly int[] Offsets={0,6,12,26,32,42,56,74,80,90,104,122,144,170,200};
  public static readonly int[] Counts={1,1,3,1,2,3,4,1,2,3,4,5,6,7,8};
  public static readonly string[] Names=new[]{"Normal","Radiation suit","Berserk"}.Concat(Enumerable.Range(1,4).Select(i=>"Pickup strength "+i)).Concat(Enumerable.Range(1,8).Select(i=>"Damage strength "+i)).ToArray();
  static readonly int[] NativeTable={0,6,12,0,6,20,26,32,42,56,74,80,90,104,122,144,170,200};
  static int Address(int list,int frame,bool ticks){Bin.Require(list>=0&&list<Counts.Length&&frame>=0&&frame<Counts[list],"Choose an existing native palette-animation step.");return PaletteEffectSettings.Animations+Offsets[list]+frame*4+(ticks?2:0);}
  public static void Validate(byte[] bytes){
   Bin.Require(bytes!=null&&bytes.Length>=0x200000&&!RomLayout.SourceBuilt(bytes),"Palette animations require a supported retail-layout ROM.");
   for(int i=0;i<NativeTable.Length;i++)Bin.Require(Bin.U16(bytes,PaletteEffectSettings.Table+i*2)==NativeTable[i],"Native palette list pointer differs.");
   for(int list=0;list<Counts.Length;list++){for(int step=0;step<Counts[list];step++){int p=Address(list,step,false),pointer=Bin.U16(bytes,p),ticks=Bin.U16(bytes,p+2);Bin.Require(pointer>=PaletteEffectSettings.PalettePointer&&(pointer-PaletteEffectSettings.PalettePointer)%512==0&&(pointer-PaletteEffectSettings.PalettePointer)/512<14&&ticks>=1&&ticks<=32767,"Native palette image or duration is invalid.");}Bin.Require(Bin.U16(bytes,Address(list,Counts[list]-1,false)+4)==0,"Native palette animation terminator differs.");}
  }
  static string Key(int list,int frame,bool ticks){Address(list,frame,ticks);return Prefix+list+"."+frame+"."+(ticks?"ticks":"palette");}
  static bool Decode(string key,out int list,out int frame,out bool ticks){list=frame=-1;ticks=false;if(key==null||!key.StartsWith(Prefix,StringComparison.Ordinal))return false;string[] parts=key.Substring(Prefix.Length).Split('.');if(parts.Length!=3||!Int32.TryParse(parts[0],out list)||!Int32.TryParse(parts[1],out frame)||list<0||list>=Counts.Length||frame<0||frame>=Counts[list]||(parts[2]!="ticks"&&parts[2]!="palette"))return false;ticks=parts[2]=="ticks";return key==Key(list,frame,ticks);}
  public static bool Resolve(string key){int list,frame;bool ticks;return Decode(key,out list,out frame,out ticks);}
  static int Checked(bool ticks,int value){Bin.Require(value>=(ticks?1:0)&&value<=(ticks?32767:13),ticks?"Palette hold must be 1..32767 native ticks.":"Select a native gameplay palette from 0..13.");return value;}
  public static int Get(EngineSettings settings,byte[] bytes,int list,int frame,bool ticks){Validate(bytes);string key=Key(list,frame,ticks);int value;if(settings.Values!=null&&settings.Values.TryGetValue(key,out value))return Checked(ticks,value);int original=Bin.U16(bytes,Address(list,frame,ticks));return ticks?original:(original-PaletteEffectSettings.PalettePointer)/512;}
  public static void Set(EngineSettings settings,byte[] bytes,int list,int frame,bool ticks,int value){Validate(bytes);string key=Key(list,frame,ticks);Checked(ticks,value);int original=Bin.U16(bytes,Address(list,frame,ticks));if(!ticks)original=(original-PaletteEffectSettings.PalettePointer)/512;if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(value==original)settings.Values.Remove(key);else settings.Values[key]=value;}
  public static void Swap(EngineSettings settings,byte[] bytes,int list,int first,int second){int a=Get(settings,bytes,list,first,false),b=Get(settings,bytes,list,first,true),c=Get(settings,bytes,list,second,false),d=Get(settings,bytes,list,second,true);Set(settings,bytes,list,first,false,c);Set(settings,bytes,list,first,true,d);Set(settings,bytes,list,second,false,a);Set(settings,bytes,list,second,true,b);}
  public static void Apply(Rom rom,byte[] target){var settings=rom.Project.Engine;if(settings==null||settings.Values==null||!settings.Values.Keys.Any(Resolve))return;Validate(rom.Bytes);Validate(target);foreach(var item in settings.Values.Where(v=>Resolve(v.Key))){int list,frame;bool ticks;Decode(item.Key,out list,out frame,out ticks);int value=Checked(ticks,item.Value),p=Address(list,frame,ticks);if(!ticks)value=PaletteEffectSettings.PalettePointer+512*value;for(int b=0;b<2;b++){byte next=(byte)(value>>(8*b));if(target[p+b]!=next)rom.Budget.EnginePatched++;target[p+b]=next;}}}
 }
 public sealed class NativePaletteAnimationProperties:ICustomTypeDescriptor {
  readonly EngineSettings settings;readonly byte[] bytes;
  public NativePaletteAnimationProperties(EngineSettings changes,byte[] source){settings=changes;bytes=source;NativePaletteAnimations.Validate(bytes);}
  sealed class Field:PropertyDescriptor {
   readonly int list,frame;readonly bool ticks;
   public Field(int l,int f,bool t):base("Palette"+l+"Step"+f+(t?"Ticks":"Image"),new Attribute[]{new CategoryAttribute(NativePaletteAnimations.Names[l]),new DisplayNameAttribute("Step "+(f+1)+(t?" hold (ticks)":" palette")),new DescriptionAttribute(t?"Native duration, 1..32767 ticks. Animation uses the existing list capacity and repeats at its native terminator. Berserk's base state shares its last frame.":"Native palette: 0 normal, 1..8 damage/red, 9..12 pickup/gold, 13 radiation/green. Existing tint-strength controls affect the selected palettes. Native list pointers, triggers and return behavior are retained.")}){list=l;frame=f;ticks=t;}
   public override Type ComponentType{get{return typeof(NativePaletteAnimationProperties);}}public override Type PropertyType{get{return typeof(int);}}public override bool IsReadOnly{get{return false;}}
   public override object GetValue(object c){var p=(NativePaletteAnimationProperties)c;return NativePaletteAnimations.Get(p.settings,p.bytes,list,frame,ticks);}public override void SetValue(object c,object v){var p=(NativePaletteAnimationProperties)c;NativePaletteAnimations.Set(p.settings,p.bytes,list,frame,ticks,Convert.ToInt32(v));OnValueChanged(c,EventArgs.Empty);}public override bool CanResetValue(object c){return false;}public override void ResetValue(object c){}public override bool ShouldSerializeValue(object c){return false;}
  }
  public PropertyDescriptorCollection GetProperties(){var result=new List<PropertyDescriptor>();for(int list=0;list<NativePaletteAnimations.Counts.Length;list++)for(int step=0;step<NativePaletteAnimations.Counts[list];step++){result.Add(new Field(list,step,false));result.Add(new Field(list,step,true));}return new PropertyDescriptorCollection(result.ToArray());}
  public PropertyDescriptorCollection GetProperties(Attribute[] attributes){return GetProperties();}public AttributeCollection GetAttributes(){return AttributeCollection.Empty;}public string GetClassName(){return "Native palette animations";}public string GetComponentName(){return null;}public TypeConverter GetConverter(){return new TypeConverter();}public EventDescriptor GetDefaultEvent(){return null;}public PropertyDescriptor GetDefaultProperty(){return null;}public object GetEditor(Type type){return null;}public EventDescriptorCollection GetEvents(){return EventDescriptorCollection.Empty;}public EventDescriptorCollection GetEvents(Attribute[] attributes){return EventDescriptorCollection.Empty;}public object GetPropertyOwner(PropertyDescriptor descriptor){return this;}
 }
}
