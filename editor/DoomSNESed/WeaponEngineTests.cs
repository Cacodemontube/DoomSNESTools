using System;using System.IO;using System.Linq;
namespace DoomSNESed {
 public static class WeaponEngineTests {
  static void Check(bool ok,string message){Bin.Require(ok,"Weapon engine: "+message);}
  public static void Run(string path,string output){Directory.CreateDirectory(output);string resources=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"editor-data");var rom=new Rom(path,resources);var expected=(byte[])rom.Bytes.Clone();int count=0;
   foreach(var w in WeaponEngine.Weapons){WeaponEngine.Verify(rom.Bytes,w);var props=new WeaponProperties(rom.Project.Engine,rom.Bytes,w);Check(props.Speed==100,"default speed");props.Speed=200;for(int i=0;i<w.Count;i++){int p=w.First+i*6+2;expected[p]=(byte)Math.Max(1,(rom.Bytes[p]*100+100)/200);count++;}}
   WadConverter.Checksum(expected);var built=rom.Compile();Check(built.SequenceEqual(expected),"export changed bytes beyond firing delays");Check(rom.Budget.EnginePatched==count&&rom.Budget.EngineAllocated==0,"in-place storage accounting");File.WriteAllBytes(Path.Combine(output,"weapons.sfc"),built);rom.SavePatch(Path.Combine(output,"weapons.dse"),built);rom.SaveProject(Path.Combine(output,"weapons.sned"));var reopened=new Rom(path,resources);reopened.LoadProject(Path.Combine(output,"weapons.sned"));Check(reopened.Compile().SequenceEqual(built),"SNED round trip");
   foreach(var w in WeaponEngine.Weapons){var settings=new EngineSettings();foreach(int speed in new[]{25,100,400}){WeaponEngine.Set(settings,rom.Bytes,w,speed);Check(WeaponEngine.Get(settings,rom.Bytes,w)==speed,"speed bounds");}bool rejected=false;try{WeaponEngine.Set(settings,rom.Bytes,w,401);}catch(System.IO.InvalidDataException){rejected=true;}Check(rejected,"invalid speed accepted");var corrupt=(byte[])rom.Bytes.Clone();corrupt[w.First+4]^=1;rejected=false;try{WeaponEngine.Verify(corrupt,w);}catch(System.IO.InvalidDataException){rejected=true;}Check(rejected,"invalid state chain accepted");}
   File.WriteAllText(Path.Combine(output,"weapon-results.txt"),"PASS: all eight native weapon chains, complete firing delays, exact changed-byte scope, in-place meter, SNED persistence, range/signature rejection.\r\n");
  }
 }
}

