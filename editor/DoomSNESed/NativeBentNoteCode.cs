using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 public sealed class NativeBendPoint {public int Tick;public double Semitones;}
 // Caller supplies an already allocated note, calibrated sample/key pitch,
 // and absolute score ticks. F4 continues a note; F8/FE/FF are NOT ties.
 public static class NativeBentNoteCode {
  static void Pitch(List<byte> data,int value){data.Add(0xe0);data.Add((byte)value);data.Add((byte)(value>>8));}
  public static byte[] Build(int key,int unbentPitch,int start,int end,IEnumerable<NativeBendPoint> curve){
   return Build(key,unbentPitch,start,end,curve,false);
  }
  public static byte[] Build(int key,int unbentPitch,int start,int end,IEnumerable<NativeBendPoint> curve,bool naturalRelease){
   return Build(key,unbentPitch,start,end,curve,naturalRelease,true);
  }
  public static bool Active(int start,int end,IEnumerable<NativeBendPoint> curve){var ordered=curve.OrderBy(p=>p.Tick).GroupBy(p=>p.Tick).Select(g=>g.Last()).ToArray();return ordered.Where(p=>p.Tick<=start).Select(p=>p.Semitones).DefaultIfEmpty(0).Last()!=0||ordered.Any(p=>p.Tick>start&&p.Tick<end&&p.Semitones!=0);}
  public static byte[] Build(int key,int unbentPitch,int start,int end,IEnumerable<NativeBendPoint> curve,bool naturalRelease,bool resetPitch){
   Bin.Require(key>=0&&key<=127&&start>=0&&end>start&&end-start<=1000000&&curve!=null,"Invalid bent note range.");NativePitchBend.Offset(unbentPitch,0);
   var events=curve.Select(p=>{Bin.Require(p!=null&&p.Tick>=0,"Invalid bend event.");NativePitchBend.Offset(unbentPitch,p.Semitones);return new NativeBendPoint{Tick=p.Tick,Semitones=p.Semitones};}).ToArray();Bin.Require(events.Length<=500000,"Too many pitch bend events.");
   var ordered=events.OrderBy(p=>p.Tick).GroupBy(p=>p.Tick).Select(g=>g.Last()).ToArray();double initial=ordered.Where(p=>p.Tick<=start).Select(p=>p.Semitones).DefaultIfEmpty(0).Last();int offset=NativePitchBend.Offset(unbentPitch,initial);
   var points=new List<KeyValuePair<int,int>>{new KeyValuePair<int,int>(start,offset)};foreach(var p in ordered.Where(p=>p.Tick>start&&p.Tick<end)){int next=NativePitchBend.Offset(unbentPitch,p.Semitones);if(next!=offset){points.Add(new KeyValuePair<int,int>(p.Tick,next));offset=next;}}points.Add(new KeyValuePair<int,int>(end,0));
   var data=new List<byte>();bool first=true;for(int i=0;i<points.Count-1;i++){int length=points[i+1].Key-points[i].Key;Pitch(data,points[i].Value);while(length>0){int count=Math.Min(255,length);if(!first)data.Add(0xf4);if(key>=32&&key<=95)data.AddRange(new byte[]{(byte)(key+96),(byte)count});else data.AddRange(new byte[]{0xef,(byte)key,(byte)count});first=false;length-=count;}}
   data.Add(naturalRelease?(byte)0xea:(byte)0xe8);if(resetPitch)Pitch(data,0);return data.ToArray();
  }
 }
}
