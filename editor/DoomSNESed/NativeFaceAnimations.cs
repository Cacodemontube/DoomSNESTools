using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
namespace DoomSNESed {
 // rlstatus.a fixed native lists, with frame placement verified against the
 // four DMA strips in rlirq.a. No PC face indices or replacement art required.
 public static class NativeFaceAnimations {
  public const string Prefix="face.animation.";
  public static readonly int[] Starts=Enumerable.Range(0,16).Select(i=>0x68b8+3*i).Concat(Enumerable.Range(0,6).Select(i=>0x68e8+33*i)).Concat(new[]{0x69ae}).ToArray();
  public static readonly string[] Names=new[]{"Invulnerable"}.Concat(Enumerable.Range(0,5).Select(i=>"Pain — health variant "+(i+1))).Concat(Enumerable.Range(0,5).Select(i=>"New weapon grin — health variant "+(i+1))).Concat(Enumerable.Range(0,5).Select(i=>"Ouch — health variant "+(i+1))).Concat(Enumerable.Range(0,6).Select(i=>"Idle — native health band "+(i+1))).Concat(new[]{"Dead"}).ToArray();
  public static int Count(int list){Bin.Require(list>=0&&list<Starts.Length,"Choose a native face animation.");return list>=16&&list<22?16:1;}
  public static void Validate(byte[] bytes){
   Bin.Require(bytes!=null&&bytes.Length>=0x200000&&!RomLayout.SourceBuilt(bytes),"Status-face animations require a supported retail-layout ROM.");
   for(int list=0;list<Starts.Length;list++){int count=Count(list),p=Starts[list];Bin.Require(bytes[p+count*2]==255,"Native face list terminator differs.");for(int frame=0;frame<count;frame++)Bin.Require(bytes[p+frame*2]<=62&&(bytes[p+frame*2]&1)==0&&bytes[p+frame*2+1]>0,"Native face list has an invalid image or duration.");}
  }
  static string Key(int list,int frame,bool hold){Count(list);Bin.Require(frame>=0&&frame<Count(list),"Face step exceeds its native list capacity.");return Prefix+list+"."+frame+"."+(hold?"ticks":"frame");}
  static bool Decode(string key,out int list,out int frame,out bool hold){list=frame=-1;hold=false;if(key==null||!key.StartsWith(Prefix,StringComparison.Ordinal))return false;string[] parts=key.Substring(Prefix.Length).Split('.');if(parts.Length!=3||!Int32.TryParse(parts[0],out list)||!Int32.TryParse(parts[1],out frame)||list<0||list>=Starts.Length||frame<0||frame>=Count(list)||(parts[2]!="ticks"&&parts[2]!="frame"))return false;hold=parts[2]=="ticks";return key==Key(list,frame,hold);}
  public static bool Resolve(string key){int list,frame;bool hold;return Decode(key,out list,out frame,out hold);}
  static int Checked(bool hold,int value){Bin.Require(value>=(hold?1:0)&&value<=(hold?255:31),hold?"Face hold must be 1..255 native ticks.":"Select a SNES face image from 0..31.");return value;}
  public static int Get(EngineSettings settings,byte[] bytes,int list,int frame,bool hold){Validate(bytes);string key=Key(list,frame,hold);int value;if(settings!=null&&settings.Values!=null&&settings.Values.TryGetValue(key,out value))return Checked(hold,value);if(hold&&list<16&&settings!=null)return NativeFeedbackTiming.Get(settings,bytes,list+2);return hold?bytes[Starts[list]+2*frame+1]:bytes[Starts[list]+2*frame]/2;}
  public static void Set(EngineSettings settings,byte[] bytes,int list,int frame,bool hold,int value){Validate(bytes);string key=Key(list,frame,hold);Checked(hold,value);int original=hold?bytes[Starts[list]+2*frame+1]:bytes[Starts[list]+2*frame]/2;if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(hold&&list<16)settings.Values.Remove(NativeFeedbackTiming.Prefix+(list+2));if(value==original&&!(hold&&list>=1&&list<=15&&value==10&&NativeFaceControllerAllocation.Get(settings,bytes)))settings.Values.Remove(key);else settings.Values[key]=value;}
  public static void Swap(EngineSettings settings,byte[] bytes,int list,int first,int second){int a=Get(settings,bytes,list,first,false),b=Get(settings,bytes,list,first,true),c=Get(settings,bytes,list,second,false),d=Get(settings,bytes,list,second,true);Set(settings,bytes,list,first,false,c);Set(settings,bytes,list,first,true,d);Set(settings,bytes,list,second,false,a);Set(settings,bytes,list,second,true,b);}
  public static void Apply(Rom rom,byte[] target){var settings=rom.Project.Engine;if(settings==null||settings.Values==null||!settings.Values.Keys.Any(Resolve))return;Validate(rom.Bytes);Validate(target);foreach(var item in settings.Values.Where(v=>Resolve(v.Key))){int list,frame;bool hold;Decode(item.Key,out list,out frame,out hold);int value=Checked(hold,item.Value),p=Starts[list]+2*frame+(hold?1:0);byte next=(byte)(hold?value:value*2);if(target[p]!=next)rom.Budget.EnginePatched++;target[p]=next;}}
  public static string FaceName(int face){Bin.Require(face>=0&&face<32,"Unknown face image.");return face==0?"Dead":face==1?"Invulnerable":face<7?"Grin "+(face-1):face<12?"Pain "+(face-6):face<17?"Ouch "+(face-11):"Idle "+((face-17)/3+1)+" / "+((face-17)%3+1);}
  public static Bitmap Image(Rom rom,int face,GraphicReplacement replacement=null){FaceName(face);var asset=HudAssets.All(rom).Single(a=>a.Screen==9);byte[] pixels=replacement==null?HudAssets.Pixels(HudAssets.Data(rom.Bytes,9),asset.Width,asset.Height):replacement.Pixels;Bin.Require(pixels!=null&&pixels.Length==192*128,"Status-face atlas requires 192 x 128 pixels.");var image=new Bitmap(24,32);for(int y=0;y<32;y++)for(int x=0;x<24;x++){int colour=pixels[((face/8)*32+y)*192+(face%8)*24+x];image.SetPixel(x,y,colour==0?Color.Transparent:AssetPreview.Palette(rom,128+colour));}return image;}
 }
}
