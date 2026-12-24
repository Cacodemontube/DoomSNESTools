using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Recolor already admitted note intervals. No admission,priority,clipping or
 // source timing decisions are made here; only physical score tracks change.
 public static class MusicVoicePacking {
  static int Patch(MusicSettings settings,MusicNote note){var assignment=settings.Assignments.FirstOrDefault(a=>a.Channel==note.Channel&&a.Program==note.Program&&(a.Key<0||a.Key==note.Key));if(assignment!=null)return MusicVariantPacking.Patch(settings,assignment);if(note.Channel==9)return note.Key==35||note.Key==36?46:note.Key==38||note.Key==40?42:note.Key==42||note.Key==44||note.Key==46?47:41;return note.Program>=32&&note.Program<40?45:44;}
        // Once the voice priority pass has decided which notes can play,
        // match each chord as a unit. The cheapest assignment often keeps
        // repeated percussion on the same voice, while neighboring pitches
        // fit the SPC driver's one-byte relative note command.
        sealed class Sound {
            internal MusicNote Note;
            internal int Patch,Key,Channel;
            internal Sound(MusicNote note,MusicSettings settings){
                Note=note;Channel=note.Channel;
                var a=settings.Assignments.FirstOrDefault(q=>q.Channel==note.Channel&&q.Program==note.Program&&(q.Key<0||q.Key==note.Key));
                Patch=MusicVoicePacking.Patch(settings,note);
                int raw=a==null?Patch:a.Patch;
                Key=Math.Max(0,Math.Min(127,NativeVoicing.Pitch(note,raw)+(a==null?0:a.Transpose)));
            }
        }
        static int Cost(Sound a,Sound b,int releaseTicks){
            if(a==null)return 2000;
            if(a.Note.End>b.Note.Start)return 100000000;
            int gap=(int)(b.Note.Start-a.Note.End),delta=b.Key-a.Key;
            int result=gap<releaseTicks?2000000+100*(releaseTicks-gap):0;
            if(a.Patch!=b.Patch)result+=2048;
            else if(a.Channel!=b.Channel)result+=88;
            if(gap>0)result+=640+Math.Min(gap,128);
            if(delta>=-8&&delta<=7&&b.Note.End-b.Note.Start<=8)result-=760;
            result+=Math.Min(32,Math.Abs(delta));
            return result;
        }
        // Compare local transitions on the already admitted voices. Both
        // ends of a move matter: taking an idle voice now may force two
        // extra instrument changes on the very next chord.
        sealed class Link {
            internal Link Before,After;
            internal Sound S;
        }
        static void Join(Link a,Link b){
            a.After=b;if(b!=null)b.Before=a;
        }
        static int CostBetween(Link a,Link b,int releaseTicks){
            if(b==null)return 0;
            return Cost(a.S,b.S,releaseTicks);
        }
        internal static List<MusicNote>[] Route(List<MusicNote>[] seed,MusicSettings settings,int maximum,int releaseTicks){
            var heads=Enumerable.Range(0,maximum).Select(i=>new Link()).ToArray();
            var notes=new List<Link>();
            for(int i=0;i<seed.Length;i++){
                var prev=heads[i];
                foreach(var n in seed[i]){
                    var item=new Link{S=new Sound(n,settings)};
                    notes.Add(item);Join(prev,item);prev=item;
                }
            }
            var ordered=notes.OrderBy(x=>x.S.Note.Start).ToArray();
            for(int run=0;run<3;run++){
                var cursor=(Link[])heads.Clone();bool progress=false;
                foreach(var here in ordered){
                    var a=here.Before;var after=here.After;
                    int from=Array.IndexOf(cursor,a),to=from,shift=0,best=0;
                    Bin.Require(from>=0,"Lost track of an allocated music note.");
                    int input=CostBetween(a,here,releaseTicks),output=CostBetween(here,after,releaseTicks);
                    int compact=CostBetween(a,after,releaseTicks);
                    for(int i=0;i<maximum;i++){
                        if(i==from)continue;
                        var b=cursor[i];var following=b.After;
                        if(b.S!=null&&b.S.Note.End>here.S.Note.Start)continue;
                        int delta=CostBetween(b,here,releaseTicks)-input-CostBetween(b,following,releaseTicks);
                        int trade=delta+CostBetween(a,following,releaseTicks);
                        if(trade<best){best=trade;to=i;shift=1;}
                        if(following!=null&&following.S.Note.Start<here.S.Note.End)continue;
                        trade=delta+compact+CostBetween(here,following,releaseTicks)-output;
                        if(trade<best){best=trade;to=i;shift=2;}
                    }
                    if(shift!=0){
                        var b=cursor[to];var following=b.After;
                        if(shift==1)Join(a,following);
                        else{Join(a,after);Join(here,following);}
                        Join(b,here);progress=true;
                    }
                    cursor[to]=here;
                }
                if(!progress)break;
            }
            var tracks=new List<List<MusicNote>>();
            foreach(var head in heads)if(head.After!=null){
                var track=new List<MusicNote>();
                for(var item=head.After;item!=null;item=item.After)track.Add(item.S.Note);
                tracks.Add(track);
            }
            return tracks.Count>0?tracks.ToArray():seed;
        }
        internal static List<MusicNote>[] Match(List<MusicNote>[] original,MusicSettings settings,int maximum,int releaseTicks){
            var tracks=Enumerable.Range(0,maximum).Select(i=>new List<MusicNote>()).ToArray();
            var notes=original.SelectMany(v=>v).OrderBy(n=>n.Start).ThenBy(n=>n.Channel).ThenBy(n=>n.Key)
                .Select(n=>new Sound(n,settings)).ToArray();
            var last=new Sound[maximum];int length=1<<maximum;
            var costs=new int[length];var from=new int[length];var count=new int[length];
            for(int i=1;i<length;i++)count[i]=1+count[i&(i-1)];
            int[,] matrix=new int[maximum,maximum];
            for(int i=0;i<notes.Length;){
                int j=i+1;while(j<notes.Length&&notes[j].Note.Start==notes[i].Note.Start)j++;
                int width=j-i;
                for(int pos=0;pos<width;pos++)for(int k=0;k<maximum;k++)matrix[pos,k]=Cost(last[k],notes[i+pos],releaseTicks);
                const int none=100000000;
                int best=none,choice=0;
                for(int bit=1;bit<length;bit++){
                    int pos=count[bit]-1;if(pos>=width)continue;
                    costs[bit]=none;
                    for(int k=0;k<maximum;k++){
                        int b=1<<k;if((bit&b)==0||matrix[pos,k]==none||costs[bit^b]==none)continue;
                        int score=costs[bit^b]+matrix[pos,k];
                        if(score>=costs[bit])continue;
                        costs[bit]=score;from[bit]=k;
                    }
                    if(pos==width-1&&costs[bit]<best){best=costs[bit];choice=bit;}
                }
                Bin.Require(choice!=0,"The admitted chord exceeds the available SPC voices.");
                for(int k=j-1;k>=i;k--){
                    int to=from[choice];choice^=1<<to;
                    last[to]=notes[k];tracks[to].Add(notes[k].Note);
                }
                i=j;
            }
            return tracks.Where(v=>v.Count>0).DefaultIfEmpty(new List<MusicNote>()).ToArray();
        }
  public static List<MusicNote>[] Pack(List<MusicNote>[] original,MusicSettings settings,int maximum,int releaseTicks){
   var result=Enumerable.Range(0,maximum).Select(i=>new List<MusicNote>()).ToArray();var patches=new int[maximum];for(int i=0;i<patches.Length;i++)patches[i]=-1;
   var admitted=original.SelectMany((notes,voice)=>notes.Select((note,index)=>new{Note=note,Voice=voice,Index=index})).OrderBy(n=>n.Note.Start).ThenBy(n=>n.Voice).ThenBy(n=>n.Index).ToArray();
   foreach(var row in admitted){var note=row.Note;int patch=Patch(settings,note);var free=Enumerable.Range(0,maximum).Where(i=>result[i].Count==0||result[i].Last().End+releaseTicks<=note.Start).ToArray();if(free.Length==0)free=Enumerable.Range(0,maximum).Where(i=>result[i].Count==0||result[i].Last().End<=note.Start).ToArray();Bin.Require(free.Length>0,"Admitted music intervals exceed the native voice budget.");int voice=free.OrderBy(i=>result[i].Count>0&&patches[i]==patch&&result[i].Last().Channel==note.Channel?0:patches[i]==patch?1:result[i].Count==0?2:result[i].Last().Channel==note.Channel?3:4).ThenBy(i=>i).First();result[voice].Add(note);patches[voice]=patch;}
   return result.Where(v=>v.Count>0).DefaultIfEmpty(new List<MusicNote>()).ToArray();
  }
 }
}
