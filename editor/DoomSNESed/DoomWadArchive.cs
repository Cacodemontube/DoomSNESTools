using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Text;
namespace DoomSNESed {
 public sealed class DoomWadLump {public string Name;public byte[] Data;public DoomWadLump(string name,byte[] data){Name=name;Data=data;}}
 public static class DoomWadArchive {
  public static string Name(string value){value=(value??"").Trim().ToUpperInvariant();Bin.Require(value.Length>0&&value.Length<=8&&value.All(c=>c>=33&&c<=126),"Doom lump/texture names require 1..8 ASCII characters: "+value);return value;}
  public static void WriteName(BinaryWriter writer,string value){byte[] data=new byte[8];Encoding.ASCII.GetBytes(Name(value)).CopyTo(data,0);writer.Write(data);}
  public static byte[] Data(Action<BinaryWriter> write){using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream)){write(writer);return stream.ToArray();}}
  public static void Signed(BinaryWriter writer,int value){Bin.Require(value>=short.MinValue&&value<=short.MaxValue,"A map coordinate/height exceeds classic Doom's signed 16-bit range.");writer.Write((short)value);}
  public static List<DoomWadLump> Read(byte[] data,bool requireIwad=false){Bin.Require(data!=null&&data.Length>=12,"Truncated WAD.");string magic=Encoding.ASCII.GetString(data,0,4);Bin.Require(requireIwad?magic=="IWAD":magic=="IWAD"||magic=="PWAD","Choose a Doom 1 IWAD.");int count=BitConverter.ToInt32(data,4),directory=BitConverter.ToInt32(data,8);Bin.Require(count>=0&&count<=100000&&directory>=12&&(long)directory+count*16L<=data.Length,"Invalid WAD directory.");var lumps=new List<DoomWadLump>();for(int i=0;i<count;i++){int p=directory+i*16,start=BitConverter.ToInt32(data,p),length=BitConverter.ToInt32(data,p+4);Bin.Require(start>=0&&length>=0&&(long)start+length<=data.Length,"WAD lump exceeds its file.");lumps.Add(new DoomWadLump(WadFile.Name(data,p+8),Bin.Slice(data,start,length)));}return lumps;}
  public static byte[] Write(List<DoomWadLump> lumps){return Data(w=>{w.Write(Encoding.ASCII.GetBytes("PWAD"));w.Write(lumps.Count);w.Write(0);var offsets=new List<int>();foreach(var lump in lumps){offsets.Add(checked((int)w.BaseStream.Position));w.Write(lump.Data);}int directory=checked((int)w.BaseStream.Position);for(int i=0;i<lumps.Count;i++){w.Write(offsets[i]);w.Write(lumps[i].Data.Length);WriteName(w,lumps[i].Name);}w.BaseStream.Position=8;w.Write(directory);});}
  public static byte[] Required(List<DoomWadLump> lumps,string name){var lump=lumps.LastOrDefault(l=>l.Name==name);Bin.Require(lump!=null,"The base Doom IWAD is missing "+name+".");return lump.Data;}
 }
 public sealed class DoomWadMapChoice {public bool Include=true;public int Slot;public string Marker;}
 public sealed class DoomWadExportOptions {
  public bool SnesTextures,UseSnesPalette;public string BaseIwad;
  public List<DoomWadMapChoice> Maps=new List<DoomWadMapChoice>();public Dictionary<int,string> Walls=new Dictionary<int,string>(),Flats=new Dictionary<int,string>();public Dictionary<int,int> Things=new Dictionary<int,int>();
 }
 public sealed class DoomWadExportResult {public byte[] Data;public string Report;}
}
