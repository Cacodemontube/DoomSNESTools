using System;
using System.IO;
namespace DoomSNESed {
    // Read-only preview pages share one parsed base ROM. Staged edits remain in
    // EngineSettings and GraphicReplacement, never in this source snapshot.
    public sealed class EngineRomCache {
        Rom current;string path,resources;long length;DateTime written,created;
        public void Clear(){current=null;path=null;resources=null;}
        // Transfer an already parsed source from background metadata loading to
        // the UI thread. Never overwrite a newer manual load. Get still verifies
        // the file identity on every use. Builds open their own mutable Rom.
        internal void AdoptIfEmpty(EngineRomCache ready){
            if(current!=null||ready.current==null)return;
            current=ready.current;path=ready.path;resources=ready.resources;
            length=ready.length;written=ready.written;created=ready.created;
        }
        public Rom Get(string source,string resourceDirectory){
            string full=Path.GetFullPath(source),data=Path.GetFullPath(resourceDirectory);
            var info=new FileInfo(full);Bin.Require(info.Exists,"Choose an existing base ROM first.");
            if(current!=null&&string.Equals(path,full,StringComparison.OrdinalIgnoreCase)&&string.Equals(resources,data,StringComparison.OrdinalIgnoreCase)&&length==info.Length&&written==info.LastWriteTimeUtc&&created==info.CreationTimeUtc)return current;
            Clear();long size=info.Length;DateTime stamp=info.LastWriteTimeUtc,birth=info.CreationTimeUtc;
            var loaded=new Rom(full,data);info.Refresh();
            Bin.Require(info.Exists&&size==info.Length&&stamp==info.LastWriteTimeUtc&&birth==info.CreationTimeUtc,"The base ROM changed while loading. Load its properties again.");
            current=loaded;path=full;resources=data;length=size;written=stamp;created=birth;return loaded;
        }
    }
}
