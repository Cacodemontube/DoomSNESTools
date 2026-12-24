using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
namespace DoomSNESed {
    public static class EnemyEngineTests {
        static void Check(bool valid,string message){Bin.Require(valid,"Enemy engine: "+message);}
        public static void Run(string path,string output){
            Directory.CreateDirectory(output);var rom=new Rom(path,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"editor-data"));
            int[] health={20,30,60,140,550,100,1200,4000,3500};
            foreach(var enemy in EnemyEngine.Enemies){var properties=new EnemyProperties(rom.Project.Engine,rom.Bytes,enemy);Check(properties.Health==health[enemy.Index],"retail health differs for "+enemy.Name);foreach(EnemyPose pose in Enum.GetValues(typeof(EnemyPose))){var frames=EnemyAnimation.Read(rom.Bytes,enemy,pose);Check(frames.Count>0&&frames.All(f=>f.Ticks>0&&f.Ticks<=127),"invalid native frame delays");foreach(var frame in frames){var asset=GraphicsAssets.Describe(rom.Bytes,true,frame.Sprite);Check(GraphicsAssets.Decode(rom.Bytes,asset).Length==asset.Width*asset.Height,"animation sprite fails decoding");}}}
            var idle=EnemyAnimation.Read(rom.Bytes,EnemyEngine.Enemies[0],EnemyPose.Idle);Check(idle.Select(f=>f.Sprite).SequenceEqual(new[]{26,27})&&idle.All(f=>f.Ticks==6),"Soldier's source-defined idle animation differs");
            var attack=EnemyAnimation.Read(rom.Bytes,EnemyEngine.Enemies[0],EnemyPose.Attack);Check(attack.Select(f=>f.Sprite).SequenceEqual(new[]{30,31,30}),"attack action arguments were decoded as frames");
            var spider=EnemyAnimation.Read(rom.Bytes,EnemyEngine.Enemies[8],EnemyPose.Walk);Check(spider.Select(f=>f.Sprite).SequenceEqual(new[]{120,121,120,122}),"Spider's repeated A frame was lost");
            var soldier=new EnemyProperties(rom.Project.Engine,rom.Bytes,EnemyEngine.Enemies[0]);soldier.Health=225;soldier.Movement=EnemyMovement.Fast;soldier.PainChance=100;soldier.CloseDamage=3;soldier.CloseRolls=DamageRolls.Sixteen;soldier.FarDamage=5;soldier.FarRolls=DamageRolls.Eight;
            byte[] built=rom.Compile();Check(Bin.U16(built,0x1fda47)==0x9c4f&&Bin.U16(built,0x1fda45)==225&&built[0x1fda4d]==255&&Bin.U16(built,0x1fda50)==0x30f&&Bin.U16(built,0x1fda52)==0x507,"enemy operands differ in exported ROM");
            Check(built.Skip(EnemyEngine.Table+25).Take(25*8).SequenceEqual(rom.Bytes.Skip(EnemyEngine.Table+25).Take(25*8)),"editing Soldier changed other enemies");
            Check(rom.Budget.EnginePatched>0&&rom.Budget.EngineAllocated==0&&Bin.U16(rom.Bytes,EnemyEngine.Table)==20,"in-place budget or source protection failed");
            File.WriteAllBytes(Path.Combine(output,"enemy-stats.sfc"),built);rom.SavePatch(Path.Combine(output,"enemy-stats.dse"),built);rom.SaveProject(Path.Combine(output,"enemy-stats.sned"));var reopened=new Rom(path,rom.Resources);reopened.LoadProject(Path.Combine(output,"enemy-stats.sned"));Check(reopened.Compile().SequenceEqual(built),"enemy project round-trip failed");
            var json=ProjectJson.Create();var setup=json.Deserialize<ConverterSetup>(json.Serialize(new ConverterSetup{Engine=rom.Project.Engine}));Check(setup.Engine.Values[EnemyEngine.Key(EnemyEngine.Enemies[0],"health")]==225,"enemy setup lost settings");
            bool rejected=false;try{soldier.PainChance=101;}catch(InvalidDataException){rejected=true;}Check(rejected,"invalid pain percentage accepted");
            var image=GraphicsAssets.Describe(rom.Bytes,true,26);var change=new GraphicReplacement{Sprite=true,Id=26,Width=image.Width,Height=image.Height,Pixels=Enumerable.Repeat((byte)80,image.Width*image.Height).ToArray()};
            using(var host=new Form{Width=480,Height=480})using(var preview=new EnemyPreview()){host.Controls.Add(preview);host.Show();preview.LoadEnemy(rom,EnemyEngine.Enemies[0],new List<GraphicReplacement>{change});Check(preview.Playing&&preview.CurrentSprite==26,"live preview did not start on frontal sprite");var canvas=preview.Controls.Cast<Control>().Single(c=>c.GetType().Name=="Canvas");var bitmap=(Bitmap)canvas.GetType().GetField("Image").GetValue(canvas);Check(bitmap.GetPixel(image.Width/2,image.Height/2).ToArgb()==AssetPreview.Palette(rom,80).ToArgb(),"staged replacement not shown");
                var clock=System.Diagnostics.Stopwatch.StartNew();while(clock.ElapsedMilliseconds<135){Application.DoEvents();Thread.Sleep(2);}Check(preview.CurrentSprite==27,"native six-tick animation did not advance in real time");preview.Stop();Check(!preview.Playing,"preview stop failed");host.Close();}
            File.WriteAllText(Path.Combine(output,"enemy-engine-results.txt"),"PASS: nine retail enemy records, 45 source-script animations and decoded sprite references, native timing/action operands, staged-artwork preview, live start/stop, per-enemy scalar export, untouched other enemies/source, SNED/SNCONV persistence, in-place meter accounting. Native movement profiles are per-enemy; custom speeds/sounds/attack-type and gameplay verification remain pending.\r\n");
        }
    }
}
