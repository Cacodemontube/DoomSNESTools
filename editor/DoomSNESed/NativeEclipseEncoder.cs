using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Original Eclipse packets, including the even/odd byte-plane layout.
 // Only CPU-decompressed graphics use this; SPC music has its own RLC wrapper.
 internal static class NativeEclipseEncoder {
  internal static byte[] Encode(byte[] input,int stagger){
   Bin.Require(input!=null&&input.Length>0&&input.Length<=65535&&(stagger==1||stagger==2),"Invalid Eclipse input.");
   int size=input.Length,half=(size+1)/2;var linear=new byte[size];for(int i=0;i<size;i++)linear[stagger==1?i:(i%2==0?i/2:half+i/2)]=input[i];
   var cost=new int[size+1];var length=new int[size+1];var mode=new int[size+1];var offset=new int[size+1];
   for(int p=1;p<=size;p++){
    int best=int.MaxValue,nBest=1,kind=0,dBest=0;
    Action<int,int,int,int> choose=(n,bytes,k,d)=>{if(stagger==2&&p>half&&n>p-half)return;int value=cost[p-n]+bytes;if(value<best){best=value;nBest=n;kind=k;dBest=d;}};
    for(int n=1;n<=Math.Min(64,p);n++)choose(n,n+1,0,0);
    int same=1;while(same<Math.Min(33,p)&&linear[p-1-same]==linear[p-1])same++;for(int n=3;n<=same;n++)choose(n,2,1,0);
    if(stagger==2){int delta=1;while(delta<Math.Min(34,p)&&linear[p-1-delta]==unchecked((byte)(linear[p-1]-delta)))delta++;for(int n=3;n<=delta;n++)choose(n,2,2,0);}
    var match=new int[Math.Min(18,p)+1];for(int d=1;d<=Math.Min(2048,size-p);d++){
     if(linear[p-1]!=linear[p-1+d])continue;if(stagger==1&&d<=32)choose(1,1,3,d);
     int n=1;while(n<match.Length-1&&linear[p-1-n]==linear[p-1-n+d])n++;
     for(int count=3;count<=n;count++)if(match[count]==0)match[count]=d;
    }
    for(int n=3;n<match.Length;n++)if(match[n]!=0)choose(n,2,4,match[n]);
    cost[p]=best;length[p]=nBest;mode[p]=kind;offset[p]=dBest;
   }
   var data=new List<byte>{8,0,(byte)size,(byte)(size>>8),(byte)stagger};
   for(int p=size;p>0;){int n=length[p],d=offset[p];switch(mode[p]){
    case 0:data.Add((byte)(64+n-1));for(int i=p-n;i<p;i++)data.Add(linear[i]);break;
    case 1:data.Add((byte)(n-2));data.Add(linear[p-1]);break;
    case 2:data.Add((byte)(32+n-3));data.Add(linear[p-1]);break;
    case 3:data.Add((byte)(32+d-1));break;
    default:data.Add((byte)(128|((n-3)<<3)|((d-1)>>8)));data.Add((byte)(d-1));break;
   }p-=n;}
   data.Add(0);byte[] result=data.ToArray();Bin.Require(NativeCompression.Decode(result,0).SequenceEqual(input),"Eclipse compression changed graphics bytes.");return result;
  }
  internal static byte[] Best(byte[] decoded,byte[] baseline){var best=baseline;foreach(int stagger in new[]{1,2}){var packed=Encode(decoded,stagger);if(packed.Length<best.Length)best=packed;}return best;}
 }
}
