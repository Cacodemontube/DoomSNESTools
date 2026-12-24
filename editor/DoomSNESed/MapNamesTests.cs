using System;
using System.IO;
using System.Linq;
namespace DoomSNESed {
    public static class MapNamesTests {
        public static void Run(string path,string output){
            Directory.CreateDirectory(output);string resources=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"editor-data");var rom=new Rom(path,resources);string[] original=MapNames.Read(rom.Bytes);
            Bin.Require(original[0]=="HANGAR"&&original[26]=="WARRENS"&&MapNames.Encode(original).SequenceEqual(rom.Bytes.Skip(MapNames.Address).Take(MapNames.Capacity)),"Native name table mapping differs.");
            string[] names=(string[])original.Clone();names[0]="TEST";rom.Project.Texts.Add(MapNames.Replacement(names));byte[] built=rom.Compile();
            Bin.Require(MapNames.Read(built)[0]=="TEST"&&MapNames.Read(rom.Bytes)[0]=="HANGAR","Names export/source protection failed.");
            File.WriteAllBytes(Path.Combine(output,"names.sfc"),built);rom.SavePatch(Path.Combine(output,"names.dse"),built);rom.SaveProject(Path.Combine(output,"names.sned"));
            var opened=new Rom(path,resources);opened.LoadProject(Path.Combine(output,"names.sned"));Bin.Require(opened.Compile().SequenceEqual(built),"Map-name project round-trip differs.");
            var json=ProjectJson.Create();var setup=json.Deserialize<ConverterSetup>(json.Serialize(new ConverterSetup{Texts=rom.Project.Texts}));Bin.Require(MapNames.Values(setup.Texts.Single())[0]=="TEST","Map-name setup round-trip differs.");
            foreach(var map in rom.Project.Maps)foreach(int table in Rom.Tables)Bin.Require(rom.Word(table,map.Slot)==Bin.U16(built,Rom.TableBank+table+map.Slot*2),"Names changed map tables.");
            bool rejected=false;try{MapNames.Encode(Enumerable.Repeat(new string('A',28),27));}catch(InvalidDataException){rejected=true;}Bin.Require(rejected,"Names permit unsafe display overflow.");
            rejected=false;try{MapNames.Encode(Enumerable.Repeat(new string('A',21),27));}catch(InvalidDataException){rejected=true;}Bin.Require(rejected,"Names permit shared-table overflow.");
            File.WriteAllText(Path.Combine(output,"map-names-results.txt"),"PASS: native names, SFC export, untouched map tables/source, in-place accounting, SNED/SNCONV persistence, per-name and shared-table validation. Campaign remapping and runtime automap rendering still need explicit checks.\r\n");
        }
    }
}
