using System;using System.ComponentModel;using System.Globalization;using System.Linq;
namespace DoomSNESed {
 public sealed class EnemyAttackConverter:EnumConverter {
  public EnemyAttackConverter():base(typeof(EnemyAttack)){}
  static string Label(EnemyAttack attack){switch(attack){case EnemyAttack.NotAvailable:return "Not used by this enemy";case EnemyAttack.Hitscan:return "Hitscan shot";case EnemyAttack.ImpFireball:return "Imp fireball";case EnemyAttack.CacodemonFireball:return "Cacodemon fireball";case EnemyAttack.BaronFireball:return "Baron fireball";default:return attack.ToString();}}
  public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context){return new StandardValuesCollection(Enum.GetValues(typeof(EnemyAttack)).Cast<EnemyAttack>().Where(a=>a!=EnemyAttack.NotAvailable).ToArray());}
  public override object ConvertTo(ITypeDescriptorContext context,CultureInfo culture,object value,Type destination){if(destination==typeof(string)&&value is EnemyAttack)return Label((EnemyAttack)value);return base.ConvertTo(context,culture,value,destination);}
  public override object ConvertFrom(ITypeDescriptorContext context,CultureInfo culture,object value){var text=value as string;if(text!=null)foreach(EnemyAttack attack in Enum.GetValues(typeof(EnemyAttack)))if(string.Equals(text,Label(attack),StringComparison.OrdinalIgnoreCase))return attack;return base.ConvertFrom(context,culture,value);}
 }
}
