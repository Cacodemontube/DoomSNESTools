using System;
using System.IO;
using System.Linq;
namespace DoomSNESed {
    public static class EngineSettingsTests {
        public static void Run(string path,string output){
            Directory.CreateDirectory(output);string resources=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"editor-data");var rom=new Rom(path,resources);
            var player=new PlayerStartupProperties(rom.Project.Engine,rom.Bytes);
            Bin.Require(player.Health==100&&player.RespawnHealth==100&&player.Bullets==50&&player.Weapons==(StartingWeapons.Fist|StartingWeapons.Pistol)&&player.Weapon==StartingWeapon.Pistol,"Retail player startup mapping differs.");
            player.Health=175;player.RespawnHealth=120;player.Bullets=80;player.Weapons=StartingWeapons.Fist|StartingWeapons.Pistol|StartingWeapons.Shotgun;player.Weapon=StartingWeapon.Shotgun;
            byte[] image=rom.Compile();
            Bin.Require(Bin.U16(image,0x1ffac0)==175&&Bin.U16(image,0x1ffb08)==120&&Bin.U16(image,0x1ffac9)==80&&Bin.U16(image,0x1ffad8)==0x700&&Bin.U16(image,0x1ffade)==4,"Engine operands were not written.");
            Bin.Require(Bin.U16(rom.Bytes,0x1ffac0)==100&&rom.Budget.EngineAllocated==0&&rom.Budget.EnginePatched>0,"Engine source protection/accounting failed.");
            File.WriteAllBytes(Path.Combine(output,"engine-startup.sfc"),image);rom.SavePatch(Path.Combine(output,"engine-startup.dse"),image);rom.SaveProject(Path.Combine(output,"engine-startup.sned"));
            var opened=new Rom(path,resources);opened.LoadProject(Path.Combine(output,"engine-startup.sned"));Bin.Require(opened.Compile().SequenceEqual(image),"Engine SNED round-trip differs.");
            var json=ProjectJson.Create();var setup=json.Deserialize<ConverterSetup>(json.Serialize(new ConverterSetup{Engine=rom.Project.Engine}));Bin.Require(setup.Engine.Values["player.startHealth"]==175,"Engine setup round-trip differs.");
            bool invalid=false;try{player.Bullets=401;}catch(InvalidDataException){invalid=true;}Bin.Require(invalid,"Invalid bullets accepted.");
            player.Weapons=StartingWeapons.Fist;invalid=false;try{rom.Compile();}catch(InvalidDataException){invalid=true;}Bin.Require(invalid,"Unowned starting weapon accepted.");
            // Returning a field to its ROM value removes its override.
            player.Health=100;Bin.Require(!rom.Project.Engine.Values.ContainsKey("player.startHealth"),"Original engine value remains staged.");
            File.WriteAllText(Path.Combine(output,"engine-startup-results.txt"),"PASS: five source-backed player startup/respawn operands, SFC export, source protection, in-place meter accounting, SNED/SNCONV persistence, range and weapon-ownership validation. Native runtime behavior still requires finite gameplay verification.\r\n");
        }
    }
}
