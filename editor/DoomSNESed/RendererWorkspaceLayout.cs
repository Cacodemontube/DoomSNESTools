using System;
namespace DoomSNESed {
 // Source-derived renderer overlays. ClipRange and FloorStart share their lifetime.
 public sealed class RendererWorkspaceLayout {
  public readonly bool HighDetail;public readonly int ColumnsPerStrip,WallPlots,ClipRange,FloorStart,Floors,FloorRecordBytes,Walls,OriginalContext,RenderContext,AreaList;
  public const int ViewWidth=216,ViewHeight=144,FloorCapacity=40,FloorPrefix=12,ContextBytes=512;
  RendererWorkspaceLayout(bool high,bool session){HighDetail=high;ColumnsPerStrip=ViewWidth/(high?1:2)/3;WallPlots=0x9d08;ClipRange=WallPlots+ColumnsPerStrip*2;FloorStart=ClipRange;int end=FloorStart+ViewHeight+2;OriginalContext=session?end:-1;RenderContext=session?end+ContextBytes:-1;Floors=end+(session?2*ContextBytes:0);AreaList=session?Floors:RendererBspCode.AreaBase;FloorRecordBytes=FloorPrefix+(ColumnsPerStrip+1)*2;Walls=Floors+FloorCapacity*FloorRecordBytes;Bin.Require(Walls<0x10000&&ColumnsPerStrip*2<=ViewHeight+2,"Renderer workspace exceeds its modeled bank/alias bounds.");}
  public static readonly RendererWorkspaceLayout Retail=new RendererWorkspaceLayout(false,false),HighDetailPrototype=new RendererWorkspaceLayout(true,false),HighDetailSessionPrototype=new RendererWorkspaceLayout(true,true);
  public static void VerifyRetail(byte[] rom){RendererClipRangeCode.VerifyRetail(rom);RendererWallIndexCode.VerifyRetail(rom);Bin.Require(PwadViewSafety.Matches(rom,RendererWallIndexCode.RetailHook+RendererWallIndexCode.Size,new byte[]{0xf9,0x52,0xab}),"Unmapped native wall-plot data start.");}
 }
}
