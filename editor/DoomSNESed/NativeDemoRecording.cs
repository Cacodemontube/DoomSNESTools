using System;using System.Collections.Generic;using System.Collections.ObjectModel;
namespace DoomSNESed {
 public struct NativeDemoEvent {
  public int Polls,Buttons;
  public NativeDemoEvent(int polls,int buttons){Polls=polls;Buttons=buttons;}
 }
 // Source format: little-endian duration/JOY word pairs, not a PC Doom .lmp.
 // Poll counts deliberately have no claimed conversion to video seconds.
 public sealed class NativeDemoRecording {
  public const int MaximumBytes=4096,PadMask=0xfff0,MenuMask=0x3000;
  readonly byte[] bytes;readonly ReadOnlyCollection<NativeDemoEvent> events;
  public string Name{get;private set;}public int TotalPolls{get;private set;}
  public ReadOnlyCollection<NativeDemoEvent> Events{get{return events;}}
  public byte[] Bytes{get{return (byte[])bytes.Clone();}}
  NativeDemoRecording(byte[] source,string name,List<NativeDemoEvent> records,int total){bytes=(byte[])source.Clone();Name=name;events=records.AsReadOnly();TotalPolls=total;}
  public static NativeDemoRecording Read(byte[] data,string name){
   Bin.Require(data!=null&&data.Length>=4&&data.Length<=MaximumBytes&&data.Length%4==0,"A native demo needs 1..1024 complete duration/joystick word pairs (4..4096 bytes).");
   var records=new List<NativeDemoEvent>();int total=0;
   for(int p=0;p<data.Length;p+=4){int count=Bin.U16(data,p),joy=Bin.U16(data,p+2);Bin.Require(count>0,"A native demo contains a zero-duration record at byte "+p+".");Bin.Require((joy&~PadMask)==0,"A native demo contains non-controller bits at byte "+(p+2)+".");records.Add(new NativeDemoEvent(count,joy));total=checked(total+count);}
   return new NativeDemoRecording(data,name??"Native demo",records,total);
  }
 }
 // Checked host-side timing oracle for the forthcoming native CPU player.
 // This class does not install hooks or make a demo-capable ROM by itself.
 public sealed class NativeDemoCursor {
  readonly NativeDemoRecording recording;readonly bool suppressMenuButtons;int next,remaining,buttons,consumed;bool cancelled;
  public NativeDemoCursor(NativeDemoRecording data,bool suppressMenus=true){Bin.Require(data!=null,"Choose a native demo recording.");recording=data;suppressMenuButtons=suppressMenus;}
  public int ConsumedPolls{get{return consumed;}}public int RemainingPolls{get{return cancelled?0:recording.TotalPolls-consumed;}}
  public bool Finished{get{return cancelled||consumed==recording.TotalPolls;}}
  public bool TryRead(out int joy){
   joy=0;if(cancelled)return false;
   if(remaining==0){if(next==recording.Events.Count)return false;var item=recording.Events[next++];remaining=item.Polls;buttons=item.Buttons;}
   remaining--;consumed++;joy=suppressMenuButtons?buttons&~NativeDemoRecording.MenuMask:buttons;return true;
  }
  public void Cancel(){cancelled=true;remaining=buttons=0;}
  // The caller must reset the level as well when restarting an attract demo.
  public void Restart(){next=remaining=buttons=consumed=0;cancelled=false;}
 }
}
