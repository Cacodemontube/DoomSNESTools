namespace DoomSNESed {
 // Private complete native72x144 polygon fill: derives viewport from native
 // view/heading/zoom/strip, clips existing BSP/walls and draws floor colors.
 // Fixed context3346B, R13=context. Caller configures native bitmap/POR.
 // R10=0 complete,2 invalid. R11/R12/R13/POR/RAMB/PBR preserved; ROMB mapbank.
 // Writes context0..125/128..255/256..3345 and bitmap.
 public static class AutomapLivePolygonStripCode {
  public const int Viewport=80,Draw=Viewport+AutomapLiveViewportCode.FixedSize,Repair=Draw+AutomapLivePolygonDrawCode.Size,Init=Repair+AutomapLiveBoundaryMaskCode.MarkSize,Pass=Init+AutomapLiveBoundaryMaskCode.InitSize,Point=Pass+AutomapLiveBoundaryPassCode.Size,Size=Point+AutomapLivePolygonPointCode.Size;
  public const int WorkspaceSize=3346;
  public const int DiscoverySize=Size+32+32+32+64+AutomapLiveSectorDiscoveryCode.Size+AutomapLiveDiscoveryTreeCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int offset){AutomapContextCode.Pointer(c,0,offset);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Load(c,r,offset);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Store(c,r,offset);}
  public static byte[] Build(int address,int context,bool discovery=false,bool prune=false,bool fastPointSign=false,bool fastRows=false,bool noCleanup=false,bool wallCache=false,bool lineDiscovery=false){
   Bin.Require(!fastRows||prune,"Packed rows require the verified discovery workspace.");
   Bin.Require(!prune||discovery,"Visibility pruning requires discovery.");
   int leafExtra=discovery?32:0,treeExtra=prune?32:0,extra=leafExtra+treeExtra,repair=Repair+extra,init=Init+extra,pass=Pass+extra,point=Point+extra+(prune?64:0),query=Size+extra+leafExtra+(prune?64:0),tree=query+(discovery?(lineDiscovery?AutomapLiveAreaDiscoveryCode.Size:AutomapLiveSectorDiscoveryCode.Size):0),sign=tree+(prune?(lineDiscovery?AutomapLiveDiscoveryTreeCode.MappedSize:AutomapLiveDiscoveryTreeCode.Size):0),row=tree+AutomapLiveDiscoveryTreeCode.Query-AutomapLivePackedRowCode.Size,cache=sign+(fastPointSign?AutomapLivePointSignCode.Size:0),size=cache+(wallCache?AutomapLiveWallCacheCode.Size:0),discoveryAddress=discovery?address+query:-1,visibilityAddress=prune?address+tree+AutomapLiveDiscoveryTreeCode.Query:-1;
   Bin.Require(address>=0&&address+size<=65536&&context>=0&&context+WorkspaceSize<=65536&&WorkspaceSize<=AutomapSectorWorkspace.FloorRecord*AutomapSectorWorkspace.FloorCapacity,"Polygon strip crosses program/workspace bank.");
   var c=new AutomapSectorPolygonCode.Code(address,context);c.Emit(2);Store(c,11,230);Store(c,12,232);
   c.Call("viewport","initialized");c.Emit(0xba,0xca);c.If(9,"invalid");c.Call("init","cleared");if(prune)c.Call("tree","summarized");c.Call("draw","drawn");if(wallCache)c.Call("cacheInit","cacheInitialized");if(!noCleanup)c.Call("pass","passed");c.Jump("return");
   c.Mark("invalid");c.Word(10,2);
   c.Mark("return");Load(c,12,232);Load(c,11,230);c.Emit(0x9b,1);
   Bin.Require(c.Bytes.Count<=Viewport,"Polygon strip exceeds viewport offset.");while(c.Bytes.Count<Viewport)c.Emit(1);
   c.Mark("viewport");c.Emit(AutomapLiveViewportCode.Build(address+Viewport,context));c.Mark("draw");c.Emit(AutomapLivePolygonDrawCode.Build(address+Draw,context,address+repair,discoveryAddress,visibilityAddress));
   c.Mark("repair");c.Emit(AutomapLiveBoundaryMaskCode.BuildMark(address+repair,context));c.Mark("init");c.Emit(AutomapLiveBoundaryMaskCode.BuildInit(address+init,context));
   c.Mark("pass");c.Emit(fastRows?AutomapLivePackedBoundaryPassCode.Build(address+pass,context,address+Viewport+AutomapLiveViewportCode.FixedStep+AutomapInverseStepCode.CompactSize,address+point,address+row):AutomapLiveBoundaryPassCode.Build(address+pass,context,address+Viewport+AutomapLiveViewportCode.FixedStep+AutomapInverseStepCode.CompactSize,address+point,prune));
   c.Emit(AutomapLivePolygonPointCode.Build(address+point,context,wallCache?address+cache+AutomapLiveWallCacheCode.InitSize:address+Draw+AutomapLivePolygonDrawCode.Sector+AutomapLiveSectorPolygonCode.FixedLeaf+AutomapLiveLeafPolygonCode.FixedWall+extra,fastPointSign?address+sign:address+Draw+AutomapLivePolygonDrawCode.Sector+AutomapLiveSectorPolygonCode.FixedClip+AutomapLivePolygonClipCode.FixedSide+extra,-1,discoveryAddress,lineDiscovery));if(discovery)c.Emit(lineDiscovery?AutomapLiveAreaDiscoveryCode.Build(discoveryAddress,context):AutomapLiveSectorDiscoveryCode.Build(discoveryAddress));int playerInit=-1;if(lineDiscovery){for(int at=Viewport;at<c.Bytes.Count;at++){int end=at;while(end<c.Bytes.Count&&c.Bytes[end]==1)end++;if(end-at>=66){var helper=AutomapLivePlayerAreaCode.Build(address+at+1,context,AutomapLivePolygonPointCode.PlayerEntry);Bin.Require(helper.Length<=end-at-1,"Player initializer exceeds verified padding: "+helper.Length);for(int i=0;i<helper.Length;i++)c.Bytes[at+1+i]=helper[i];playerInit=address+at+1;break;}at=end;}Bin.Require(playerInit>=0,"No verified padding for player area initializer.");}if(prune){c.Mark("tree");c.Emit(AutomapLiveDiscoveryTreeCode.Build(address+tree,context,lineDiscovery?discoveryAddress:-1,playerInit));}if(fastPointSign)c.Emit(AutomapLivePointSignCode.Build(address+sign,context,address+Draw+AutomapLivePolygonDrawCode.Sector+AutomapLiveSectorPolygonCode.FixedClip+AutomapLivePolygonClipCode.FixedSide+extra));if(fastRows){
    var rowCode=AutomapLivePackedRowCode.Build(address+row,true);
    for(int i=0;i<rowCode.Length;i++){Bin.Require(c.Bytes[row+i]==1,"Packed row snapshot overlaps live discovery code.");c.Bytes[row+i]=rowCode[i];}
    // These shared leaf routines would evict their callers' hot instruction
    // windows. Leave CACHE ownership with the caller; geometry is unchanged.
    foreach(int offset in new[]{Draw+AutomapLivePolygonDrawCode.Sector+AutomapLiveSectorPolygonCode.FixedLeaf+AutomapLiveLeafPolygonCode.FixedWall+extra,Draw+AutomapLivePolygonDrawCode.Sector+AutomapLiveSectorPolygonCode.FixedClip+AutomapLivePolygonClipCode.FixedSide+extra,Draw+AutomapLivePolygonDrawCode.Sector+AutomapLiveSectorPolygonCode.FixedClip+AutomapLivePolygonClipCode.FixedSide+AutomapClipSideCode.FixedSize+extra}){Bin.Require(c.Bytes[offset]==2,"Unexpected shared automap cache entry.");c.Bytes[offset]=1;}
   }if(wallCache){c.Mark("cacheInit");c.Emit(AutomapLiveWallCacheCode.Build(address+cache,context,address+Draw+AutomapLivePolygonDrawCode.Sector+AutomapLiveSectorPolygonCode.FixedLeaf+AutomapLiveLeafPolygonCode.FixedWall+extra));}c.Finish();return c.Bytes.ToArray();
  }
 }
}








