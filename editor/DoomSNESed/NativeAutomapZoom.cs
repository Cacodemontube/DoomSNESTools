using System;
using System.Linq;
using System.Text;
using System.Collections.Generic;
namespace DoomSNESed {
 public static class NativeAutomapZoomCode {
  public const int Hook=0x2df,Size=96;
  public static readonly byte[] Native="3d a2 34 22 11 21 c0 a0 10 3d 81 22 50 0a 04 01 f2 ff 7f 3e a2 34".Split(' ').Select(s=>Convert.ToByte(s,16)).ToArray();
  public static byte[] Bridge(int address){Bin.Require(address>=0x1f0010&&address+Size<=0x200000,"Automap zoom code must fit native bank5f.");var b=Enumerable.Repeat((byte)1,Native.Length).ToArray();byte[] jump={0x22,0xbb,0xf0,(byte)address,(byte)(address>>8),0xab,0x5f,0xb0,0x3d,0x9b,1};Buffer.BlockCopy(jump,0,b,0,jump.Length);b[12]=0x2b;b[13]=0xb1;return b;}
  public static byte[] Build(int address,int maximum){Bridge(address);Bin.Require(maximum>=256&&maximum<=32767,"Native automap maximum scale must be256..32767.");var c=new AutomapSectorPolygonCode.Code(address&65535,address&65535);
   // Preserve the retail increment:16 * highByte(scale). Unsigned comparison
   // also clamps the possible signed overflow above32767 without wrapping.
   c.Emit(0x2b,0xb2,0x3d,0xa2,0x34,0x22,0x11,0x21,0xc0,0xa0,0x10,0x3d,0x81,0x22,0x50);c.Word(1,maximum);c.Emit(0xb2,0x3f,0x61);c.If(12,"store");c.Word(2,maximum);c.Mark("store");c.Emit(0x3e,0xa2,0x34);
   // R1 is dead:the next retail instruction reloads the weapon-cycle mask.
   // R3..R14,ROMBR,RAMBR and all RAM other than AutoMapScale are preserved.
   c.Emit(0x21,0xbb);c.Word(0,0x8000+Hook+12);c.Emit(0xab,0,0xb0,0x3d,0x9b,1);Func<int,int> map;var b=c.FinishCompacted(out map);int n=b.Length;Bin.Require(n<=Size,"Automap zoom helper exceeds its reservation.");Array.Resize(ref b,Size);for(int i=n;i<Size;i++)b[i]=1;return b;
  }
 }
 public sealed class NativeAutomapZoomAllocation {
  public const int Kind=109,Prefix=32,Payload=Prefix+NativeAutomapZoomCode.Size,Size=16+Payload;static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTAMZ01");public int Address,Maximum;
  public static byte[] Data(int address,int maximum){Bin.Require(address>=0x1f0000&&address+Size<=0x200000,"Automap zoom owner must fit native bank5f.");var b=new byte[Payload];Buffer.BlockCopy(Tag,0,b,0,8);Bin.W16(b,8,1);Bin.W16(b,10,maximum);var code=NativeAutomapZoomCode.Build(address+16+Prefix,maximum);Buffer.BlockCopy(code,0,b,Prefix,code.Length);return EngineStorage.Wrap(b,Kind,31);}
  public static NativeAutomapZoomAllocation Read(byte[] rom,int address){Bin.Require(address>=0x1f0000&&address+Size<=Math.Min(rom.Length,0x200000),"Automap zoom owner range differs.");int maximum=Bin.U16(rom,address+26);Bin.Require(Bin.Matches(rom,address,Data(address,maximum))&&Bin.Matches(rom,NativeAutomapZoomCode.Hook,NativeAutomapZoomCode.Bridge(address+16+Prefix)),"Automap zoom ownership,code or hook differs.");return new NativeAutomapZoomAllocation{Address=address,Maximum=maximum};}
  public static NativeAutomapZoomAllocation Find(byte[] rom){if(rom==null||rom.Length<0x200000||RomLayout.SourceBuilt(rom)||Bin.Matches(rom,NativeAutomapZoomCode.Hook,NativeAutomapZoomCode.Native))return null;int p=NativeAutomapZoomCode.Hook;if(rom[p]!=0x22||rom[p+2]!=0xf0||rom[p+5]!=0xab||rom[p+6]!=0x5f)return null;return Read(rom,0x1f0000+Bin.U16(rom,p+3)-16-Prefix);}
  public EngineBlob Blob(){return new EngineBlob{Kind=Kind,RequiredBank=31,InitialAddress=Address,Data=Data(Address,Maximum),Pointers=new[]{NativeAutomapZoomCode.Hook+3}};}
  public static int Rebase(EngineBlob blob,Rom source,byte[] target,int address){int mapped=(address>>16)==31&&address+Size<=0x200000?address:0x1f0000;var data=Data(mapped,Bin.U16(blob.Data,26));Buffer.BlockCopy(data,0,blob.Data,0,data.Length);Buffer.BlockCopy(data,0,target,address,data.Length);var hook=NativeAutomapZoomCode.Bridge(mapped+16+Prefix);int changes=0;for(int i=0;i<hook.Length;i++){if(source.Bytes[NativeAutomapZoomCode.Hook+i]!=hook[i])changes++;target[NativeAutomapZoomCode.Hook+i]=hook[i];}return changes;}
  public static void Apply(Rom rom,byte[] target,List<Section> free){var settings=rom.Project.Engine;var prior=Find(rom.Bytes);if(settings==null||settings.Values==null||!settings.Values.Keys.Any(NativeAutomapZoom.Resolve))return;int[] values=NativeAutomapZoom.GetAll(settings,rom.Bytes);NativeAutomapZoom.Validate(target);
   Action<int,int> word=(p,v)=>{for(int i=0;i<2;i++){byte value=(byte)(v>>(i*8));if(target[p+i]!=value)rom.Budget.EnginePatched++;target[p+i]=value;}};word(NativeAutomapZoom.Initial,values[0]);word(NativeAutomapZoom.Minimum,values[1]);if(prior==null&&values[2]==32767)return;
   Func<Section,bool> fits=s=>s.Start>=0x1f0000&&s.Start+s.Size<=0x200000&&s.Size>=Size;if(prior==null&&!free.Any(fits))Bin.Require(EngineBankReservation.TryPack(rom,target,free,new[]{Size},new[]{31})||EngineBankReservation.TryPackWorld(rom,target,free,new[]{Size},new[]{31}),"Automap zoom ceiling needs "+Size+" bytes in native bank5f. "+rom.Budget.EnginePackingError);EngineStorage.Allocate(rom,target,free,Bin.Slice(Data(0x1f0000,values[2]),16,Payload),Kind,31,NativeAutomapZoomCode.Hook+3);
  }
 }
 public static class NativeAutomapZoom {
  public const int Initial=0x1fa408,Minimum=0x30b;public static readonly string[] Keys={"automap.zoom.start","automap.zoom.minimum","automap.zoom.maximum"};
  public static bool Resolve(string key){return Array.IndexOf(Keys,key)>=0;}
  public static void Validate(byte[] b){EnvironmentEngine.VerifyClock(b);Bin.Require(!RomLayout.SourceBuilt(b)&&Bin.Matches(b,Initial+2,new byte[]{0x8f,0x68,0,0x70,0x6b})&&b[Initial-1]==0xa9,"Native automap initial scale differs.");byte[] decrease="3d a2 34 22 11 21 c0 a0 10 3d 81 22 60 f1 00 03 b2 61 06 03 01 21 12 3e a2 34".Split(' ').Select(s=>Convert.ToByte(s,16)).ToArray();for(int i=0;i<decrease.Length;i++)if(i!=14&&i!=15)Bin.Require(b[0x2fd+i]==decrease[i],"Native automap decrease path differs.");var owner=NativeAutomapZoomAllocation.Find(b);Bin.Require(owner!=null||Bin.Matches(b,NativeAutomapZoomCode.Hook,NativeAutomapZoomCode.Native),"Unknown automap enlargement code.");Check(new[]{Bin.U16(b,Initial),Bin.U16(b,Minimum),owner==null?32767:owner.Maximum});}
  static void Check(int[] values){Bin.Require(values.Length==3&&values.All(v=>v>=256&&v<=32767)&&values[1]<=values[0]&&values[0]<=values[2],"Choose an automap zoom from3.125% to399.988%,with minimum <= starting zoom <= maximum.");}
  public static int[] GetAll(EngineSettings settings,byte[] b){Validate(b);var owner=NativeAutomapZoomAllocation.Find(b);var values=new[]{Bin.U16(b,Initial),Bin.U16(b,Minimum),owner==null?32767:owner.Maximum};for(int f=0;f<3;f++){int change;if(settings!=null&&settings.Values!=null&&settings.Values.TryGetValue(Keys[f],out change))values[f]=change;}Check(values);return values;}
  public static decimal Percent(EngineSettings settings,byte[] b,int field){return decimal.Round(GetAll(settings,b)[field]*100m/8192m,3);}
  public static void SetPercent(EngineSettings settings,byte[] b,int field,decimal percent){Set(settings,b,field,(int)decimal.Round(percent*8192m/100m,0,MidpointRounding.AwayFromZero));}
  public static void Set(EngineSettings settings,byte[] b,int field,int value){Bin.Require(field>=0&&field<3&&value>=256&&value<=32767,"Choose native zoom3.125%..399.988%.");var original=GetAll(new EngineSettings(),b);var values=GetAll(settings,b);values[field]=value;if(field==1){values[2]=Math.Max(values[2],value);values[0]=Math.Max(values[0],value);}if(field==2){values[1]=Math.Min(values[1],value);values[0]=Math.Min(values[0],value);}Check(values);if(settings.Values==null)settings.Values=new Dictionary<string,int>();for(int f=0;f<3;f++)if(values[f]==original[f])settings.Values.Remove(Keys[f]);else settings.Values[Keys[f]]=values[f];}
 }
}
