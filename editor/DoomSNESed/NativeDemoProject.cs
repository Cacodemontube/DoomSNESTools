using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // The first recording keeps its existing Data and Name JSON keys so
    // earlier single-recording projects have the same meaning on load.
    public class NativeDemoEntry {
        public string Name;
        public byte[] Data;
        public int Slot=-1;               // Legacy recording follows New Game.
        public string Marker;            // Stable PWAD name before Best Fit runs.

        public NativeDemoRecording Read(){
            return NativeDemoRecording.Read(Data,string.IsNullOrWhiteSpace(Name)?"Demo recording":Name);
        }
        public NativeDemoEntry Copy(){
            return new NativeDemoEntry{Slot=Slot,Marker=Marker,Name=Name,Data=Data==null?null:(byte[])Data.Clone()};
        }
    }

    public sealed class NativeDemoProject:NativeDemoEntry {
        public const int Limit=32;
        public bool Enabled;
        public bool Shuffle=true;
        // An explicit deletion must override the embedded ROM on a later save.
        public bool Removed;
        public List<NativeDemoEntry> Additional=new List<NativeDemoEntry>();

        public NativeDemoProject Clone(){
            var copy=new NativeDemoProject{Enabled=Enabled,Shuffle=Shuffle,Removed=Removed};
            copy.First(this);
            if(Additional!=null){
                Bin.Require(Additional.Count<Limit,"The title can cycle at most 32 demos.");
                foreach(var entry in Additional){
                    Bin.Require(entry!=null,"Missing demo entry.");
                    copy.Additional.Add(entry.Copy());
                }
            }
            return copy;
        }
        void First(NativeDemoEntry first){
            var value=first.Copy();
            Slot=value.Slot;Marker=value.Marker;Name=value.Name;Data=value.Data;
        }
        public List<NativeDemoEntry> Entries(){
            var entries=new List<NativeDemoEntry>();
            if(Data!=null)entries.Add(this);
            if(Additional!=null&&Additional.Count!=0){
                Bin.Require(Data!=null,"Demo list is missing its first recording.");
                entries.AddRange(Additional);
            }
            return entries;
        }
        public static NativeDemoProject From(IEnumerable<NativeDemoEntry> source,bool enabled,bool shuffle){
            var items=source.ToList();
            var value=new NativeDemoProject{Enabled=enabled&&items.Count!=0,Shuffle=shuffle,Removed=items.Count==0};
            if(items.Count!=0){
                value.First(items[0]);
                value.Additional=items.Skip(1).Select(a=>a.Copy()).ToList();
            }
            value.Validate();
            return value;
        }
        public bool UsesPlaylist(){
            return Slot!=-1||!string.IsNullOrEmpty(Marker)||(Additional!=null&&Additional.Count!=0);
        }
        internal void Validate(){
            var entries=Entries();
            Bin.Require(entries.Count<=Limit,"The title can cycle at most 32 demos.");
            Bin.Require(!Removed||entries.Count==0&&!Enabled,"A removed demo list must be empty and disabled.");
            Bin.Require(!Enabled||entries.Count!=0,"Record or import a demo before enabling playback.");
            foreach(var entry in entries){
                Bin.Require(entry!=null&&entry.Slot>=-1&&entry.Slot<27,"Invalid demo level. Choose a level in the campaign.");
                entry.Read();
            }
        }
        internal bool SamePlayback(NativeDemoProject other){
            if(other==null||other.Enabled!=Enabled||other.UsesPlaylist()!=UsesPlaylist())return false;
            var a=Entries();var b=other.Entries();
            return a.Count==b.Count&&(!UsesPlaylist()||other.Shuffle==Shuffle)
                &&a.Select((t,i)=>t.Slot==b[i].Slot&&t.Data.SequenceEqual(b[i].Data)).All(v=>v);
        }
        public static NativeDemoProject Import(byte[] rom){
            var owner=NativeDemoAllocation.Find(rom);
            if(owner!=null)return owner.Project.Clone();
            var pending=EngineStorage.Owned(rom).SingleOrDefault(b=>b.Kind==NativeDemoReservation.Kind);
            return pending==null?null:NativeDemoReservation.Project(rom,pending.InitialAddress);
        }
    }
}