using System;using System.IO;using System.Diagnostics;using System.ComponentModel;using System.Linq;
namespace DoomSNESed {
 public static class EngineReadTests {
  static void Check(bool ok,string why){Bin.Require(ok,"Engine reads: "+why);}
  public static void Run(string path,string output){Directory.CreateDirectory(output);byte[] bytes=File.ReadAllBytes(path);var settings=new EngineSettings();var watch=Stopwatch.StartNew();int fields=0;
   for(int repeat=0;repeat<20;repeat++){object[] panels={new PlayerInventoryProperties(settings,bytes,InventorySkill.Easy),new PlayerMovementProperties(settings,bytes),new AutomapProperties(settings,bytes)};foreach(var panel in panels)foreach(PropertyDescriptor property in TypeDescriptor.GetProperties(panel)){property.GetValue(panel);fields++;}}
   Check(watch.ElapsedMilliseconds<5000,"repeated inventory/movement/automap reads blocked longer than five seconds");
   var before=EngineStorage.Owned(bytes).Where(b=>b.Pointers.Length>0).ToArray();if(before.Length>0){var first=before[0];byte old=bytes[first.InitialAddress+14];bytes[first.InitialAddress+14]=0;Check(!EngineStorage.Owned(bytes).Any(b=>b.InitialAddress==first.InitialAddress),"mutated header was read from a stale cache");bytes[first.InitialAddress+14]=old;Check(EngineStorage.Owned(bytes).Any(b=>b.InitialAddress==first.InitialAddress),"restored header not recognized");byte original=bytes[first.InitialAddress];first.Data[0]^=128;Check(bytes[first.InitialAddress]==original,"owned block copy aliases ROM");}
   byte[] sample={10,20,30};Check(Bin.Matches(sample,1,new byte[]{20,30})&&!Bin.Matches(sample,2,new byte[]{30,40})&&!Bin.Matches(sample,-1,new byte[]{10})&&!Bin.Matches(sample,int.MaxValue,new byte[0]),"range comparison bounds");byte[] copy=Bin.Slice(sample,1,2);copy[0]=0;Check(sample[1]==20,"slice aliases ROM");bool invalid=false;try{Bin.Slice(sample,2,2);}catch(InvalidDataException){invalid=true;}Check(invalid,"out-of-range slice accepted");
   File.WriteAllText(Path.Combine(output,"engine-read-results.txt"),"PASS "+fields+" inventory/movement/automap property reads in "+watch.Elapsed.TotalMilliseconds.ToString("F1")+" ms; "+before.Length+" live helpers; mutable-ROM validation/copy/bounds checks.\r\n");
  }
 }
}
