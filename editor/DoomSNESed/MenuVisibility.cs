using System;using System.Collections.Generic;using System.ComponentModel;using System.Linq;
namespace DoomSNESed {
 // rlmenus.a: retain native handlers and artwork; omit records and mask their
 // scanline bands in the native HDMA main-screen table.
 public static class MenuVisibility {
  public const string Key="screens.menu.hiddenItems";
  public const int Table=0x1fa910,Init=0x1fa7b6,Size=256,Hdma=68;
  static readonly byte[] InitBytes={0xa0,32,0,0x20,0x62,0xa7,0xa0,40,0,0x4c,0x62,0xa7};
  static readonly byte[] Records={0xc1,0xa7,0,0,0,0,64,56,0xc9,0xa7,0,0,0,0,64,74,0x54,0xa7,0x34,7,0xb0,0,64,93,0x54,0xa7,0x32,7,0xf2,0,64,109,64,0,0xd5,0xa7,0,0};
  static readonly int[] Bands={55,92,108};
  public static void Canonical(byte[] table){Bin.Require(table.Length==52&&table.Take(9).SequenceEqual(new byte[]{0xbf,0xd1,0x5f,0x2b,0xd2,0x5f,0x38,0xda,0x5f})&&table[13]==4&&Bin.Matches(table,9,new byte[]{0xb5,0xa7,0x47,0xa6})&&table.Skip(14).SequenceEqual(Records)&&GraphicsAssets.Address(table,6)==0x1fda38,"Unsupported native main-menu records.");}
  public static int[] Retained(int mask){Bin.Require(mask>=0&&mask<=7,"Invalid menu visibility mask.");return Enumerable.Range(0,4).Where(i=>i==1||(mask&(1<<(i==0?0:i-1)))==0).ToArray();}
  public static byte[] DisplayTable(int mask){Retained(mask);var states=Enumerable.Repeat((byte)0x13,168).ToArray();for(int i=127;i<167;i++)states[i]=0x11;for(int bit=0;bit<3;bit++)if((mask&(1<<bit))!=0)for(int y=Bands[bit];y<Bands[bit]+16;y++)states[y]=0x11;var result=new byte[128];int p=0;for(int y=0;y<states.Length;){int end=y+1;while(end<states.Length&&states[end]==states[y]&&end-y<127)end++;result[p++]=(byte)(end-y);result[p++]=states[y];y=end;}Bin.Require(p<result.Length,"Menu HDMA table overflow.");return result;}
  public static byte[] Initializer(int mask){int[] items=Retained(mask);var code=new List<byte>();foreach(int item in new[]{2,3}){int index=Array.IndexOf(items,item);if(index<0)continue;code.AddRange(new byte[]{0xa0,(byte)(16+index*8),0,0x20,0x62,0xa7});}if(code.Count==12)code[9]=0x4c;else code.Add(0x60);while(code.Count<12)code.Add(0xea);return code.ToArray();}
  public static byte[] ItemTable(byte[] original,int mask,int payload){Canonical(original);var table=new byte[52];Buffer.BlockCopy(original,0,table,0,14);int[] items=Retained(mask);table[13]=(byte)items.Length;int p=14;foreach(int item in items){Buffer.BlockCopy(original,14+item*8,table,p,8);p+=8;}Buffer.BlockCopy(original,46,table,p,6);Bin.W16(table,6,payload+Hdma);table[8]=0x5f;return table;}
  public static byte[] Build(byte[] original,int mask){Canonical(original);var data=new byte[Size];Buffer.BlockCopy(original,0,data,0,52);Buffer.BlockCopy(InitBytes,0,data,52,12);data[64]=(byte)mask;data[65]=1;Buffer.BlockCopy(DisplayTable(mask),0,data,Hdma,128);return data;}
  public static int ReadPayload(byte[] bytes,int payload){Bin.Require(payload>=0x1f0010&&payload+Size<=0x200000,"Menu block outside native CPU bank.");var original=Bin.Slice(bytes,payload,52);Canonical(original);byte[] expected=Build(original,bytes[payload+64]);Bin.Require(Bin.Matches(bytes,payload,expected),"Invalid menu block metadata/display table.");return bytes[payload+64];}
  public static bool Live(byte[] bytes,int payload){int mask=ReadPayload(bytes,payload);return Bin.Matches(bytes,Table,ItemTable(Bin.Slice(bytes,payload,52),mask,payload))&&Bin.Matches(bytes,Init,Initializer(mask));}
  static byte[] Original(byte[] bytes,out int mask){Bin.Require(!RomLayout.SourceBuilt(bytes),"Menu mappings for relocated source engines are not verified.");int pointer=GraphicsAssets.Address(bytes,Table+6);if(pointer==0x1fda38){byte[] original=Bin.Slice(bytes,Table,52);Canonical(original);Bin.Require(Bin.Matches(bytes,Init,InitBytes),"Unsupported main-menu initialization.");mask=0;return original;}int payload=pointer-Hdma;Bin.Require(payload>=0x1f0010&&payload+Size<=bytes.Length,"Invalid menu allocation pointer.");int header=payload-16;Bin.Require(Bin.Matches(bytes,header,System.Text.Encoding.ASCII.GetBytes("DSTENG01"))&&Bin.U16(bytes,header+8)==EngineStorage.MenuKind&&Bin.U16(bytes,header+10)==Size&&Bin.U16(bytes,header+12)==31&&Bin.U16(bytes,header+14)==1&&Live(bytes,payload),"Unrecognized modified main menu.");mask=ReadPayload(bytes,payload);return Bin.Slice(bytes,payload,52);}
  public static int Get(EngineSettings s,byte[] bytes){int mask;Original(bytes,out mask);int value;return s.Values!=null&&s.Values.TryGetValue(Key,out value)?value:mask;}
  public static void Set(EngineSettings s,byte[] bytes,int mask){Retained(mask);int baseline;Original(bytes,out baseline);if(s.Values==null)s.Values=new Dictionary<string,int>();if(mask==baseline)s.Values.Remove(Key);else s.Values[Key]=mask;}
  public static void Apply(Rom rom,byte[] target,List<Section> free){int mask;if(!rom.Project.Engine.Values.TryGetValue(Key,out mask)){int requested;if(!rom.Project.Engine.Values.TryGetValue(TitleMenuSettings.Key,out requested)||requested==0||GraphicsAssets.Address(rom.Bytes,Table+6)!=0x1fda38)return;Bin.Require(requested==1,"Invalid title-menu setting.");mask=Get(rom.Project.Engine,rom.Bytes);}Retained(mask);int prior;byte[] original=Original(rom.Bytes,out prior);EngineStorage.Allocate(rom,target,free,Build(original,mask),EngineStorage.MenuKind,31,Table+6);}
 }
 public sealed class MenuProperties {
  readonly EngineSettings settings;readonly byte[] bytes;readonly bool musicBaseline;readonly int tintBaseline;public MenuProperties(EngineSettings s,byte[] b){settings=s;bytes=b;MenuVisibility.Get(s,b);musicBaseline=PauseMusic.Original(b);tintBaseline=PauseTint.Read(b);}
  int TintValue{get{int value;return settings.Values!=null&&settings.Values.TryGetValue(PauseTint.Key,out value)?value:tintBaseline;}}
  [Category("Pause appearance"),DisplayName("Enable background tint"),RefreshProperties(RefreshProperties.All),Description("Apply the menu's additive background tint. Disable to leave the underlying game without the white wash. Gray colors use existing ROM bytes; custom RGB colors add a 48-byte native helper.")]
  public bool TintEnabled{get{return TintValue!=0;}set{PauseTint.Set(settings,bytes,value?(TintValue==0?PauseTint.Native:TintValue):0);}}
  [Category("Pause appearance"),DisplayName("Background tint color"),RefreshProperties(RefreshProperties.All),Description("SNES fixed-color addition, with 5 bits per RGB component. Black removes the tint; the native shade adds 8/31 to each component. This changes the game image behind the menu, not the menu lettering. The tint is cleared normally when the menu closes.")]
  public System.Drawing.Color TintColor{get{int value=TintValue;return System.Drawing.Color.FromArgb(((value&31)*255+15)/31,(((value>>5)&31)*255+15)/31,(((value>>10)&31)*255+15)/31);}set{int packed=((value.R*31+127)/255)|(((value.G*31+127)/255)<<5)|(((value.B*31+127)/255)<<10);PauseTint.Set(settings,bytes,packed);}}
  [Category("Pause music"),DisplayName("Keep music playing while paused"),Description("Continue the current song without restarting when the menu closes. The Music on/off menu command immediately stops or starts it while paused. Adds a 112-byte CPU helper counted in ROM space.")]
  public bool ContinueMusic {get{int value;return settings.Values!=null&&settings.Values.TryGetValue(PauseMusic.Key,out value)?value!=0:musicBaseline;}set{if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(value==musicBaseline)settings.Values.Remove(PauseMusic.Key);else settings.Values[PauseMusic.Key]=value?1:0;}}
  bool Get(int bit){return (MenuVisibility.Get(settings,bytes)&bit)==0;}void Set(int bit,bool value){int mask=MenuVisibility.Get(settings,bytes);MenuVisibility.Set(settings,bytes,value?mask&~bit:mask|bit);}
  [Category("Pause menu entries"),DisplayName("Restart level"),Description("Show the native Restart Level command. New Game remains available.")]
  public bool Restart {get{return Get(1);}set{Set(1,value);}}
  [Category("Pause menu entries"),DisplayName("Music on/off"),Description("Show the player's music toggle. Hiding this entry keeps the current music setting.")]
  public bool Music {get{return Get(2);}set{Set(2,value);}}
  [Category("Pause menu entries"),DisplayName("Sounds on/off"),Description("Show the player's sound-effects toggle. Hiding this entry keeps the current sound setting.")]
  public bool Sounds {get{return Get(4);}set{Set(4,value);}}
 }
}


