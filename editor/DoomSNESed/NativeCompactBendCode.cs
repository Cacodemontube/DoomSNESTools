using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // The retail sequencer's packed pitch stream adds units of1/20 semitone.
 // EB continues an initially centered held note without restarting its envelope.
 // Nonzero initial bends use the calibrated DSP encoder instead.
 public static class NativeCompactBendCode {
  public static void VerifyDriver(byte[] rom){byte[] driver=NativeMusicGate.Driver(rom);Bin.Require(Bin.U16(driver,0x1c37-0x700+11*2)==0x173e&&Bin.Matches(driver,0x173e-0x700,Convert.FromBase64String("6ADVxgLV2gLoBtVmA1/MFw=="))&&Bin.Matches(driver,0x17cc-0x700,Convert.FromBase64String("P7oL+In1xgLEPPXaAsQ9Pw0a/SgPLd1cXFxc8ChgiPiNAGgAEAHcejzVxgLd1doCjwCKP9IY+ImuaADww9S1P/YbX/cWrt1oANADXzMXaAHQCz8NGtS1P/YbX/cWaALQBT+UFy+a9LUtPw0aL7I="))&&Bin.Matches(driver,0x195e-0x700,Convert.FromBase64String("9e4C1lsB9QID1lwB9XYCjRTPgKiExE7dqAPET/XaAv31xgJ6TtpO9U8G/fU7BnpOel/aTvV3Bv31YwZ6Tt3ritATxD/6Tj6P1ACP/AF9CIA/tR0vVQ=="))&&Bin.Matches(driver,0x1c29-0x700,Convert.FromBase64String("Pw0a1WMGPw0a1XcGL9s=")),"This SPC driver has unsupported native fine-pitch controls. Use Original music sample quality,disable compact native bends,and rebuild the score.");}
  static int Fine(int key,double semitones){Bin.Require(!double.IsNaN(semitones)&&!double.IsInfinity(semitones)&&Math.Abs(semitones)<=256,"Invalid pitch bend range.");return Math.Max(-key*20,Math.Min((127-key)*20,(int)Math.Round(semitones*20,MidpointRounding.AwayFromZero)));}
  static void Note(List<byte> data,int key,int length){bool first=true;while(length>0){int n=Math.Min(255,length);if(!first)data.Add(0xf4);if(key>=32&&key<=95)data.AddRange(new[]{(byte)(key+96),(byte)n});else data.AddRange(new[]{(byte)0xef,(byte)key,(byte)n});length-=n;first=false;}}
  static void Hold(List<byte> data,int length){while(length>0){int n=Math.Min(255,length);if(n<=15)data.Add((byte)(0x80|n));else data.AddRange(new[]{(byte)1,(byte)n});length-=n;}}
  public static bool Eligible(int key,int pitch,int start,int end,IEnumerable<NativeBendPoint> curve){var points=curve.OrderBy(p=>p.Tick).ToArray();var values=points.Where(p=>p.Tick<=start).Select(p=>p.Semitones).DefaultIfEmpty(0).Reverse().Take(1).Concat(points.Where(p=>p.Tick>start&&p.Tick<end).Select(p=>p.Semitones));return points.Where(p=>p.Tick<=start).Select(p=>p.Semitones).DefaultIfEmpty(0).Last()==0&&values.All(s=>key+s>=0&&key+s<=127&&pitch*Math.Pow(2,s/12)>=1&&pitch*Math.Pow(2,s/12)<=16383);}
  public static int PackedSize(byte[] data,int at,int end){Bin.Require(data!=null&&at>=0&&at<end&&end<=data.Length&&data[at]==0xeb,"Invalid packed pitch stream.");int p=at+1;while(p<end){int op=data[p++];if(op==0)return p-at;if(op==1){Bin.Require(p<end&&data[p]>0,"Truncated/zero packed pitch duration.");p++;}else Bin.Require(op>=0x10,"Unsupported packed pitch control.");}throw new System.IO.InvalidDataException("Packed pitch stream has no exit.");}
  public static byte[] Build(int key,int start,int end,IEnumerable<NativeBendPoint> curve,bool naturalRelease){
   return Build(key,start,end,curve,naturalRelease,0);
  }
  public static byte[] Build(int key,int start,int end,IEnumerable<NativeBendPoint> curve,bool naturalRelease,int baseFine){
   Bin.Require(key>=0&&key<=127&&start>=0&&end>start&&end-start<=1000000&&curve!=null,"Invalid compact bent-note range.");var ordered=curve.Select(p=>{Bin.Require(p!=null&&p.Tick>=0,"Invalid bend event.");Fine(key,p.Semitones);return p;}).OrderBy(p=>p.Tick).GroupBy(p=>p.Tick).Select(g=>g.Last()).ToArray();Bin.Require(ordered.Length<=500000,"Too many bend events.");int initial=Fine(key,ordered.Where(p=>p.Tick<=start).Select(p=>p.Semitones).DefaultIfEmpty(0).Last());var points=new List<KeyValuePair<int,int>>{new KeyValuePair<int,int>(start,initial)};int previous=initial;foreach(var point in ordered.Where(p=>p.Tick>start&&p.Tick<end)){int fine=Fine(key,point.Semitones);if(fine!=previous){points.Add(new KeyValuePair<int,int>(point.Tick,fine));previous=fine;}}points.Add(new KeyValuePair<int,int>(end,previous));
   Bin.Require(baseFine==0&&initial==0,"Native compact bends must start centered. Use calibrated DSP bends for nonzero initial tuning.");var data=new List<byte>();Note(data,key,points[1].Key-start);
   if(points.Count>2){data.Add(0xeb);int current=0;for(int i=1;i<points.Count-1;i++){int target=points[i].Value-initial,difference=target-current,length=points[i+1].Key-points[i].Key;while(Math.Abs(difference)>7){int step=difference>0?7:-7;data.Add((byte)((8+step)<<4));current+=step;difference-=step;}if(difference!=0){int n=Math.Min(15,length);data.Add((byte)(((8+difference)<<4)|n));current+=difference;length-=n;}Hold(data,length);}data.Add(0);}
   data.Add(naturalRelease?(byte)0xea:(byte)0xe8);return data.ToArray();
  }
 }
}


