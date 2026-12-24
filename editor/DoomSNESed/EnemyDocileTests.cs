using System;using System.IO;using System.Linq;
namespace DoomSNESed {
 public static class EnemyDocileTests {
  static void Check(bool ok,string message){Bin.Require(ok,"Docile enemies: "+message);}
  public static void Run(string path,string output){
   Directory.CreateDirectory(output);string resources=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"editor-data");var r=new Rom(path,resources);r.Project.RetailAssets=true;r.Project.CompactAssets=true;
   foreach(var e in EnemyEngine.Enemies)Check(!new EnemyProperties(r.Project.Engine,r.Bytes,e).Docile,"Native default "+e.Name);
   new EnemyProperties(r.Project.Engine,r.Bytes,EnemyEngine.Enemies[0]).Docile=true;new EnemyProperties(r.Project.Engine,r.Bytes,EnemyEngine.Enemies[3]).Docile=true;new EnemyProperties(r.Project.Engine,r.Bytes,EnemyEngine.Enemies[1]).LedgeDrop=true;
   byte[] image=r.Compile();Check(image.Length==0x200000&&r.Budget.EngineAllocated==592&&EnemyLedges.DocileMask(image)==9&&EnemyLedges.Mask(image)==2,"Selected species, shared allocation and ledges");EnemyLedges.Verify(image);
   foreach(var e in EnemyEngine.Enemies){int before=EnemyEngine.MovementTable(r.Bytes,Bin.U16(r.Bytes,e.Address+2)),after=EnemyEngine.MovementTable(image,Bin.U16(image,e.Address+2));Check(r.Bytes.Skip(before).Take(64).SequenceEqual(image.Skip(after).Take(64)),"Movement speed changed");}
   string prefix=Path.Combine(output,"docile");File.WriteAllBytes(prefix+".sfc",image);r.SaveProject(prefix+".sned");r.SavePatch(prefix+".dse",image);Check(r.Compile().SequenceEqual(image),"Repeat build");var restored=new Rom(path,resources);restored.LoadProject(prefix+".sned");Check(restored.Compile().SequenceEqual(image),"SNED");
   var imported=new Rom(prefix+".sfc",resources);imported.Project.RetailAssets=true;imported.Project.CompactAssets=true;foreach(var e in EnemyEngine.Enemies)Check(new EnemyProperties(imported.Project.Engine,imported.Bytes,e).Docile==(e.Index==0||e.Index==3),"ROM reimport species");
   new EnemyProperties(imported.Project.Engine,imported.Bytes,EnemyEngine.Enemies[0]).Docile=false;new EnemyProperties(imported.Project.Engine,imported.Bytes,EnemyEngine.Enemies[3]).Docile=false;byte[] off=imported.Compile();Check(EnemyLedges.DocileMask(off)==0&&EnemyLedges.Mask(off)==2&&imported.Budget.EngineAllocated==592,"Disable preserves ledges/meter");File.WriteAllBytes(Path.Combine(output,"disabled.sfc"),off);imported.SavePatch(Path.Combine(output,"disabled.dse"),off);
   foreach(var e in EnemyEngine.Enemies)new EnemyProperties(imported.Project.Engine,imported.Bytes,e).Docile=true;byte[] all=imported.Compile();Check(EnemyLedges.DocileMask(all)==511&&imported.Budget.EngineAllocated==592,"All species and reuse");File.WriteAllBytes(Path.Combine(output,"all.sfc"),all);imported.SavePatch(Path.Combine(output,"all.dse"),all);
   foreach(int at in new[]{EnemyDocileCode.TargetHook,EnemyDocileCode.SleepHook,0xf14,0xf46,EnemyLedges.Start+96,EnemyLedges.Start+137,EnemyLedges.Header+10,EnemyLedges.Header+12}){var damaged=(byte[])image.Clone();damaged[at]^=128;bool refused=false;try{EnemyLedges.Verify(damaged);}catch(InvalidDataException){refused=true;}Check(refused,"Corrupt code/context accepted");}
   r.Project.Engine.Values[EnemyEngine.Key(EnemyEngine.Enemies[0],"docile")]=2;bool invalid=false;try{r.Compile();}catch(InvalidDataException){invalid=true;}Check(invalid,"Invalid serialized boolean accepted");File.WriteAllText(Path.Combine(output,"results.txt"),"PASS native defaults, per-species docile/ledge masks, unchanged velocities,592-byte meter, repeat/SNED, ROM reimport/disable/all-species reuse and corruption/invalid-flag refusal. Gameplay checked separately.");
  }
 }
}
