using System;using System.IO;using System.Linq;using System.Reflection;using System.Web.Script.Serialization;
namespace DoomSNESed {
 public static class SculpturedIntroProgram {
  public const int CodeBytes=1788,ArtBytes=3770;
  public sealed class Fixup{public int offset{get;set;}public int targetOffset{get;set;}public string kind{get;set;}public string targetSection{get;set;}}
  public sealed class Description{public Fixup[] relocations{get;set;}}
  static readonly byte[] code=Resource("SculptCode"),art=Resource("SculptArt");
  static readonly Fixup[] fixups=new JavaScriptSerializer().Deserialize<Description>(System.Text.Encoding.UTF8.GetString(Resource("SculptRelocations"))).relocations;
  static byte[] Resource(string name){using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("DoomSNESTools."+name)){Bin.Require(input!=null,"Missing built-in Sculptured intro data.");using(var output=new MemoryStream()){input.CopyTo(output);return output.ToArray();}}}
  static SculpturedIntroProgram(){Bin.Require(code.Length==CodeBytes&&art.Length==ArtBytes&&fixups!=null&&fixups.Length==102,"Invalid built-in Sculptured intro layout.");foreach(var f in fixups){int width=f.kind=="long"?3:f.kind=="word"?2:1;Bin.Require(new[]{"long","word","bank","low"}.Contains(f.kind)&&f.offset>0&&f.offset+width<=code.Length&&(f.targetSection=="art"||f.targetSection=="code")&&f.targetOffset>=0&&f.targetOffset<(f.targetSection=="art"?art.Length:code.Length),"Invalid Sculptured intro relocation.");}}
  public static byte[] Artwork(){return(byte[])art.Clone();}
  // DoomFX sculpt.a, after REP #$30 and after WaitX at the light sweep.
  // doommus.asm names logo1_eff = 106, module 1. Both routines expect 16-bit A/X/Y.
  const int LoadSite=0x28, SweepSite=0x2bc;
  static readonly byte[] Load={0xa9,1,0,0x22,0xba,0xfd,0x4e};
  static readonly byte[] Start={0xa0,106,0,0xa9,4,0,0x22,0x6e,0x31,0x5c};
  public const int SoundBytes=17;

  public static void CheckSound(byte[] image) {
   Bin.Require(Bin.Matches(image,0xefdba,new byte[]{0xc2,0x20,0x29,0xff,0,0xcd,0xbd,6,0xf0,0xf5,0x8d,0xbd,6,0x0a,0xaa,0xbf,0x96,0xeb,0x4e}) &&
               Bin.Matches(image,0x1c316e,new byte[]{0xa2,0,0x28,0xe2,0x20,0xc9,0x0e,0xf0,4,0xc9,2,0xd0,0x10}),
               "The Sculptured logo sound needs the original module loader and effect command.");
   var blocks=AudioRom.Blocks(image,1);
   var apu=AudioRom.Module(image,1);
   int effects=Bin.U16(apu,0x1eee);
   Bin.Require(effects>0&&effects+214<=apu.Length,"Missing sound effect table for the Sculptured logo.");
   int effect=Bin.U16(apu,effects+106*2);
   Bin.Require(blocks.Any(p=>effect>=p.Address&&effect+9<=p.Address+p.Data.Length)&&apu[effect]!=0,
               "Sound module 1 does not contain the Sculptured Software logo effect (106).");
  }
  static int Offset(int original,bool sound) {
   return sound?original+(original>=LoadSite?Load.Length:0)+(original>=SweepSite?Start.Length:0):original;
  }
  public static byte[] Build(int codeAddress,int artAddress,bool enabled,bool sound=false) {
   int count=Offset(code.Length,sound);
   Bin.Require(codeAddress>=0x1f0000&&codeAddress+count<=0x200000&&artAddress>=0&&artAddress+art.Length<=0x200000&&(artAddress&65535)+art.Length<=65536,"Sculptured intro code or artwork exceeds its native ROM bank.");
   byte[] result=new byte[count];
   if(sound){
    Bin.Require(Load.Length+Start.Length==SoundBytes && Bin.Matches(code,LoadSite-2,new byte[]{0xc2,0x30,0xf4,0,0}) &&
      Bin.Matches(code,SweepSite,new byte[]{0xa9,101,0,0x85,8}),"Sculptured intro sound timing sites differ.");
    Load.CopyTo(result,LoadSite);
    Start.CopyTo(result,SweepSite+Load.Length);
   }
   for(int i=0;i<code.Length;i++)result[Offset(i,sound)]=code[i];
   foreach(var f in fixups){
    int address=0x400000+(f.targetSection=="art"?artAddress+f.targetOffset:codeAddress+Offset(f.targetOffset,sound));
    int at=Offset(f.offset,sound);
    if(f.kind=="bank"){result[at]=(byte)(address>>16);continue;}
    int width=f.kind=="long"?3:f.kind=="word"?2:1;
    for(int i=0;i<width;i++)result[at+i]=(byte)(address>>(i*8));
   }
   if(!enabled)for(int i=4;i<8;i++)result[i]=0xea;
   return result;
  }
 }
}
