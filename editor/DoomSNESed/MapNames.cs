using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
namespace DoomSNESed {
    public static partial class MapNames {
        public const int TextId=7,Address=0x1f37b8,Capacity=292,MaxLength=27;
        public static string Slot(int slot){return "E"+(slot/9+1)+"M"+(slot%9+1);}
        public static int SourceSlot(string marker){return marker!=null&&marker.Length==4&&marker[0]=='E'&&marker[2]=='M'&&marker[1]>='1'&&marker[1]<='3'&&marker[3]>='1'&&marker[3]<='9'?(marker[1]-'1')*9+marker[3]-'1':-1;}
        public static bool SourceMarker(string marker){return marker!=null&&marker.Length==4&&marker[0]=='E'&&marker[2]=='M'&&marker[1]>='1'&&marker[1]<='9'&&marker[3]>='1'&&marker[3]<='9';}
        public static void ValidateName(string name){Bin.Require(name!=null&&name.Length<=MaxLength,"Each automap name allows up to 27 characters in the native automap display.");Bin.Require(name.All(c=>c>=32&&c<='Z'),"Automap names use uppercase A-Z, numbers and punctuation from space through Z. The native font has no lowercase glyphs.");}
        public static Dictionary<string,string> OverrideSnapshot(Dictionary<string,string> source){if(source==null)return null;var result=new Dictionary<string,string>(StringComparer.Ordinal);foreach(var pair in source){Bin.Require(SourceMarker(pair.Key),"Invalid source map-name marker: "+pair.Key);ValidateName(pair.Value);result.Add(pair.Key,pair.Value);}return result;}
        public static string[] Read(byte[] rom){
            Bin.Require(!RomLayout.SourceBuilt(rom),"Map-name editing for this relocated source engine is not mapped yet.");
            var block=Linked(rom);
            var names=new List<string>();int p=block==null?Address:block.Start+Header;
            int end=block==null?Address+Capacity:block.Start+block.Size;
            for(int slot=0;slot<27;slot++){int start=p;while(p<end&&rom[p]!=0){Bin.Require(rom[p]>=32&&rom[p]<=126,"Invalid native map-name character.");p++;}Bin.Require(p<end,"Native map-name table is not terminated.");names.Add(Encoding.ASCII.GetString(rom,start,p-start));p++;}
            return names.ToArray();
        }
        public static byte[] Encode(IEnumerable<string> names){return EncodeTable(names,Capacity);}
        internal static byte[] EncodeTable(IEnumerable<string> names,int limit){
            string[] values=names.ToArray();Bin.Require(values.Length==27,"Map names must retain all 27 native slots.");
            var bytes=new List<byte>();foreach(string name in values){ValidateName(name);bytes.AddRange(Encoding.ASCII.GetBytes(name));bytes.Add(0);}
            Bin.Require(bytes.Count<=limit,"Map names need "+bytes.Count+" bytes. The table holds "+limit+". Shorten other names or clear unused slots to free text space.");return bytes.ToArray();
        }
        public static TextReplacement Replacement(IEnumerable<string> names){string[] values=names.ToArray();Encode(values);return new TextReplacement{Id=TextId,Lines=values.Select((name,i)=>new CreditLine{Record=i,Text=name}).ToList()};}
        public static string[] Values(TextReplacement replacement){Bin.Require(replacement!=null&&replacement.Lines!=null&&replacement.Lines.Count==27&&replacement.Lines.Select(l=>l.Record).OrderBy(i=>i).SequenceEqual(Enumerable.Range(0,27)),"Invalid map-name slot list.");return replacement.Lines.OrderBy(l=>l.Record).Select(l=>l.Text).ToArray();}
        public static Bitmap Preview(Rom rom,int slot,string name,List<GraphicReplacement> graphics){
            Bin.Require(slot>=0&&slot<27&&name!=null&&name.Length<=MaxLength&&name.All(c=>c>=32&&c<='Z'),"Choose an automap name of up to27 native uppercase characters.");
            var staged=graphics==null?null:graphics.FirstOrDefault(g=>g.Screen==PickupFont.Screen);byte[] font=staged==null?PickupFont.Pixels(rom.Bytes):staged.Pixels;Bin.Require(font!=null&&font.Length==4096,"Invalid native message font preview.");
            var image=new Bitmap(27*8,8);using(var g=Graphics.FromImage(image))g.Clear(Color.Black);string text=name;
            for(int c=0;c<text.Length;c++){int glyph=text[c]-33;if(glyph<0)continue;for(int y=0;y<8;y++)for(int x=0;x<8;x++){int color=font[(glyph/16*8+y)*128+glyph%16*8+x];if(color!=0)image.SetPixel(c*8+x,y,AssetPreview.Palette(rom,color));}}
            return image;
        }
        public static void Apply(Rom rom,byte[] target,TextReplacement replacement,List<Section> free=null){
            if(rom.Project.Placement!=null){ApplyCampaign(rom,target,replacement,free);return;}
            Read(rom.Bytes);int limit=Linked(rom.Bytes)!=null?LongCapacity:Capacity;string[] names=Values(replacement);byte[] bytes=EncodeTable(names,limit);var overrides=OverrideSnapshot(replacement.MapNameOverrides);Bin.Require(overrides==null||overrides.Count==0||rom.Project.CampaignSlots!=null,"Source-name overrides require a PWAD campaign; edit native names for a ROM-only build.");
            if(rom.Project.CampaignSlots!=null){var entered=(string[])names.Clone();if(replacement.ClearUnusedMapNames)names=Enumerable.Repeat("",27).ToArray();foreach(var map in rom.Project.Maps.Where(m=>rom.Project.CampaignSlots.Contains(m.Slot))){string chosen;if(overrides!=null&&map.SourceMarker!=null&&overrides.TryGetValue(map.SourceMarker,out chosen)){names[map.Slot]=chosen;continue;}int source=SourceSlot(map.SourceMarker);Bin.Require(!replacement.ClearUnusedMapNames||source>=0||string.IsNullOrEmpty(map.SourceMarker),"Clear unchecked names cannot map source level "+map.SourceMarker+" without a source-name override. Keep names unchanged or edit the converted ROM's native names.");names[map.Slot]=entered[source>=0?source:map.Slot];}names[0]=names[rom.Project.CampaignSlots[0]];bytes=EncodeTable(names,limit);}
            StoreTable(rom,target,bytes,free);
        }
        static void Write(Rom rom,byte[] target,byte[] bytes){
            int changed=0;
            for(int i=0;i<Capacity;i++){byte value=i<bytes.Length?bytes[i]:(byte)0;if(target[Address+i]!=value)changed++;target[Address+i]=value;}
            rom.Budget.EnginePatched+=changed;
        }
    }
}
