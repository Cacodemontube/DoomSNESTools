using System;using System.IO;
namespace DoomSNESed {
 // Map-only inputs are deliberately separate from editable ROMs. Detecting a
 // legacy level loader does not authorize engine patches or artwork writes.
 public sealed class DoomWadExportInput {
  public readonly string PathName,Resources;public readonly byte[] Bytes;public readonly Project Project;public readonly Rom AssetRom;public readonly string ReadReport;
  public DoomWadExportInput(Rom rom){AssetRom=rom;PathName=rom.PathName;Resources=rom.Resources;Bytes=rom.Bytes;Project=rom.Project;ReadReport="Supported editable ROM layout.";}
  internal DoomWadExportInput(string path,string resources,byte[] bytes,Project project,string report){PathName=path;Resources=resources;Bytes=bytes;Project=project;ReadReport=report;}
  public static DoomWadExportInput Open(string path,string resources){try{return new DoomWadExportInput(new Rom(path,resources));}catch(InvalidDataException ex){return LegacyDoomMapReader.Read(path,resources,ex.Message);}}
 }
}
