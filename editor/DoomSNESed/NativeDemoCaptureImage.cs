using System;
using System.Linq;

namespace DoomSNESed {
    public static class NativeDemoCaptureImage {
        // Compile a private snapshot. The author's new-game level, enabled
        // screens, demo settings and input recordings remain unchanged.
        public static byte[] Build(Rom source){return Build(source,-1);}
        public static byte[] Build(Rom source,int slot){
            Bin.Require(source!=null&&!RomLayout.SourceBuilt(source.Bytes),"Gameplay recording requires a compatible retail-layout Doom SNES ROM.");
            var levels=XbandRoulette.Slots(source);
            Bin.Require(levels.Length!=0,"Choose a level to record.");
            if(slot==-1)slot=levels[0];
            Bin.Require(levels.Contains(slot),"Choose an enabled campaign level for recording.");
            var clone=new Rom(source.PathName,source.Resources,(byte[])source.Bytes.Clone());
            clone.LoadProjectData(ProjectJson.Create().Deserialize<Project>(ProjectJson.Create().Serialize(source.Project)));
            var settings=clone.Project.Engine??(clone.Project.Engine=new EngineSettings());
            Bin.Require(!NativeMouseSettings.Get(settings,clone.Bytes)&&NativeLookSettings.Flags(settings,clone.Bytes)==0,
                "Disable native mouse/look while recording controller demos. Mouse motion is not stored in the DoomFX recording format.");
            // A full list (or an entry for a now unchecked map) must not prevent
            // capturing a replacement. No list is required to record new input.
            var demo=NativeDemoOptions.Current(settings,clone.Bytes);
            if(demo!=null&&demo.UsesPlaylist())settings.Demo=new NativeDemoProject{Removed=true};
            NativeStartupFlow.Set(settings,clone.Bytes,0,0);
            NativeStartupFlow.Set(settings,clone.Bytes,1,0);
            NativeStartupFlow.Set(settings,clone.Bytes,2,slot);
            CompanyLogo.Set(settings,clone.Bytes,false);
            SculpturedIntroSettings.Set(settings,clone.Bytes,false);
            byte[] image=clone.Compile();
            Bin.Require(Bin.U16(image,NativeStartupFlow.StartMap)==slot&&Bin.U16(image,Rom.TableBank+0x33b6+slot*2)>0,
                "The requested demo map was not installed in the capture ROM.");
            return image;
        }
    }
}