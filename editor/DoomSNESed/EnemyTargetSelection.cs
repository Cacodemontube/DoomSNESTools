using System;using System.ComponentModel;using System.Globalization;using System.Linq;
namespace DoomSNESed {
 [TypeConverter(typeof(EnemyTargetSelectionConverter))]
 public enum EnemyTargetSelection {CurrentNonFriendlySpecies=-1,None=0,Soldier=1,Sergeant=2,Imp=4,Demon=8,Cacodemon=16,LostSoul=32,BaronOfHell=64,Cyberdemon=128,SpiderMastermind=256,AllEnemySpecies=511}
 public sealed class EnemyTargetSelectionConverter:EnumConverter {
  public EnemyTargetSelectionConverter():base(typeof(EnemyTargetSelection)){}
  static string Label(int value){if(value==-1)return "Current non-friendly species";if(value==0)return "No enemies";if(value==511)return "All enemy species";return string.Join(", ",EnemyEngine.Enemies.Where(e=>(value&(1<<e.Index))!=0).Select(e=>e.Name).ToArray());}
  public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context){var values=new[]{-1,0,1,2,4,8,16,32,64,128,256,511}.Select(v=>(EnemyTargetSelection)v).ToList();if(context!=null&&context.PropertyDescriptor!=null&&context.Instance is EnemyProperties){var current=(EnemyTargetSelection)context.PropertyDescriptor.GetValue(context.Instance);if(!values.Contains(current))values.Add(current);}return new StandardValuesCollection(values);}
  public override bool GetStandardValuesExclusive(ITypeDescriptorContext context){return true;}
  public override object ConvertTo(ITypeDescriptorContext context,CultureInfo culture,object value,Type destinationType){if(destinationType==typeof(string)&&value is EnemyTargetSelection)return Label((int)(EnemyTargetSelection)value);return base.ConvertTo(context,culture,value,destinationType);}
  public override object ConvertFrom(ITypeDescriptorContext context,CultureInfo culture,object value){if(value is string)foreach(EnemyTargetSelection choice in GetStandardValues(context))if((string)value==Label((int)choice))return choice;return base.ConvertFrom(context,culture,value);}
 }
 public static class EnemyTargetSettings {
  static int Friends(EngineSettings settings,byte[] rom){int mask=EnemyBehaviorSettings.Original(rom)[2];foreach(var e in EnemyEngine.Enemies){int value;if(settings.Values!=null&&settings.Values.TryGetValue(EnemyEngine.Key(e,"friendly"),out value)){Bin.Require(value==0||value==1,"Invalid friendly species setting.");mask=value!=0?mask|(1<<e.Index):mask&~(1<<e.Index);}}return mask;}
  public static EnemyTargetSelection Get(EngineSettings settings,byte[] rom,EnemyDefinition enemy){
   int value;bool explicitValue=settings.Values!=null&&settings.Values.TryGetValue(EnemyEngine.Key(enemy,"targetMask"),out value);
   int defaults=511&~Friends(settings,rom);int mask=explicitValue?settings.Values[EnemyEngine.Key(enemy,"targetMask")]:(EnemyBehaviorFormat.InstalledSize(rom)==EnemySpeciesBehaviorFormat.Size||ActorBehaviorOwnedFormat.Find(rom)!=null)?EnemyBehaviorSettings.TargetMasks(rom)[enemy.Index]:defaults;
   return (EnemyTargetSelection)(mask==defaults?-1:mask);
  }
  public static void Set(EngineSettings settings,byte[] rom,EnemyDefinition enemy,EnemyTargetSelection selection){
   int value=(int)selection;Bin.Require(value>=-1&&value<=511,"Choose a valid enemy target species.");EnemyLedges.Verify(rom);int mask=value==-1?511&~Friends(settings,rom):value;
   if(value==-1&&EnemyBehaviorFormat.InstalledSize(rom)!=EnemySpeciesBehaviorFormat.Size&&ActorBehaviorOwnedFormat.Find(rom)==null){if(settings.Values!=null)settings.Values.Remove(EnemyEngine.Key(enemy,"targetMask"));return;}
   EnemyEngine.Set(settings,rom,enemy,"targetMask",mask);
  }
 }
}

