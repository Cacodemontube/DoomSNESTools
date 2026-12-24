using System;using System.IO;using System.Linq;
namespace DoomSNESed {
 public static class WeaponDamageTests {
  static void Check(bool ok,string message){Bin.Require(ok,"Weapon damage: "+message);}
  public static void Run(string path,string output){Directory.CreateDirectory(output);string resources=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"editor-data");var rom=new Rom(path,resources);byte[] expected=(byte[])rom.Bytes.Clone();int changed=0;
   for(int w=0;w<5;w++){var props=new WeaponDamageProperties(rom.Project.Engine,rom.Bytes,WeaponEngine.Weapons[w]);props.Damage=17+w;props.Rolls=DamageRolls.Sixteen;int p=WeaponDamage.Addresses[w];Bin.W16(expected,p,((17+w)<<8)|15);Check(props.Damage==17+w&&props.Rolls==DamageRolls.Sixteen,"property values");}
   var fist=new FistDamageProperties(rom.Project.Engine,rom.Bytes,WeaponEngine.Weapons[0]);fist.BerserkDamage=60;fist.BerserkRolls=DamageRolls.Four;Bin.W16(expected,0xbcd,(60<<8)|3);for(int p=0;p<expected.Length;p++)if(expected[p]!=rom.Bytes[p])changed++;WadConverter.Checksum(expected);byte[] built=rom.Compile();Check(built.SequenceEqual(expected),"unexpected export bytes");Check(rom.Budget.EnginePatched==changed&&rom.Budget.EngineAllocated==0,"meter accounting");File.WriteAllBytes(Path.Combine(output,"damage.sfc"),built);rom.SavePatch(Path.Combine(output,"damage.dse"),built);rom.SaveProject(Path.Combine(output,"damage.sned"));var reopen=new Rom(path,resources);reopen.LoadProject(Path.Combine(output,"damage.sned"));Check(reopen.Compile().SequenceEqual(built),"SNED persistence");
   foreach(int invalid in new[]{-1,32768,0x0102}){bool rejected=false;try{WeaponDamage.Set(new EngineSettings(),rom.Bytes,0,false,invalid);}catch(InvalidDataException){rejected=true;}Check(rejected,"invalid damage allowed");}
   rom.Project.Engine.Values[WeaponDamage.Key(1,false)]=0x0102;bool failed=false;try{rom.Compile();}catch(InvalidDataException){failed=true;}Check(failed,"invalid serialized value exported");File.WriteAllText(Path.Combine(output,"damage-results.txt"),"PASS: native melee/hitscan damage, separate berserk settings, exact changed-byte scope, meter, SNED persistence and invalid-setting rejection.\r\n");
  }
 }
}
