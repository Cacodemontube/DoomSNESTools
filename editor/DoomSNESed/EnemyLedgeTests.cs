using System;
using System.IO;
using System.Linq;
namespace DoomSNESed {
    public static class EnemyLedgeTests {
        static void Check(bool value,string message){Bin.Require(value,"Enemy ledges: "+message);}
        public static void Run(string path,string output){
            Directory.CreateDirectory(output);string resources=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"editor-data");var rom=new Rom(path,resources);new EnemyProperties(rom.Project.Engine,rom.Bytes,EnemyEngine.Enemies[0]).LedgeDrop=true;rom.Project.RetailAssets=true;rom.Project.CompactAssets=true;byte[] built=rom.Compile();Check(built.Length==0x200000&&EnemyLedges.Mask(built)==1&&built[EnemyEngine.MovementBankOperand]==0x5f,"owned hook/movement relocation");EnemyLedges.Verify(built);Check(rom.Budget.EngineAllocated==592,"only relocated vectors need additional allocation");for(int e=0;e<9;e++){int before=EnemyEngine.MovementTable(rom.Bytes,Bin.U16(rom.Bytes,EnemyEngine.Enemies[e].Address+2));int after=EnemyEngine.MovementTable(built,Bin.U16(built,EnemyEngine.Enemies[e].Address+2));Check(rom.Bytes.Skip(before).Take(64).SequenceEqual(built.Skip(after).Take(64)),"ledge permission changed a movement speed");}
            string exported=Path.Combine(output,"soldier-ledges.sfc");File.WriteAllBytes(exported,built);rom.SaveProject(Path.Combine(output,"soldier-ledges.sned"));rom.SavePatch(Path.Combine(output,"soldier-ledges.dse"),built);var project=new Rom(path,resources);project.LoadProject(Path.Combine(output,"soldier-ledges.sned"));Check(project.Compile().SequenceEqual(built),"SNED hook persistence");
            var reopened=new Rom(exported,resources);reopened.Project.RetailAssets=true;reopened.Project.CompactAssets=true;var soldier=new EnemyProperties(reopened.Project.Engine,reopened.Bytes,EnemyEngine.Enemies[0]);Check(soldier.LedgeDrop,"reopened permission lost");soldier.LedgeDrop=false;new EnemyProperties(reopened.Project.Engine,reopened.Bytes,EnemyEngine.Enemies[3]).LedgeDrop=true;soldier.Movement=EnemyMovement.Fast;byte[] again=reopened.Compile();Check(EnemyLedges.Mask(again)==8,"per-species mask editing");int p=EnemyEngine.MovementTable(again,Bin.U16(again,EnemyEngine.Table+2));Check(again.Skip(p).Take(64).SequenceEqual(EnemyEngine.Profile((int)EnemyMovement.Fast)),"preset read reclaimed instruction bytes as vectors");
            File.WriteAllText(Path.Combine(output,"enemy-ledges-results.txt"),"PASS: owned per-species cliff hook, unchanged movement vectors, retail 2 MiB packing, 592-byte vector allocation, SNED persistence, reopened permissions, preset independence from reclaimed bytes. Native GSU cliff-path execution is checked separately.\r\n");
        }
    }
}
