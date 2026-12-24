using System;
using System.IO;
using System.Linq;
namespace DoomSNESed {
    public static class EngineMusicTests {
        static void Check(bool value,string message){Bin.Require(value,"Engine music: "+message);}
        public static void Run(string path,string output){
            Directory.CreateDirectory(output);var rom=new Rom(path,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"editor-data"));int a=MusicRoutes.Read(rom.Bytes,0),b=MusicRoutes.Read(rom.Bytes,1),title=MusicRoutes.Read(rom.Bytes,27);
            new MusicRouteProperties(rom,rom.Project.Engine,0).Track=MusicScene.E1M2;new MusicRouteProperties(rom,rom.Project.Engine,1).Track=MusicScene.Title;new MusicRouteProperties(rom,rom.Project.Engine,27).Track=MusicScene.E1M1;byte[] built=rom.Compile();Check(MusicRoutes.Read(built,0)==b&&MusicRoutes.Read(built,1)==title&&MusicRoutes.Read(built,27)==a,"simultaneous cycle lost a source assignment");Check(rom.Budget.EngineAllocated==0,"routing allocated new sequence bytes");rom.SavePatch(Path.Combine(output,"music-order.dse"),built);File.WriteAllBytes(Path.Combine(output,"music-order.sfc"),built);rom.SaveProject(Path.Combine(output,"music-order.sned"));var reopened=new Rom(path,rom.Resources);reopened.LoadProject(Path.Combine(output,"music-order.sned"));Check(reopened.Compile().SequenceEqual(built),"routing SNED persistence");
            bool rejected=false;try{new MusicRouteProperties(rom,rom.Project.Engine,0).Track=MusicScene.E1M6;}catch(InvalidDataException){rejected=true;}Check(rejected,"missing SNES level offered as a source track");
            using(var host=new System.Windows.Forms.Form{Width=600,Height=600})using(var preview=new EnemyPreview()){host.Controls.Add(preview);host.Show();preview.LoadEnemy(rom,EnemyEngine.Enemies[0],rom.Project.Graphics);var canvas=preview.Controls.Cast<System.Windows.Forms.Control>().Single(c=>c.GetType().Name=="Canvas");var scale=canvas.GetType().GetProperty("PixelScale");int zoom=(int)scale.GetValue(canvas,null);foreach(EnemyPose pose in Enum.GetValues(typeof(EnemyPose))){preview.SetPose(pose);Check((int)scale.GetValue(canvas,null)==zoom,"preview changed pixel zoom between poses");}preview.Stop();host.Close();}
            File.WriteAllText(Path.Combine(output,"engine-music-results.txt"),"PASS: simultaneous level/title track cycle, unchanged sequence allocation, SNED persistence, missing-scene rejection, fixed enemy preview pixel scale across all five poses.\r\n");
        }
    }
}
