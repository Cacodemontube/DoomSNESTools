using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Native sector-fill hook after automap clear/orientation
 // setup and before lines/arrows/text. Workspace is recorded for safe reimport.
 public static class AutomapSectorHookCode {
  public const int Hook=0x6aa3,Driver=512,Table=256,Metadata=384,Size=Driver+AutomapSectorDriverCode.Size;
  public static readonly byte[] Native={0x3d,0xa9,0x42,0x3d,0xad,0x43,0xfa,0x74,0x4d,0x3d,0xac,0x48};
  static readonly byte[] magic=Encoding.ASCII.GetBytes("DSTAMS01");
  public static byte[] Bridge(int p){Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000,"Sector hook must fit native bank5e.");var result=Enumerable.Repeat((byte)1,Native.Length).ToArray();byte[] jump={0xf0,(byte)p,(byte)(p>>8),0xa8,0x5e,0x3d,0x98,1};Buffer.BlockCopy(jump,0,result,0,jump.Length);return result;}
  public static void ValidateLayout(byte[] bytes){AutomapSectorWorkspace.ValidateLayout(bytes);AutomapEngine.Verify(bytes);Bin.Require(Bin.Matches(bytes,Hook,Native)&&bytes[Hook+Native.Length]==2,"Unmapped automap sector continuation.");}
  public static byte[] Build(int p,int[] geometry,bool enabled,int workspace=AutomapSectorWorkspace.Floors){
   Bridge(p);Bin.Require(workspace==AutomapSectorWorkspace.Floors||workspace==RendererWorkspaceLayout.HighDetailSessionPrototype.Floors,"Unknown automap sector workspace.");Bin.Require(geometry!=null&&geometry.Length==27&&geometry.All(v=>v==-1||(v>=0&&v<0x200000&&(v<p-16||v>=p+Size))),"Invalid sector geometry table.");int address=p&65535;var c=new AutomapSectorPolygonCode.Code(address);
   c.Emit(0xa0,(byte)(enabled?1:0),0x20,0xb0);c.If(9,"return");c.Emit(0x3d,0xa0,0x3d,0x21,0xb0,0x9e);c.Word(4,1);c.Emit(0xb0,0x3f,0x64);c.If(12,"return");c.Word(4,4);c.Emit(0xb0,0x3f,0x64);c.If(13,"return");c.Emit(0xe0,0xa6,9,0xb0,0x3d,0x86,0x22,0xb0,0xb1,0xc0);c.Word(4,1);c.Emit(0xb0,0x3f,0x64);c.If(12,"return");c.Word(4,10);c.Emit(0xb0,0x3f,0x64);c.If(13,"return");c.Emit(0xe0,0x52,0x20,0x50,0x20,0x50);c.Word(1,address+Table);c.Emit(0x1e,0x51,0xa0,0x5e,0x3f,0xdf,0x2e,0x1e,0x13,0xef,0xde,0x23,0x3d,0xef,0xde,0xef,0x20,0xb0);c.If(9,"return");c.Word(4,0x40);c.Emit(0xb0,0x3f,0x64);c.If(12,"return");c.Word(4,0x60);c.Emit(0xb0,0x3f,0x64);c.If(13,"return");c.Emit(0x23,0x1e);c.Call("driver","driverReturn");
   c.Mark("return");c.Emit(Native);c.Emit(0xa1,0x7e,0x15,0x3d,0x41);c.Word(0,0xeaaf);c.Emit(0xa8,0,0x3d,0x98,1);
   Bin.Require(c.Bytes.Count<=Table,"Sector wrapper exceeds geometry table offset.");while(c.Bytes.Count<Driver)c.Emit(1);c.Mark("driver");c.Emit(AutomapSectorDriverCode.Build(address+Driver,workspace,workspace+16,workspace+48,workspace+176));c.Finish();byte[] bytes=c.Bytes.ToArray();
   for(int slot=0;slot<27;slot++){int at=Table+slot*4,value=geometry[slot];bytes[at]=value<0?(byte)0:(byte)value;bytes[at+1]=value<0?(byte)0:(byte)(value>>8);bytes[at+2]=value<0?(byte)0:(byte)(0x40+(value>>16));bytes[at+3]=0;}
   Buffer.BlockCopy(magic,0,bytes,Metadata,magic.Length);Bin.W16(bytes,Metadata+8,1);Bin.W16(bytes,Metadata+10,enabled?1:0);Bin.W16(bytes,Metadata+12,workspace);return bytes;
  }
  public static int[] Read(byte[] bytes,int p,out bool enabled){Bridge(p);Bin.Require(Bin.Matches(bytes,p+Metadata,magic)&&Bin.U16(bytes,p+Metadata+8)==1&&Bin.U16(bytes,p+Metadata+10)<=1,"Unrecognized sector hook metadata.");enabled=Bin.U16(bytes,p+Metadata+10)!=0;int[] geometry=new int[27];for(int slot=0;slot<27;slot++){int at=p+Table+slot*4,bank=bytes[at+2];if(bank==0&&Bin.U16(bytes,at)==0&&bytes[at+3]==0)geometry[slot]=-1;else{Bin.Require(bank>=0x40&&bank<0x60&&bytes[at+3]==0,"Invalid sector geometry pointer.");geometry[slot]=((bank-0x40)<<16)|Bin.U16(bytes,at);}}Bin.Require(Bin.Matches(bytes,p,Build(p,geometry,enabled,Bin.U16(bytes,p+Metadata+12))),"Unrecognized sector hook program.");return geometry;}
 }
}
