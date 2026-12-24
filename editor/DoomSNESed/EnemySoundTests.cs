using System;
using System.IO;
using System.Linq;
using System.ComponentModel;
namespace DoomSNESed {
    public static class EnemySoundTests {
        static void Check(bool valid,string message){Bin.Require(valid,"Enemy sounds: "+message);}
        public static void Run(string path,string output){
            Directory.CreateDirectory(output);var rom=new Rom(path,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"editor-data"));
            foreach(EnemySound sound in TypeDescriptor.GetConverter(typeof(EnemySound)).GetStandardValues()){Check(EnemySounds.IsProgram((int)sound),"unsafe zero/special choice offered");foreach(int volume in new[]{64,160,254})Check(EnemySounds.Effect(rom.Bytes,(int)sound,volume)<107,"effect exceeds native table");}
            var soldier=new EnemyProperties(rom.Project.Engine,rom.Bytes,EnemyEngine.Enemies[0]);Check(soldier.WakeSound==EnemySound.FormerHumanAlert&&soldier.FarSound==EnemySound.Pistol,"native record sound offsets");soldier.WakeSound=EnemySound.CacodemonAlert;soldier.CloseSound=EnemySound.ClawAttack;soldier.FarSound=EnemySound.Shotgun;soldier.PainSound=EnemySound.MonsterPain;soldier.DeathSound=EnemySound.LostSoulDeath;byte[] built=rom.Compile();
            int[] expected={0xd7e0,0xd7e6,0xd7bc,0xd81c,0xd7fe};for(int i=0;i<5;i++)Check(Bin.U16(built,EnemyEngine.Table+15+i*2)==expected[i],"exported event pointer "+i);
            Check(built.Skip(EnemyEngine.Table+25).Take(200).SequenceEqual(rom.Bytes.Skip(EnemyEngine.Table+25).Take(200)),"other enemy sound assignments changed");Check(rom.Budget.EngineAllocated==0&&rom.Budget.EnginePatched>0,"in-place sound budget");
            string project=Path.Combine(output,"enemy-sounds.sned");rom.SaveProject(project);rom.SavePatch(Path.Combine(output,"enemy-sounds.dse"),built);File.WriteAllBytes(Path.Combine(output,"enemy-sounds.sfc"),built);var reopened=new Rom(path,rom.Resources);reopened.LoadProject(project);Check(reopened.Compile().SequenceEqual(built),"SNED sound persistence");
            var json=ProjectJson.Create();var setup=json.Deserialize<ConverterSetup>(json.Serialize(new ConverterSetup{Engine=rom.Project.Engine}));Check(setup.Engine.Values["enemy.soldier.wakeSound"]==(int)EnemySound.CacodemonAlert,"setup sound persistence");
            bool rejected=false;try{soldier.WakeSound=EnemySound.Unused;}catch(InvalidDataException){rejected=true;}Check(rejected,"unsafe sound pointer zero accepted");
            byte[] wave=EnemySounds.Preview(rom,(int)EnemySound.CacodemonAlert,255,new AudioProject());Check(wave.Length==128044&&wave.Skip(44).Any(v=>v!=0),"native SPC preview is silent or unbounded");File.WriteAllBytes(Path.Combine(output,"caco-alert-preview.wav"),wave);
            File.WriteAllText(Path.Combine(output,"enemy-sounds-results.txt"),"PASS: all 28 distance-based native programs and 84 effect selections; five sound-event offsets; per-enemy export and untouched other species; in-place budget; SNED/SNCONV persistence; unsafe zero rejection; finite one-second native SPC rendering. Event-trigger gameplay and attack-type changes remain pending.\r\n");
        }
    }
}
