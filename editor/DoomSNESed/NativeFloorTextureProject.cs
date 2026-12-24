using System;using System.IO;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public sealed class NativeFloorTextureOverride {
  public int Colour;public byte[] Pixels;
  public NativeFloorTextureOverride Clone(){return new NativeFloorTextureOverride{Colour=Colour,Pixels=Pixels==null?null:(byte[])Pixels.Clone()};}
 }
 // Indexed64x64 tiles use the ROM palette and native lighting maps. Colour255
 // remains sky. A default tile covers unassigned floor/ceiling colour values.
 // This data model is not yet exposed as an Engine setting until owned-ROM
 // installation and reopening can preserve it correctly.
 public sealed class NativeFloorTextureProject {
  public bool Enabled;public byte[] DefaultPixels;public List<NativeFloorTextureOverride> Textures=new List<NativeFloorTextureOverride>();
  public void Validate(){
   Bin.Require(DefaultPixels!=null&&DefaultPixels.Length==4096,"Textured floors require a64x64 default texture.");
   Bin.Require(Textures!=null&&Textures.Count<=255&&Textures.All(t=>t!=null&&t.Colour>=0&&t.Colour<255&&t.Pixels!=null&&t.Pixels.Length==4096),"Invalid floor texture mapping;255 is reserved for sky.");
   Bin.Require(Textures.Select(t=>t.Colour).Distinct().Count()==Textures.Count,"A floor colour has more than one texture mapping.");
  }
  public NativeFloorTextureProject Clone(){return new NativeFloorTextureProject{Enabled=Enabled,DefaultPixels=DefaultPixels==null?null:(byte[])DefaultPixels.Clone(),Textures=Textures==null?null:Textures.Select(t=>t==null?null:t.Clone()).ToList()};}
  public NativeFloorTexturePlan Plan(){Validate();return new NativeFloorTexturePlan(this);}
  public byte[] Encode(){
   var plan=Plan();using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream)){
    writer.Write(new byte[]{82,76,70,76,79,79,82,49});writer.Write((ushort)1);writer.Write((ushort)(Enabled?1:0));writer.Write((ushort)plan.Tiles.Length);writer.Write((ushort)0);
    writer.Write(plan.Selectors);foreach(var tile in plan.Tiles)writer.Write(tile);return stream.ToArray();
   }
  }
  public static NativeFloorTextureProject Decode(byte[] data){
   Bin.Require(data!=null&&data.Length>=272&&Bin.Matches(data,0,new byte[]{82,76,70,76,79,79,82,49})&&Bin.U16(data,8)==1&&Bin.U16(data,10)<=1&&Bin.U16(data,14)==0,"Invalid floor texture project data.");
   int count=Bin.U16(data,12);Bin.Require(count>=1&&count<=256&&data.Length==272+count*4096&&data[271]==0,"Invalid floor texture project length or sky mapping.");
   for(int i=0;i<255;i++)Bin.Require(data[16+i]<count,"Floor texture selector exceeds its tile data.");
   var project=new NativeFloorTextureProject{Enabled=Bin.U16(data,10)!=0,DefaultPixels=Bin.Slice(data,272,4096)};
   for(int i=0;i<255;i++)if(data[16+i]!=0)project.Textures.Add(new NativeFloorTextureOverride{Colour=i,Pixels=Bin.Slice(data,272+data[16+i]*4096,4096)});
   Bin.Require(project.Encode().SequenceEqual(data),"Floor texture project is not canonical or contains unreferenced/duplicate tiles.");return project;
  }
 }
 public sealed class NativeFloorTexturePlan {
  public readonly byte[][] Tiles;public readonly byte[] Selectors;
  public int TextureBytes{get{return Tiles.Length*4096;}}
  internal NativeFloorTexturePlan(NativeFloorTextureProject project){
   var tiles=new List<byte[]>{(byte[])project.DefaultPixels.Clone()};Selectors=new byte[256];
   foreach(var entry in project.Textures.OrderBy(t=>t.Colour)){int index=tiles.FindIndex(t=>t.SequenceEqual(entry.Pixels));if(index<0){index=tiles.Count;tiles.Add((byte[])entry.Pixels.Clone());}Selectors[entry.Colour]=(byte)index;}Tiles=tiles.ToArray();
  }
  public byte[] Descriptors(IList<int> addresses){
   Bin.Require(addresses!=null&&addresses.Count==Tiles.Length,"Floor texture addresses do not match the deduplicated tile plan.");
   foreach(int address in addresses)Bin.Require(address>=0&&address<=0x200000-4096&&(address&65535)<=65536-4096,"Floor texture exceeds a native ROM bank.");
   var data=new byte[1024];for(int i=0;i<255;i++){int address=addresses[Selectors[i]];Bin.W16(data,i*4,address&65535);data[i*4+2]=(byte)(0x40+(address>>16));}return data;
  }
 }
}
