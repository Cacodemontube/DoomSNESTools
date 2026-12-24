using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Table-free hook. Entry after native clear/orientation, returns before
 // original lines/arrows/text. Timing guard shares this owned allocation.
 // Metadata is distinct from literal/indexed formats; no ROM geometry table.
 internal static class AutomapLivePolygonHookCode {
  internal const int Metadata=80,Strip=96,Timing=Strip+AutomapLivePolygonStripCode.DiscoverySize+AutomapLiveAreaDiscoveryCode.Size-AutomapLiveSectorDiscoveryCode.Size+AutomapLiveDiscoveryTreeCode.MappedSize-AutomapLiveDiscoveryTreeCode.Size,Size=Timing+AutomapFrameTimingGuard.Size;
  static readonly byte[] magic=Encoding.ASCII.GetBytes("DSTAML05");
  internal static byte[] Bridge(int payload,int size=Size){
   Bin.Require(payload>=0x1e0010&&payload+size<=0x1f0000,"Live polygon hook exceeds native bank5e.");
   var b=Enumerable.Repeat((byte)1,AutomapSectorHookCode.Native.Length).ToArray();byte[] j={0xf0,(byte)payload,(byte)(payload>>8),0xa8,0x5e,0x3d,0x98,1};Buffer.BlockCopy(j,0,b,0,j.Length);return b;
  }
  internal static int EntryBytes {get;private set;}
  internal static byte[] Build(int payload,bool enabled,int workspace,bool noCleanup=false){
   Bridge(payload);Bin.Require(workspace==AutomapSectorWorkspace.Floors||workspace==RendererWorkspaceLayout.HighDetailSessionPrototype.Floors,"Unknown polygon hook workspace.");
   var c=new AutomapSectorPolygonCode.Code(payload&65535);c.Emit(0xa0,(byte)(enabled?1:0),0x20,0xb0);c.If(9,"return");
   c.Emit(0x3d,0xa0,0x3d,0x20,0xb0);c.If(9,"return");c.Word(1,65535);c.Emit(0xb0,0x3f,0x61);c.If(9,"return");
   c.Word(13,workspace);c.Call("strip","stripDone");
   c.Mark("return");c.Emit(AutomapSectorHookCode.Native);c.Emit(0xa1,0x7e,0x15,0x3d,0x41);c.Word(0,0xeaaf);c.Emit(0xa8,0,0x3d,0x98,1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=Metadata,"Polygon hook entry exceeds metadata.");while(c.Bytes.Count<Strip)c.Emit(1);
   c.Mark("strip");c.Emit(AutomapLivePolygonStripCode.Build((payload&65535)+Strip,workspace,true,true,false,true,noCleanup,false,true));c.Emit(AutomapFrameTimingGuard.Build((payload&65535)+Timing));c.Finish();var bytes=c.Bytes.ToArray();
   Buffer.BlockCopy(magic,0,bytes,Metadata,magic.Length);Bin.W16(bytes,Metadata+8,5);Bin.W16(bytes,Metadata+10,enabled?1:0);Bin.W16(bytes,Metadata+12,workspace);Bin.W16(bytes,Metadata+14,noCleanup?1:0);return bytes;
  }
  internal static bool Read(byte[] rom,int payload,out int workspace){
   Bin.Require(Bin.Matches(rom,payload+Metadata,magic)&&Bin.U16(rom,payload+Metadata+8)==5&&Bin.U16(rom,payload+Metadata+10)<=1,"Unrecognized live polygon hook metadata.");
   Bin.Require(Bin.U16(rom,payload+Metadata+14)<=1,"Invalid floor drawing mode.");bool fast=Bin.U16(rom,payload+Metadata+14)!=0;bool enabled=Bin.U16(rom,payload+Metadata+10)!=0;workspace=Bin.U16(rom,payload+Metadata+12);
   Bin.Require(Bin.Matches(rom,payload,Build(payload,enabled,workspace,fast)),"Live polygon hook differs from canonical program.");return enabled;
  }
 }
}



