using System;using System.ComponentModel;using System.Linq;
namespace DoomSNESed {
 public static class PlayerSounds {
  public static readonly string[] Keys={"player.sound.pain","player.sound.death","player.sound.pickup","player.sound.useFailed","player.sound.useSuccess"};
  public static readonly int[] Addresses={0x544,0x3a5,0x2c58,0x356c,0x3567};
  static readonly byte[][] Tails={new byte[]{0x94,0xff,0x86,0xd7,1},new byte[]{0x94,0xff,0x86,0xd7,1},new byte[]{0x94,0xff,0x86,0xd7,1},new byte[]{0x3d,0xab,0xaa,0xff,0x86,0xd7,1},new byte[]{5,3,1,0xa3}};
  public static bool Resolve(string key){return Array.IndexOf(Keys,key)>=0;}
  static int Read(byte[] b,int field,int count=107){Bin.Require(count>=107&&count<=120&&field>=0&&field<Keys.Length,"Invalid player sound context.");Bin.Require(!RomLayout.SourceBuilt(b),"Player sound mappings for relocated engines are not verified.");int p=Addresses[field];Bin.Require(b[p-1]==0xa3&&b[p]<count,"Unsupported player sound instruction.");for(int i=0;i<Tails[field].Length;i++)Bin.Require(b[p+1+i]==Tails[field][i],"Unsupported player sound callback.");return b[p];}
  public static int Get(EngineSettings s,byte[] b,int field){return Get(s,b,field,107);}
  internal static int Get(EngineSettings s,byte[] b,int field,int count){int original=Read(b,field,count),value;int effect=s.Values!=null&&s.Values.TryGetValue(Keys[field],out value)?value:original;Bin.Require(effect>=0&&effect<count,"Player sound is outside this catalog.");return effect;}
  public static void Set(EngineSettings s,byte[] b,int field,int value){Set(s,b,field,value,107);}
  internal static int GetDraft(EngineSettings s,byte[] b,int field,AddedSoundProject draft){int original=Read(b,field,SoundChoiceCatalog.For(b).Count),value;int count=draft==null?SoundChoiceCatalog.For(b).Count:107+draft.Slots.Count;int result=s.Values!=null&&s.Values.TryGetValue(Keys[field],out value)?(draft==null?value:draft.MapReferenceEffect(value)):(draft==null?original:draft.MapSourceEffect(original));Bin.Require(result>=0&&result<count,"Player sound is outside the desired catalog.");return result;}
  internal static void SetDraft(EngineSettings s,byte[] b,int field,int value,AddedSoundProject draft){int original=Read(b,field,SoundChoiceCatalog.For(b).Count);int count=draft==null?SoundChoiceCatalog.For(b).Count:107+draft.Slots.Count;Bin.Require(value>=0&&value<count,"Choose a sound in the desired catalog.");Bin.Require(draft==null||draft.ReferenceKeys==null||draft.ReferenceKeys.SequenceEqual(draft.Slots.Select(x=>x.Key)),"Apply sound layout changes before editing assignments.");if(draft!=null)original=draft.MapSourceEffect(original);if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==original)s.Values.Remove(Keys[field]);else s.Values[Keys[field]]=value;}
  internal static void Set(EngineSettings s,byte[] b,int field,int value,int count){int original=Read(b,field,count);Bin.Require(value>=0&&value<count,"Choose a native sound effect.");if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==original)s.Values.Remove(Keys[field]);else s.Values[Keys[field]]=value;}
  public static void Apply(Rom rom,byte[] target){var changes=Enumerable.Range(0,Keys.Length).Where(f=>rom.Project.Engine.Values.ContainsKey(Keys[f])).ToArray();if(changes.Length==0)return;var sourceCatalog=AddedSoundCatalog.Find(rom.Bytes);var targetCatalog=AddedSoundCatalog.Find(target);int sourceCount=sourceCatalog==null?107:107+sourceCatalog.Sounds.Length,count=targetCatalog==null?107:107+targetCatalog.Sounds.Length;foreach(int field in changes){Read(rom.Bytes,field,sourceCount);int value=rom.Project.Engine.Values[Keys[field]];Bin.Require(value>=0&&value<count,"Player sound is outside the installed catalog.");}foreach(int field in changes){int value=rom.Project.Engine.Values[Keys[field]],p=Addresses[field];if(target[p]!=value)rom.Budget.EnginePatched++;target[p]=(byte)value;}}
 }
 public sealed class PlayerSoundProperties:ISoundChoiceContext {
  readonly SoundChoiceCatalog soundChoices;SoundChoiceCatalog ISoundChoiceContext.SoundChoices{get{return soundChoices;}}
  readonly EngineSettings settings;readonly byte[] bytes;readonly AddedSoundProject soundDraft;
  public PlayerSoundProperties(EngineSettings s,byte[] b,AddedSoundProject added=null){soundDraft=added;settings=s;bytes=b;soundChoices=SoundChoiceCatalog.For(b,added);for(int f=0;f<5;f++)PlayerSounds.GetDraft(s,b,f,soundDraft);}
  WeaponEffect Get(int f){return (WeaponEffect)PlayerSounds.GetDraft(settings,bytes,f,soundDraft);}void Set(int f,WeaponEffect v){PlayerSounds.SetDraft(settings,bytes,f,(int)v,soundDraft);}
  [Category("Player"),DisplayName("Pain"),Description("Native hurt callback. Retains the game's suppression of repeated pain sounds in the same update.")]
  [TypeConverter(typeof(SoundChoiceConverter))]
  public WeaponEffect Pain {get{return Get(0);}set{Set(0,value);}}
  [Category("Player"),DisplayName("Death")]
  [TypeConverter(typeof(SoundChoiceConverter))]
  public WeaponEffect Death {get{return Get(1);}set{Set(1,value);}}
  [Category("Interaction"),DisplayName("Item pickup"),Description("Shared sound played by the native successful item-pickup callback.")]
  [TypeConverter(typeof(SoundChoiceConverter))]
  public WeaponEffect Pickup {get{return Get(2);}set{Set(2,value);}}
  [Category("Interaction"),DisplayName("Nothing to use")]
  [TypeConverter(typeof(SoundChoiceConverter))]
  public WeaponEffect UseFailed {get{return Get(3);}set{Set(3,value);}}
  [Category("Interaction"),DisplayName("Successful use"),Description("Player's successful use/operate callback. Door and platform world sounds remain independent.")]
  [TypeConverter(typeof(SoundChoiceConverter))]
  public WeaponEffect UseSuccess {get{return Get(4);}set{Set(4,value);}}
 }
}
