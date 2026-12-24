using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
namespace DoomSNESed {
    public sealed class SkySceneReferenceRequiredException:InvalidOperationException {public SkySceneReferenceRequiredException():base("Choose Reference ROM... once with original E1M1 / E2M1 geometry. The reference scene is cached locally; no game maps are bundled with the tools."){} }
    public static class CanonicalSkyScenes {
        static string cachePath=Environment.GetEnvironmentVariable("DOOMSNESTOOLS_SKY_CACHE")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DoomSNESTools","sky-scenes-v1.json.gz");
        static Dictionary<int,Map> maps;
        public static string CachePath{get{return cachePath;}set{cachePath=Path.GetFullPath(value);maps=null;}}
        public static bool Matches(Map map){if(map==null||map.Slot!=0&&map.Slot!=9)return false;string expected=map.Slot==0?"7a517f4e087b459fe1eea76097e28be53a9b5738753ee501efe0e9bb8f464938":"5b091cb42cf31688a6a1b134368586fb289364d992bdbc9cf54daf1f54f7de7f";return Bin.Hex(Bin.Hash(Encoding.UTF8.GetBytes(SkySceneContext.Geometry(map))))==expected;}
        // Sky and doorway previews never need actors. Make an isolated copy
        // of the geometry without a JSON round trip on the UI thread.
        internal static Map Copy(Map map){return GeometryTools.CopyMap(map,false);}
        static void Load(){if(maps!=null)return;maps=new Dictionary<int,Map>();try{if(!File.Exists(cachePath))return;Bin.Require(new FileInfo(cachePath).Length<=1024*1024,"Invalid sky cache size.");using(var file=File.OpenRead(cachePath))using(var gz=new GZipStream(file,CompressionMode.Decompress))using(var reader=new StreamReader(gz,Encoding.UTF8)){
                var text=new StringBuilder();var chunk=new char[4096];int read;while((read=reader.Read(chunk,0,chunk.Length))>0){Bin.Require(text.Length+read<=2*1024*1024,"Sky reference cache is too large.");text.Append(chunk,0,read);}var loaded=ProjectJson.Create().Deserialize<Map[]>(text.ToString());Bin.Require(loaded!=null&&loaded.Length<=2,"Invalid sky cache entries.");foreach(var map in loaded){Bin.Require(Matches(map)&&map.Faces.All(f=>f.Upper>=0&&f.Upper<=124&&f.Lower>=0&&f.Lower<=124)&&map.Sectors.All(s=>s.FloorTexture>=0&&s.FloorTexture<=255&&s.CeilingTexture>=0&&s.CeilingTexture<=255&&s.Darkness>=0&&s.Darkness<=247),"Invalid canonical sky reference.");map.Name=map.Slot==0?"E1M1":"E2M1";map.Things.Clear();maps.Add(map.Slot,map);}
            }}catch(IOException){maps.Clear();}catch(UnauthorizedAccessException){maps.Clear();}catch(ArgumentException){maps.Clear();}catch(InvalidOperationException){maps.Clear();}catch(NullReferenceException){maps.Clear();}catch(FormatException){maps.Clear();}}
        public static int Remember(Rom rom){return Remember(rom,false);}
        public static int Remember(Rom rom,bool replace){Load();bool changed=false;int count=0;foreach(var map in rom.Project.Maps.Where(m=>m.Slot==0||m.Slot==9)){if(!Matches(map))continue;count++;if(maps.ContainsKey(map.Slot)&&!replace)continue;var copy=Copy(map);foreach(var wall in copy.Walls){wall.Type=wall.Tag=wall.Flags=wall.Angle=0;}foreach(var sector in copy.Sectors)sector.Type=sector.Tag=0;maps[copy.Slot]=copy;changed=true;}
            if(changed)try{Bin.Require(cachePath.EndsWith(".json.gz",StringComparison.OrdinalIgnoreCase),"Sky reference cache must use a .json.gz filename.");Bin.Require(!string.Equals(Path.GetFullPath(cachePath),rom.PathName,StringComparison.OrdinalIgnoreCase),"Sky reference cache cannot overwrite the source ROM.");using(var memory=new MemoryStream()){using(var gz=new GZipStream(memory,CompressionMode.Compress,true)){byte[] bytes=Encoding.UTF8.GetBytes(ProjectJson.Create().Serialize(maps.Values.OrderBy(m=>m.Slot).ToArray()));gz.Write(bytes,0,bytes.Length);}Bin.Atomic(cachePath,memory.ToArray());}}catch(IOException){}catch(UnauthorizedAccessException){}
            return count;
        }
        public static Map Get(int slot){Load();Map map;if(maps.TryGetValue(slot,out map))return Copy(map);throw new SkySceneReferenceRequiredException();}
    }
}
