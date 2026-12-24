using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace DoomSNESed {
    public static partial class MapNames {
        // Boom extended strings are optional. Read only the map title keys
        // from the strings section, never treat patch contents as commands.
        internal static Dictionary<string,string> WadTitles(WadFile wad){
            var titles=new Dictionary<string,string>(StringComparer.Ordinal);
            foreach(var lump in wad.Lumps.Where(l=>l.Name=="DEHACKED"&&l.Data.Length<=4*1024*1024)){
                bool strings=false;
                foreach(string raw in Encoding.GetEncoding(1252).GetString(lump.Data).Split('\r','\n')){
                    string row=raw.Trim();
                    if(row.StartsWith("[")){strings=row.Equals("[STRINGS]",StringComparison.OrdinalIgnoreCase);continue;}
                    if(!strings||row.Length>1024)continue;
                    var match=Regex.Match(row,@"^HUSTR_(E[1-9]M[1-9])\s*=\s*(.+)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
                    if(!match.Success)continue;
                    string marker=match.Groups[1].Value.ToUpperInvariant();
                    if(!wad.Levels.Contains(marker))continue;
                    string value=match.Groups[2].Value.Trim().Trim('"').ToUpperInvariant();
                    value=Regex.Replace(value,"^"+marker+@"\s*[:\-]\s*","");
                    var text=new StringBuilder();
                    foreach(char ch in value.Normalize(NormalizationForm.FormD)){
                        if(char.GetUnicodeCategory(ch)==System.Globalization.UnicodeCategory.NonSpacingMark)continue;
                        if(ch=='\u2019'||ch=='\u2018')text.Append('\'');
                        else if(ch=='\u2014'||ch=='\u2013')text.Append('-');
                        else text.Append(ch>=32&&ch<='Z'?ch:' ');
                    }
                    value=Regex.Replace(text.ToString(),@"\s+"," ").Trim();
                    if(value.Length>MaxLength)value=value.Substring(0,MaxLength).TrimEnd();
                    if(value.Length>0)titles[marker]=value;
                }
            }
            return titles;
        }
        internal static string DefaultTitle(string marker,string[] original,Dictionary<string,string> titles){
            string value;
            if(marker!=null&&titles!=null&&titles.TryGetValue(marker,out value))return value;
            int source=SourceSlot(marker);
            if(source<0)return marker;
            value=original[source];
            if(value.Length==1&&value[0]==XbandListCode.Placeholder(source)){
                switch(source){
                    case 5:return "CENTRAL PROCESSING";
                    case 10:return "CONTAINMENT AREA";
                    case 13:return "COMMAND CENTER";
                    case 15:return "SPAWNING VATS";
                    case 22:return "UNHOLY CATHEDRAL";
                }
            }
            return value;
        }
        internal static string[] CampaignNames(string[] original,TextReplacement edit,string[] sources,int[] slots,
                Dictionary<string,string> titles,out string note){
            note="";
            var entered=edit==null?original:Values(edit);
            var custom=edit==null?null:OverrideSnapshot(edit.MapNameOverrides);
            string[] names=edit!=null&&edit.ClearUnusedMapNames?Enumerable.Repeat("",27).ToArray():(string[])entered.Clone();
            var inherited=new List<int>();
            for(int i=0;i<slots.Length;i++){
                string marker=sources[i];int source=SourceSlot(marker),slot=slots[i];
                string name;
                if(custom!=null&&marker!=null&&custom.TryGetValue(marker,out name))names[slot]=name;
                else if(source>=0&&entered[source]!=original[source])names[slot]=entered[source];
                else if(string.IsNullOrEmpty(marker))names[slot]=entered[slot];
                else{
                    names[slot]=DefaultTitle(marker,original,titles);
                    inherited.Add(slot);
                }
            }
            names[0]=names[slots[0]];
            // Keep the 27 zero terminators. Only unused, untouched base names
            // and then automatically supplied titles can yield to user edits.
            int bytes=names.Sum(n=>1+n.Length);
            if(bytes>Capacity){
                for(int slot=26;slot>=1&&bytes>Capacity;slot--){
                    if(slots.Contains(slot)||entered[slot]!=original[slot])continue;
                    bytes-=names[slot].Length;names[slot]="";
                }
                note="Kept active names within 292 bytes by clearing unused stock names.";
            }
            bool extend=titles!=null&&titles.Count>0;
            if(bytes>Capacity&&extend)note="Full PWAD names use "+(Header+bytes)+" bytes of additional ROM storage.";
            if(bytes>Capacity&&!extend&&inherited.Count>0){
                // A set of stock titles can outgrow the original table when
                // the five formerly disabled levels are given real names.
                extend=slots.Any(s=>inherited.Contains(s)&&XbandListCode.Placeholder(s)!=0);
                if(extend)note="Full map names use "+(Header+bytes)+" bytes of additional ROM storage.";
            }
            EncodeTable(names,extend?LongCapacity:Capacity);
            return names;
        }
        internal static void ApplyCampaign(Rom rom,byte[] target,TextReplacement edit,List<Section> free){
            var project=rom.Project;
            var maps=CampaignStorage.Playable(project).ToArray();
            string note;
            string[] names=CampaignNames(Read(rom.Bytes),edit,maps.Select(m=>m.SourceMarker).ToArray(),
                project.CampaignSlots,project.Placement.Titles,out note);
            rom.Budget.MapReport="MAPS   /   AUTOMAP AND XBAND\r\n"+
                string.Join("\r\n",maps.Select(m=>Slot(m.Slot)+"  <-  "+m.SourceMarker+"    "+names[m.Slot]))+
                "\r\n"+(note.Length==0?"":note+"\r\n");
            StoreTable(rom,target,EncodeTable(names,LongCapacity),free);
        }
    }
}
