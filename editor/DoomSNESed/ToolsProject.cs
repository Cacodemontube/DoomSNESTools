using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
namespace DoomSNESed {
    // Both applications preserve the entire document, including fields owned by the other tool.
    // Native maps, when present, are authoritative: opening a document never reimports its PWAD.
    public sealed class ToolsProject {
        public int Version=1;
        public string BaseRomPath,BaseRomSha256;
        public ConverterSetup Setup;
        public Project Native;
        public byte[] Wad;
        public string WadSha256;
        public int SelectedSlot;
        string savedPath,savedHash;
        const int Limit=128*1024*1024;
        static readonly byte[] Signature=Encoding.ASCII.GetBytes("SNTPRJ01");
        public static bool IsPath(string path){return string.Equals(Path.GetExtension(path),".sntproj",StringComparison.OrdinalIgnoreCase);}
        public static ToolsProject Read(string path){
            Bin.Require(new FileInfo(path).Length<=Limit,"The shared project exceeds the supported file size.");
            using(var input=File.OpenRead(path)){
                var header=new byte[Signature.Length];
                Bin.Require(input.Read(header,0,header.Length)==header.Length&&header.SequenceEqual(Signature),"Invalid DoomSNESTools project signature.");
                using(var gzip=new GZipStream(input,CompressionMode.Decompress))using(var data=new MemoryStream()){
                    var buffer=new byte[32768];int count;
                    while((count=gzip.Read(buffer,0,buffer.Length))>0){Bin.Require(data.Length+count<=Limit,"The shared project expands beyond the supported size.");data.Write(buffer,0,count);}
                    var document=ProjectJson.Create().Deserialize<ToolsProject>(new UTF8Encoding(false,true).GetString(data.ToArray()));
                    Validate(document);document.UpgradeCampaign(path);document.Remember(path);return document;
                }
            }
        }
        // Earlier shared projects stored optimizer block numbers as EM slots.
        // Upgrade in memory. Keep the saved walls, actors and other edits.
        void UpgradeCampaign(string path){
            if(Native==null||Native.Placement!=null||Native.CampaignSlots==null||Wad==null||
                Native.Maps==null||Native.CampaignSlots.Length==0)return;
            var input=new WadFile(Wad,path);
            var active=Native.Maps.Where(m=>Native.CampaignSlots.Contains(m.Slot)).ToArray();
            if(active.Length!=Native.CampaignSlots.Length||active.Any(m=>!input.Levels.Contains(m.SourceMarker)))return;
            var selected=active.FirstOrDefault(m=>m.Slot==SelectedSlot);
            var options=Setup==null?null:Setup.Options;
            foreach(var map in active.Where(m=>m.EditGeometry)){
                PwadWallRepair.Apply(map,null,true);
                CampaignRoute.RecoverSwitches(map,input);
            }
            CampaignPlacement.Arrange(Native,input,options==null?null:options.MapDestinations);
            Native.Placement.LinearExits=options!=null&&options.LinearExits;
            SelectedSlot=selected==null?Native.CampaignSlots[0]:selected.Slot;
        }
        static void Validate(ToolsProject p){
            Bin.Require(p!=null&&p.Version==1,"Unsupported DoomSNESTools project version.");
            Bin.Require(p.BaseRomSha256!=null&&p.BaseRomSha256.Length==64&&p.BaseRomSha256.All(Uri.IsHexDigit),"The project has no valid base-ROM identity.");
            Bin.Require(p.Setup!=null||p.Native!=null,"This project contains neither converter settings nor editable maps.");
            Bin.Require(p.SelectedSlot>=0&&p.SelectedSlot<27,"Invalid selected map slot.");
            if(p.Native!=null)Bin.Require(p.Native.SourceSha256==p.BaseRomSha256,"The native maps belong to another base ROM.");
            if(p.Wad!=null){Bin.Require(p.Wad.Length<=Limit/2,"The embedded PWAD is too large.");Bin.Require(p.WadSha256==Bin.Hex(Bin.Hash(p.Wad)),"The embedded PWAD checksum does not match.");}
            else Bin.Require(string.IsNullOrEmpty(p.WadSha256),"The embedded PWAD is missing.");
        }
        public void Save(string path){
            Validate(this);
            foreach(string input in new[]{BaseRomPath,Setup==null?null:Setup.Rom,Setup==null?null:Setup.Wad})
                if(!string.IsNullOrWhiteSpace(input))Bin.Require(!string.Equals(Path.GetFullPath(input),Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase),"Choose another project filename. The source ROM and WAD cannot be overwritten.");
            CheckUnchanged(path);
            byte[] json=Encoding.UTF8.GetBytes(ProjectJson.Create().Serialize(this));
            Bin.Require(json.Length<=Limit,"The shared project exceeds the supported size.");
            using(var output=new MemoryStream()){
                output.Write(Signature,0,Signature.Length);
                using(var gzip=new GZipStream(output,CompressionMode.Compress,true))gzip.Write(json,0,json.Length);
                Bin.Require(output.Length<=Limit,"The compressed project exceeds the supported size.");
                Bin.Atomic(path,output.ToArray());
            }
            Remember(path);
        }
        void Remember(string path){savedPath=Path.GetFullPath(path);savedHash=Bin.Hex(Bin.Hash(File.ReadAllBytes(path)));}
        public void CheckUnchanged(string path){
            if(savedPath==null||!string.Equals(savedPath,Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase))return;
            Bin.Require(File.Exists(path)&&Bin.Hex(Bin.Hash(File.ReadAllBytes(path)))==savedHash,"This project was changed by another tool. Reopen its latest saved version before saving, or use Save as to preserve your separate edits.");
        }
        public void EmbedWad(string path){
            if(string.IsNullOrWhiteSpace(path)){Wad=null;WadSha256=null;return;}
            Bin.Require(new FileInfo(path).Length<=Limit/2,"The PWAD is too large for this project.");
            byte[] bytes=File.ReadAllBytes(path);
            Bin.Require(bytes.Length>=12&&(Encoding.ASCII.GetString(bytes,0,4)=="PWAD"||Encoding.ASCII.GetString(bytes,0,4)=="IWAD"),"Invalid source WAD signature.");
            Wad=bytes;WadSha256=Bin.Hex(Bin.Hash(bytes));
        }
        public string ResolveWad(string cacheDirectory){
            if(Wad==null)return null;
            Validate(this);Directory.CreateDirectory(cacheDirectory);
            string path=Path.Combine(cacheDirectory,WadSha256+".wad");
            if(!File.Exists(path)||Bin.Hex(Bin.Hash(File.ReadAllBytes(path)))!=WadSha256)Bin.Atomic(path,Wad);
            return path;
        }
        public bool MatchesRom(string path){
            if(string.IsNullOrWhiteSpace(path)||!File.Exists(path))return false;
            long length=new FileInfo(path).Length;
            if(length!=0x200000&&length!=0x200200&&length!=0x400000&&length!=0x400200)return false;
            // ROMs may include a 512-byte copier header; Rom.SourceHash uses normalized bytes.
            byte[] bytes=File.ReadAllBytes(path);
            if((bytes.Length&0x7fff)==512)bytes=bytes.Skip(512).ToArray();
            return string.Equals(Bin.Hex(Bin.Hash(bytes)),BaseRomSha256,StringComparison.OrdinalIgnoreCase);
        }
        public Rom OpenNative(string path,string resources){
            Bin.Require(MatchesRom(path),"Choose the exact base ROM used by this project. A different or exported ROM cannot replace it.");
            var rom=new Rom(path,resources);
            Bin.Require(Native!=null,"This converter project has not yet prepared editable native maps. Open it in DoomSNESconv first.");
            // Loading must not alias the document: a failed editor session cannot modify its source.
            rom.LoadProjectData(ProjectJson.Create().Deserialize<Project>(ProjectJson.Create().Serialize(Native)));
            rom.PromoteEditedAssetMaps();
            return rom;
        }
        public void CaptureNative(Rom rom){
            Bin.Require(rom.SourceHash==BaseRomSha256,"The edited maps belong to another base ROM.");
            rom.PromoteEditedAssetMaps();
            BaseRomPath=rom.PathName;
            Native=ProjectJson.Create().Deserialize<Project>(ProjectJson.Create().Serialize(rom.Project));
            Native.Version=Native.CustomSprites==null?1:2;
            if(Setup==null)Setup=new ConverterSetup{Options=new ConversionOptions()};
            if(Native.Placement!=null){
                if(Setup.Options==null)Setup.Options=new ConversionOptions();
                PwadFixPolicy.Capture(rom,Setup.Options);
                var active=CampaignStorage.Playable(Native).ToArray();
                var chosen=CampaignPlacement.Copy(Setup.Options.MapDestinations);
                foreach(var m in active){
                    if(m.Slot==MapNames.SourceSlot(m.SourceMarker))chosen.Remove(m.SourceMarker);
                    else chosen[m.SourceMarker]=m.Slot;
                }
                Setup.Options.MapDestinations=chosen;
                Setup.Options.LinearExits=Native.Placement.LinearExits;
                Setup.Maps=active.Select(m=>m.SourceMarker).ToArray();
            }
            Setup.Rom=rom.PathName;Setup.Engine=Native.Engine;Setup.Audio=Native.Audio;
            Setup.Graphics=Native.Graphics;Setup.Texts=Native.Texts;
            Setup.AllowExpanded=Native.AllowExpandedAssets;
            Setup.Actors=new ConverterActorDraft{SourceSha256=rom.SourceHash,Draft=Native.ActorDraft??ActorProjectDraft.Import(rom.Bytes),Sprites=Native.CustomSprites,Version=Native.CustomSprites==null?1:2};
        }
    }
}
