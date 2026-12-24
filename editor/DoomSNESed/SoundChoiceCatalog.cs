using System;using System.Linq;using System.ComponentModel;using System.Globalization;using System.Runtime.CompilerServices;
namespace DoomSNESed {
 internal interface ISoundChoiceContext {SoundChoiceCatalog SoundChoices{get;}}
 // UI metadata is shared per immutable ROM buffer. Export independently checks
 // the current source and target; this cache never authorizes a ROM write.
 internal sealed class SoundChoiceCatalog {
  static readonly ConditionalWeakTable<byte[],SoundChoiceCatalog> cache=new ConditionalWeakTable<byte[],SoundChoiceCatalog>();readonly string[] names;
  internal int Count{get{return names.Length;}}
  SoundChoiceCatalog(byte[] bytes){var catalog=AddedSoundCatalog.Find(bytes);names=Enum.GetValues(typeof(WeaponEffect)).Cast<WeaponEffect>().Select(e=>e.ToString()).Concat(catalog==null?new string[0]:catalog.Sounds.Select(s=>s.Name)).ToArray();}
  internal static SoundChoiceCatalog For(byte[] bytes){return cache.GetValue(bytes,b=>new SoundChoiceCatalog(b));}
  SoundChoiceCatalog(string[] labels){names=labels;}
  internal static SoundChoiceCatalog For(byte[] bytes,AddedSoundProject draft){
   var installed=For(bytes);if(draft==null)return installed;
   draft.Validate();Bin.Require(String.Equals(draft.SourceSha256,Bin.Hex(Bin.Hash(bytes)),StringComparison.OrdinalIgnoreCase)&&draft.SourceSoundCount==installed.Count,"Added sounds belong to a different source ROM.");
   return new SoundChoiceCatalog(installed.names.Take(107).Concat(draft.Slots.Select(s=>s.Name)).ToArray());
  }
  internal string Label(int id){return id<107?names[id]:id+" - "+names[id];}
 }
 public sealed class SoundChoiceConverter:EnumConverter {
  public SoundChoiceConverter():base(typeof(WeaponEffect)){}
  static bool Silent(ITypeDescriptorContext context){return context!=null&&context.Instance is AdditionalActorProperties&&context.PropertyDescriptor!=null&&context.PropertyDescriptor.Name!="FollowupSound";}
  static SoundChoiceCatalog Choices(ITypeDescriptorContext context){var owner=context==null?null:context.Instance as ISoundChoiceContext;return owner==null?null:owner.SoundChoices;}
  public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context){var choices=Choices(context);return choices==null?base.GetStandardValues(context):new StandardValuesCollection(Enumerable.Range(Silent(context)?-1:0,choices.Count+(Silent(context)?1:0)).Select(i=>(WeaponEffect)i).ToArray());}
  public override bool IsValid(ITypeDescriptorContext context,object value){var choices=Choices(context);if(choices==null)return base.IsValid(context,value);if(!(value is WeaponEffect)&&!(value is int))return false;int id=Convert.ToInt32(value);return id==-1&&Silent(context)||id>=0&&id<choices.Count;}
  public override object ConvertTo(ITypeDescriptorContext context,CultureInfo culture,object value,Type destinationType){var choices=Choices(context);if(choices!=null&&destinationType==typeof(string)&&(value is WeaponEffect||value is int)){int id=Convert.ToInt32(value);if(id==-1&&Silent(context))return "None";if(id>=0&&id<choices.Count)return choices.Label(id);}return base.ConvertTo(context,culture,value,destinationType);}
  public override object ConvertFrom(ITypeDescriptorContext context,CultureInfo culture,object value){var choices=Choices(context);var text=value as string;if(choices!=null&&text!=null){if(Silent(context)&&String.Equals(text,"None",StringComparison.OrdinalIgnoreCase))return (WeaponEffect)(-1);for(int i=0;i<choices.Count;i++)if(String.Equals(text,choices.Label(i),StringComparison.OrdinalIgnoreCase))return (WeaponEffect)i;object parsed;try{parsed=Enum.Parse(typeof(WeaponEffect),text,true);}catch(ArgumentException){throw new FormatException("Choose a sound included in this ROM.");}if(IsValid(context,parsed))return parsed;throw new FormatException("Choose a sound included in this ROM.");}return base.ConvertFrom(context,culture,value);}
 }
 public sealed class ActorVoiceChoiceConverter:EnumConverter {
  public ActorVoiceChoiceConverter():base(typeof(ActorVoice)){}
  static SoundChoiceCatalog Choices(ITypeDescriptorContext context){var owner=context==null?null:context.Instance as ISoundChoiceContext;return owner==null?null:owner.SoundChoices;}
  static ActorVoice[] VoiceOptions(SoundChoiceCatalog choices){return Enum.GetValues(typeof(EnemySound)).Cast<EnemySound>().Where(v=>EnemySounds.IsProgram((int)v)).Select(v=>(ActorVoice)(int)v).Concat(new[]{ActorVoice.None}).Concat(Enumerable.Range(0,choices.Count).Select(id=>(ActorVoice)(0xfe00+id))).Distinct().ToArray();}
  static string Label(SoundChoiceCatalog choices,int value){string known=Enum.GetName(typeof(ActorVoice),value);if(EnemySounds.IsProgram(value))return "Distance - "+(known??Enum.GetName(typeof(EnemySound),value)??value.ToString());if(known!=null)return known;int id=value-0xfe00;return id<107?id+" - "+choices.Label(id):choices.Label(id);}
  public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context){var choices=Choices(context);return choices==null?base.GetStandardValues(context):new StandardValuesCollection(VoiceOptions(choices));}
  public override bool IsValid(ITypeDescriptorContext context,object value){var choices=Choices(context);if(choices==null)return base.IsValid(context,value);if(!(value is ActorVoice)&&!(value is int))return false;int id=Convert.ToInt32(value);return id==(int)ActorVoice.None||EnemySounds.IsProgram(id)||id>=0xfe00&&id<0xfe00+choices.Count;}
  public override object ConvertTo(ITypeDescriptorContext context,CultureInfo culture,object value,Type destinationType){var choices=Choices(context);if(choices!=null&&destinationType==typeof(string)&&IsValid(context,value))return Label(choices,Convert.ToInt32(value));return base.ConvertTo(context,culture,value,destinationType);}
  public override object ConvertFrom(ITypeDescriptorContext context,CultureInfo culture,object value){var choices=Choices(context);var text=value as string;if(choices!=null&&text!=null){foreach(var voice in VoiceOptions(choices))if(String.Equals(text,Label(choices,(int)voice),StringComparison.OrdinalIgnoreCase))return voice;object parsed;try{parsed=Enum.Parse(typeof(ActorVoice),text,true);}catch(ArgumentException){throw new FormatException("Choose a voice included in this ROM.");}if(IsValid(context,parsed))return parsed;throw new FormatException("Choose a voice included in this ROM.");}return base.ConvertFrom(context,culture,value);}
 }
}
