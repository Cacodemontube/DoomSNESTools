using System;using System.Collections.Generic;using System.Drawing;using System.Linq;
namespace DoomSNESed {
    // Display-only E1M1 doorway. Game geometry is cached from the user's ROM,
    // never bundled. All textures/palette come from the loaded/staged assets.
    public sealed class EnvironmentSceneContext {
        public readonly Map Map;public readonly SceneTextures Textures;public readonly SceneCamera Camera;
        public readonly bool CanonicalFallback;public readonly int Opening,BaseFloor,PanelTexture;public const int DoorSector=4;
        readonly int[] darkness;
        public EnvironmentSceneContext(Rom rom,IEnumerable<GraphicReplacement> staged){
            Bin.Require(rom!=null,"Load a Doom SNES ROM first.");CanonicalSkyScenes.Remember(rom);var loaded=rom.Project.Maps.FirstOrDefault(m=>m.Slot==0);CanonicalFallback=!CanonicalSkyScenes.Matches(loaded);
            Map=CanonicalFallback?CanonicalSkyScenes.Get(0):CanonicalSkyScenes.Copy(loaded);
            Bin.Require(Map.Sectors.Count>DoorSector,"E1M1 doorway geometry is unavailable.");BaseFloor=Map.Sectors[DoorSector].Floor;
            Opening=GeometryTools.Neighbors(Map,DoorSector).Select(n=>Map.Sectors[n].Ceiling).Min()-BaseFloor-4;
            Bin.Require(Opening>=56&&Opening<=192,"Unsupported reference doorway height.");
            var panel=Map.Faces.FirstOrDefault(f=>f.Near==0&&f.Far==DoorSector);Bin.Require(panel!=null,"Reference doorway surface is unavailable.");PanelTexture=panel.Upper;
            foreach(var face in Map.Faces.Where(f=>f.Far==DoorSector))face.Lower=PanelTexture;
            darkness=Map.Sectors.Select(s=>s.Darkness).ToArray();Textures=new SceneTextures(rom,staged);
            Camera=new SceneCamera{X=1680,Y=-2496,Z=BaseFloor+42,Angle=Math.PI};
        }
        public Bitmap Render(EnvironmentSimulation model,int width,int height){
            Bin.Require(model!=null,"Choose an environmental simulation.");var sector=Map.Sectors[DoorSector];sector.Floor=BaseFloor;sector.Ceiling=BaseFloor+Opening;
            bool floor=model.Scenario==EnvironmentScenario.Lift||model.Scenario==EnvironmentScenario.MovingFloor||model.Scenario==EnvironmentScenario.FloorRise||model.Scenario==EnvironmentScenario.FloorLower||model.Scenario==EnvironmentScenario.Stairs;
            bool ceiling=model.Scenario==EnvironmentScenario.DoorOpenClose||model.Scenario==EnvironmentScenario.DoorCloseOpen||model.Scenario==EnvironmentScenario.CeilingLower||model.Scenario==EnvironmentScenario.Crusher;
            if(floor)sector.Floor=BaseFloor+Math.Min(Opening,model.Floor);
            if(ceiling)sector.Ceiling=BaseFloor+Math.Min(Opening,model.Ceiling);
            bool light=model.Scenario==EnvironmentScenario.FastStrobe||model.Scenario==EnvironmentScenario.SlowStrobe||model.Scenario==EnvironmentScenario.Glow;
            for(int i=0;i<Map.Sectors.Count;i++)Map.Sectors[i].Darkness=light?model.Darkness:darkness[i];
            ScenePick ignored;return SceneRenderer.Render(Map,Camera,Textures,width,height,false,out ignored,0);
        }
    }
}
