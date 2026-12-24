using System;
namespace DoomSNESed {
    // Two seconds of signed stereo voice samples, decimated for display only.
    // Size is bounded regardless of song duration. No buffers affect playback.
    public sealed class SpcVoiceWaveforms {
        const int Decimation=8,Rate=32000/Decimation,Capacity=Rate*2;
        readonly short[] data=new short[Capacity*16];readonly object sync=new object();long first=long.MaxValue,last=-1;
        public int StorageBytes{get{return data.Length*2;}}
        public void Append(int sourceFrame,short[] voices,int frames){if(voices==null||frames<0||voices.Length<frames*16)throw new ArgumentException("Invalid voice buffer.");lock(sync){for(int i=0;i<frames;i++){int absolute=sourceFrame+i;if(absolute%Decimation!=0)continue;long sample=absolute/Decimation;int target=(int)(sample%Capacity)*16;Array.Copy(voices,i*16,data,target,16);if(first==long.MaxValue)first=sample;last=sample;}if(last>=0)first=Math.Max(first,last-Capacity+1);}}
        public void Copy(int voice,double seconds,short[] left,short[] right){if(voice<0||voice>=8||left==null||right==null||left.Length!=right.Length)throw new ArgumentException("Invalid waveform destination.");lock(sync){long end=(long)Math.Floor(Math.Max(0,seconds)*Rate);for(int i=0;i<left.Length;i++){long at=end-left.Length+1+i;if(at<first||at>last){left[i]=right[i]=0;continue;}int index=(int)(at%Capacity)*16+voice*2;left[i]=data[index];right[i]=data[index+1];}}}
    }
}
