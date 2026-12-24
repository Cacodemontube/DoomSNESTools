using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    public static partial class NativeMusicPatterns {
        // Work in complete driver commands. Pitch streams and tempo/global
        // controls are never split. Barriers each have a unique ID, so a
        // shared phrase cannot cross tracks or contain another pattern call.
        sealed class Phrase {
            internal int Count,Gain,Length,Saving;
            internal int[] Starts;
        }
        sealed class Suffixes {
            internal int[] Order,Lcp;
            readonly int[] hist;
            void Sort(int[] src,int[] dest,int[] ranks,int shift){
                Array.Clear(hist,0,hist.Length);
                int n=src.Length;
                foreach(int i in src)hist[i+shift<n?ranks[i+shift]:0]++;
                int running=0;
                for(int i=0;i<hist.Length;i++){
                    int count=hist[i];hist[i]=running;running+=count;
                }
                foreach(int i in src)dest[hist[i+shift<n?ranks[i+shift]:0]++]=i;
            }
            internal Suffixes(int[] commands){
                int n=commands.Length;
                var order=Order=Enumerable.Range(0,n).ToArray();
                var temp=new int[n];var next=new int[n];
                var keys=(int[])commands.Clone();
                hist=new int[Math.Max(n,keys.Max())+1];
                for(int d=1;d<n;d*=2){
                    Sort(order,temp,keys,d);Sort(temp,order,keys,0);
                    int rank=1;next[order[0]]=1;
                    for(int i=1;i<n;i++){
                        int a=order[i-1],b=order[i];
                        if(keys[a]!=keys[b]||(a+d<n?keys[a+d]:0)!=(b+d<n?keys[b+d]:0))rank++;
                        next[b]=rank;
                    }
                    var old=keys;keys=next;next=old;
                    if(rank==n)break;
                }
                Lcp=new int[n+1];
                for(int i=0;i<n;i++)temp[order[i]]=i;
                int length=0;
                for(int i=0;i<n;i++){
                    int k=temp[i];
                    if(k==0){length=0;continue;}
                    int j=order[k-1];
                    while(i+length<n&&j+length<n&&commands[i+length]==commands[j+length])length++;
                    Lcp[k]=length;
                    if(length!=0)length--;
                }
            }
        }
        // Each call costs 12 bytes, plus a gain restore for phrases that
        // changed it. Adjacent copies use the driver's repeat byte up to
        // 255 times. Evaluate actual non-overlapping runs, including gaps
        // left by phrases already chosen in this pass.
        static int Match(Phrase p,bool[] used,List<int> chosen){
            int copies=0,calls=0,end=-1,run=0;
            foreach(int i in p.Starts){
                if(i<end)continue;
                if(used!=null){
                    int j=i;
                    while(j<i+p.Count&&!used[j])j++;
                    if(j<i+p.Count)continue;
                }
                if(i!=end||run==255){calls++;run=0;}
                if(chosen!=null)chosen.Add(i);
                copies++;run++;end=i+p.Count;
            }
            return (copies-1)*p.Length-calls*(p.Gain<0?12:14);
        }
        static List<Phrase> FindPhrases(Token[] notes,int nextId){
            int n=notes.Length;
            var keys=new int[n];var bytes=new int[n+1];var latestGain=new int[n+1];
            for(int i=0;i<n;i++){
                var t=notes[i];
                keys[i]=t.Blocked?nextId++:t.Id;
                bytes[i+1]=bytes[i]+(t.Pattern>=0?12:t.Bytes.Length);
                latestGain[i+1]=t.Pattern<0&&t.Bytes[0]==0xf2?i+1:latestGain[i];
            }
            var tree=new Suffixes(keys);
            int[] sorted=tree.Order;
            // Do not store shifted copies of an otherwise identical match.
            var changed=new int[n];
            for(int i=1;i<n;i++){
                int a=sorted[i],b=sorted[i-1];
                changed[i]=changed[i-1]+(a==0||b==0||keys[a-1]!=keys[b-1]?1:0);
            }
            var phrases=new List<Phrase>();
            var starts=new int[n];var depths=new int[n];int top=0,space=n*48;
            for(int i=1;i<=n;i++){
                int first=i-1,depth=tree.Lcp[i];
                while(top>0&&depths[top-1]>depth){
                    top--;first=starts[top];
                    if(changed[i-1]==changed[first])continue;
                    int count=depths[top],copies=i-first,at=sorted[first];
                    int width=bytes[at+count]-bytes[at];
                    if((long)(copies-1)*width<=12)continue;
                    // Bound memory on long trills and very dense RMI files.
                    // Keep the short repeating units and long exact phrases.
                    if(count>n/2)continue;
                    // Exhaustively keep the first few periods. Restricting
                    // this to powers of two misses long repeated motifs
                    // whose shortest period is, for example, 40 commands.
                    if(copies>128&&count>32&&(long)count*copies>4L*n&&(count&(count-1))!=0)continue;
                    if(copies>space&&copies>8)continue;
                    space-=copies;
                    var positions=new int[copies];Array.Copy(sorted,first,positions,0,copies);
                    Array.Sort(positions);
                    int gain=latestGain[at+count];
                    var p=new Phrase{Count=count,Length=width,Starts=positions,
                        Gain=gain>at?notes[gain-1].Bytes[1]:-1};
                    p.Saving=Match(p,null,null);
                    if(p.Saving>0)phrases.Add(p);
                }
                if(depth>0&&(top==0||depth>depths[top-1])){
                    starts[top]=first;depths[top++]=depth;
                }
            }
            return phrases;
        }
        static void Phrases(List<List<Token>> tracks,List<byte[]> pool,List<int> gains,int nextId,bool density){
            for(int pass=0;pass<4;pass++){
                var notes=tracks.SelectMany(t=>t).ToArray();int n=notes.Length;
                if(n<3)return;
                var phrases=FindPhrases(notes,nextId);
                if(phrases.Count==0)return;
                var used=new bool[n];var calls=new Token[n];var places=new List<int>();
                int saved=0;
                var ranked=phrases.OrderByDescending(p=>density?(double)p.Saving/(p.Length+24):p.Saving)
                    .ThenByDescending(p=>p.Saving).ThenBy(p=>p.Starts[0]);
                foreach(var p in ranked){
                    places.Clear();
                    int bytes=Match(p,used,places);
                    if(bytes<=0)continue;
                    int a=places[0];
                    var body=new List<byte>(p.Length);
                    for(int j=0;j<p.Count;j++)body.AddRange(notes[a+j].Bytes);
                    int id=pool.Count;
                    pool.Add(body.ToArray());gains.Add(p.Gain);saved+=bytes;
                    foreach(int place in places){
                        calls[place]=new Token{Pattern=id};
                        for(int j=place;j<place+p.Count;j++)used[j]=true;
                    }
                }
                if(saved==0)return;
                int k=0;
                foreach(var track in tracks){
                    int end=k+track.Count;track.Clear();
                    for(;k<end;k++){
                        if(!used[k])track.Add(notes[k]);
                        else if(calls[k]!=null)track.Add(calls[k]);
                    }
                }
            }
        }
    }
}
