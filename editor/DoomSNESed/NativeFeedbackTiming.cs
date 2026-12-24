using System;using System.Linq;using System.ComponentModel;using System.Collections.Generic;
namespace DoomSNESed {
 // DoomFX rlmove7.a/rluse2.a message countdowns and rlstatus.a face lists.
 // All changes are native operands/data; no new helper or RAM allocation.
 public static class NativeFeedbackTiming {
  public const string Prefix="feedback.";public const int Faces=0x68b8;
  static readonly int[] Timers={0x2c51,0x37b3};
  static readonly byte[] FaceNumbers={2,14,16,18,20,22,4,6,8,10,12,24,26,28,30,32};
  public static bool Resolve(string key){int index;return key!=null&&key.StartsWith(Prefix,StringComparison.Ordinal)&&Int32.TryParse(key.Substring(Prefix.Length),out index)&&index>=0&&index<18;}
  public static void ValidateLayout(byte[] b){Bin.Require(b!=null&&b.Length>=0x200000&&!RomLayout.SourceBuilt(b),"Native feedback timing is mapped for the retail-based engine only.");foreach(int p in Timers)Bin.Require(b[p]==0xf0&&Bin.Matches(b,p+3,EngineRamLayout.Retail.WordInstruction(true,0,"MsgCount")),"Native message countdown instruction differs.");for(int i=0;i<16;i++)Bin.Require(b[Faces+i*3]<=62&&(b[Faces+i*3]&1)==0&&b[Faces+i*3+2]==255&&b[Faces+i*3+1]>=1,"Native status face animation table differs.");}
  static int Address(int field){Bin.Require(field>=0&&field<18,"Unknown native feedback timing field.");return field<2?Timers[field]+1:Faces+(field-2)*3+1;}
  public static int Read(byte[] b,int field){ValidateLayout(b);int p=Address(field);return field<2?Bin.U16(b,p):b[p];}
  public static int Get(EngineSettings s,byte[] b,int field){int original=Read(b,field),value;return s.Values!=null&&s.Values.TryGetValue(Prefix+field,out value)?Checked(field,value):original;}
  static int Checked(int field,int value){Bin.Require(value>=(field<2?0:1)&&value<=(field<2?18000:255),field<2?"Message duration must be 0..18000 native ticks; zero hides that message class.":"Face duration must be 1..255 native ticks.");return value;}
  public static void Set(EngineSettings s,byte[] b,int field,int value){int original=Read(b,field);Checked(field,value);if(s.Values==null)s.Values=new Dictionary<string,int>();if(value==original&&!(field>=3&&value==10&&NativeFaceControllerAllocation.Get(s,b)))s.Values.Remove(Prefix+field);else s.Values[Prefix+field]=value;}
  public static void Apply(Rom rom,byte[] target){var s=rom.Project.Engine;if(s==null||s.Values==null||!s.Values.Keys.Any(Resolve))return;ValidateLayout(rom.Bytes);ValidateLayout(target);foreach(var entry in s.Values.Where(v=>Resolve(v.Key))){int field=Int32.Parse(entry.Key.Substring(Prefix.Length)),value=Checked(field,entry.Value),p=Address(field);if(field<2){if(target[p]!=(byte)value)rom.Budget.EnginePatched++;if(target[p+1]!=(byte)(value>>8))rom.Budget.EnginePatched++;Bin.W16(target,p,value);}else{if(target[p]!=value)rom.Budget.EnginePatched++;target[p]=(byte)value;}}}
 }
 public sealed class NativeFeedbackMessageProperties {
  readonly EngineSettings settings;readonly byte[] bytes;
  public NativeFeedbackMessageProperties(EngineSettings s,byte[] b){settings=s;bytes=b;NativeFeedbackTiming.ValidateLayout(b);}
  [Category("Native message timing"),DisplayName("Pickup message duration (ticks)"),Description("How long the native red pickup message remains. 180 is about three seconds; 0 hides pickup messages. Native frame timing also depends on the ROM region. Text, rewards and sounds are unchanged.")]
  public int PickupTicks{get{return NativeFeedbackTiming.Get(settings,bytes,0);}set{NativeFeedbackTiming.Set(settings,bytes,0,value);}}
  [Category("Native message timing"),DisplayName("Locked-door message duration (ticks)"),Description("How long the blue/red/yellow key-required message remains. 180 is about three seconds; 0 hides these messages. The door's key requirement is unchanged.")]
  public int LockedDoorTicks{get{return NativeFeedbackTiming.Get(settings,bytes,1);}set{NativeFeedbackTiming.Set(settings,bytes,1,value);}}
 }
 public sealed class NativeFeedbackFaceProperties:ICustomTypeDescriptor {
  readonly EngineSettings settings;readonly byte[] bytes;public NativeFeedbackFaceProperties(EngineSettings s,byte[] b){settings=s;bytes=b;NativeFeedbackTiming.ValidateLayout(b);}
  sealed class Field:PropertyDescriptor {
   readonly int field;public Field(int f,string name,string category):base("Face"+f,new Attribute[]{new DisplayNameAttribute(name),new CategoryAttribute(category),new DescriptionAttribute(f==2?"Native repeat hold in ticks, 1..255. The single invulnerable face repeats while that state is active; this does not change invulnerability's lifetime.":"Native hold duration in ticks, 1..255. Changes this expression's duration, preserving its face image, health band and return-to-idle behavior. No additional ROM allocation.")}){field=f;}
   public override Type ComponentType{get{return typeof(NativeFeedbackFaceProperties);}}public override Type PropertyType{get{return typeof(int);}}public override bool IsReadOnly{get{return false;}}
   public override object GetValue(object c){var p=(NativeFeedbackFaceProperties)c;return NativeFeedbackTiming.Get(p.settings,p.bytes,field);}
   public override void SetValue(object c,object v){var p=(NativeFeedbackFaceProperties)c;NativeFeedbackTiming.Set(p.settings,p.bytes,field,Convert.ToInt32(v));OnValueChanged(c,EventArgs.Empty);}public override bool CanResetValue(object c){return false;}public override void ResetValue(object c){}public override bool ShouldSerializeValue(object c){return false;}
  }
  public PropertyDescriptorCollection GetProperties(){var result=new List<PropertyDescriptor>();result.Add(new Field(2,"Invulnerable expression (ticks)","Invulnerability"));string[] groups={"Pain expression","Weapon / major pickup grin","Heavy-damage ouch expression"};string[] health={"81-100% health","61-80% health","41-60% health","21-40% health","1-20% health"};for(int group=0;group<3;group++)for(int band=0;band<5;band++)result.Add(new Field(3+group*5+band,health[band]+" (ticks)",groups[group]));return new PropertyDescriptorCollection(result.ToArray());}
  public PropertyDescriptorCollection GetProperties(Attribute[] a){return GetProperties();}public AttributeCollection GetAttributes(){return AttributeCollection.Empty;}public string GetClassName(){return "Native status face timing";}public string GetComponentName(){return null;}public TypeConverter GetConverter(){return new TypeConverter();}public EventDescriptor GetDefaultEvent(){return null;}public PropertyDescriptor GetDefaultProperty(){return null;}public object GetEditor(Type t){return null;}public EventDescriptorCollection GetEvents(){return EventDescriptorCollection.Empty;}public EventDescriptorCollection GetEvents(Attribute[] a){return EventDescriptorCollection.Empty;}public object GetPropertyOwner(PropertyDescriptor p){return this;}
 }
}
