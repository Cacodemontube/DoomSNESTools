using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Text;
namespace DoomSNESed {
    // Display-only canonical geometry supports changed/removed campaign maps.
    // Textures, skies and palette always come from the user's loaded ROM and
    // staged imports. Canonical display geometry is cached from the user's ROM.
    public sealed class SkySceneContext {
        public readonly Map Map;public readonly SceneTextures Textures;public readonly SceneCamera Camera;public readonly bool CanonicalFallback;public readonly int SkyId;
        public string Description{get{return (CanonicalFallback?"Canonical ":"ROM ")+Map.Name+" scene / live ROM + staged artwork";}}
        internal static string Geometry(Map map){var faces=map.Faces.ToDictionary(f=>f.Offset);var text=new StringBuilder();foreach(var p in map.Vertices)text.Append(p.X.ToString(CultureInfo.InvariantCulture)).Append(',').Append(p.Y.ToString(CultureInfo.InvariantCulture)).Append(';');text.Append('|');foreach(var wall in map.Walls){Face face;faces.TryGetValue(wall.Face,out face);text.Append(wall.Start.ToString(CultureInfo.InvariantCulture)).Append(',').Append(wall.End.ToString(CultureInfo.InvariantCulture)).Append(',').Append((face==null?-1:face.Near).ToString(CultureInfo.InvariantCulture)).Append(',').Append((face==null?-1:face.Far).ToString(CultureInfo.InvariantCulture)).Append(';');}text.Append('|');foreach(var sector in map.Sectors)text.Append(sector.Floor.ToString(CultureInfo.InvariantCulture)).Append(',').Append(sector.Ceiling.ToString(CultureInfo.InvariantCulture)).Append(';');return text.ToString();}
        public SkySceneContext(Rom rom,int skyId,IEnumerable<GraphicReplacement> staged){Bin.Require(rom!=null&&(skyId==0||skyId==2),"Choose SKY1 or SKY2 with a loaded Doom SNES ROM.");SkyId=skyId;int slot=skyId==0?0:9;CanonicalSkyScenes.Remember(rom);var loaded=rom.Project.Maps.FirstOrDefault(m=>m.Slot==slot);
            CanonicalFallback=!CanonicalSkyScenes.Matches(loaded);Map=CanonicalFallback?CanonicalSkyScenes.Get(slot):loaded;Textures=new SceneTextures(rom,staged);
            Camera=skyId==0?new SceneCamera{X=1408,Y=-3264,Angle=0}:new SceneCamera{X=0,Y=-136,Angle=-Math.PI/2};int sector=GeometryTools.SectorAt(Map,new Point((int)Camera.X,(int)Camera.Y));Camera.Z=(sector<0?0:Map.Sectors[sector].Floor)+42;
        }
        public System.Drawing.Bitmap Render(int width,int height,int offset,int horizon){var camera=new SceneCamera{X=Camera.X,Y=Camera.Y,Z=Camera.Z,Angle=Camera.Angle+offset*Math.PI*2/128,Pitch=(horizon-50)*height/100.0};ScenePick ignored;return SceneRenderer.Render(Map,camera,Textures,width,height,true,out ignored,SkyId);}
    }
}
