using System;
using System.IO;
using System.Linq;
namespace DoomSNESed {
    public static class EnemyAttackTests {
        static void Check(bool valid,string message){Bin.Require(valid,"Enemy attacks: "+message);}
        public static void Run(string path,string output){
            Directory.CreateDirectory(output);var rom=new Rom(path,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"editor-data"));
            foreach(var enemy in EnemyEngine.Enemies){var calls=EnemyAttacks.Calls(rom.Bytes,enemy);Check(calls.Count==(enemy.Index>=7?2:1),"native repeated attack count");}
            var soldier=new EnemyProperties(rom.Project.Engine,rom.Bytes,EnemyEngine.Enemies[0]);Check(soldier.PrimaryAttack==EnemyAttack.Hitscan&&soldier.SecondaryAttack==EnemyAttack.NotAvailable,"single action read");soldier.PrimaryAttack=EnemyAttack.Rocket;
            var cyber=new EnemyProperties(rom.Project.Engine,rom.Bytes,EnemyEngine.Enemies[7]);cyber.SecondaryAttack=EnemyAttack.ImpFireball;
            var caco=new EnemyProperties(rom.Project.Engine,rom.Bytes,EnemyEngine.Enemies[4]);caco.PrimaryAttack=EnemyAttack.Hitscan;
            var sergeant=new EnemyProperties(rom.Project.Engine,rom.Bytes,EnemyEngine.Enemies[1]);sergeant.PrimaryAttack=EnemyAttack.Melee;
            byte[] built=rom.Compile();Check(EnemyAttacks.Read(built,EnemyEngine.Enemies[0],false)==(int)EnemyAttack.Rocket,"single action export");foreach(var call in EnemyAttacks.Calls(built,EnemyEngine.Enemies[7]))Check(Bin.U16(built,call.Primary)==(int)EnemyAttack.Melee&&Bin.U16(built,call.Secondary)==(int)EnemyAttack.ImpFireball,"repeated distance action export");
            Check(Bin.U16(built,EnemyEngine.Enemies[4].Address+19)==(int)EnemySound.Pistol&&Bin.U16(built,EnemyEngine.Enemies[1].Address+17)==(int)EnemySound.ClawAttack,"unused sound slot was not made safe for the new action");
            foreach(var enemy in EnemyEngine.Enemies){var before=EnemyAnimation.Read(rom.Bytes,enemy,EnemyPose.Attack);var after=EnemyAnimation.Read(built,enemy,EnemyPose.Attack);Check(before.Select(f=>f.Sprite+":"+f.Ticks).SequenceEqual(after.Select(f=>f.Sprite+":"+f.Ticks)),"attack frames/timing changed");}
            Check(rom.Budget.EngineAllocated==0,"in-place attack operands allocated extra ROM space");string project=Path.Combine(output,"enemy-attacks.sned");rom.SaveProject(project);rom.SavePatch(Path.Combine(output,"enemy-attacks.dse"),built);File.WriteAllBytes(Path.Combine(output,"enemy-attacks.sfc"),built);var reopened=new Rom(path,rom.Resources);reopened.LoadProject(project);Check(reopened.Compile().SequenceEqual(built),"SNED attack persistence");bool rejected=false;try{soldier.SecondaryAttack=EnemyAttack.Rocket;}catch(InvalidDataException){rejected=true;}Check(rejected,"single-action script allowed a second argument");
            File.WriteAllText(Path.Combine(output,"enemy-attacks-results.txt"),"PASS: nine native attack scripts, repeated boss attacks, single/distance argument shapes, exported melee/hitscan/projectile choices, unchanged frames/timing, safe defaults for newly used sound slots, in-place accounting, SNED persistence and invalid secondary rejection. Runtime attack-queue dispatch still needs execution verification.\r\n");
        }
    }
}
