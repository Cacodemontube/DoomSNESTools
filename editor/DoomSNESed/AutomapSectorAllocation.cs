using System;using System.Collections.Generic;using System.Linq;using System.Text;
namespace DoomSNESed {
 public sealed class AutomapSectorPlacement {public int Address;public AutomapSectorMapGeometry Geometry;public int[] Slots;}
 public sealed class AutomapSectorOwnedGeometry {
  public int Address{get;internal set;}internal byte[] Payload;internal int[] References;
  public byte[] Data{get{return (byte[])Payload.Clone();}}public int[] Slots{get{return (int[])References.Clone();}}
  public int Size{get{return Payload.Length+16;}}
 }
 // Shared renderer ownership/layout boundary for import, export and compaction.
 // Callers reserve/reclaim native ROM space before installing an allocation.
 public sealed class AutomapSectorAllocation {
  public const int Kind=15,GeometryKind=16,Size=AutomapSectorHookCode.Size+16;
  internal const int IndexedSize=AutomapSectorIndexedHookCode.Size+16;
  internal const int LiveSize=AutomapLivePolygonHookCode.Size+16;
  static readonly byte[] magic=Encoding.ASCII.GetBytes("DSTENG01");
  AutomapSectorOwnedGeometry[] geometry;int[] pointers;
  public int Address{get;private set;}public int PayloadAddress{get{return Address+16;}}public bool Enabled{get;private set;}public int Workspace{get;private set;}
  public bool FastFloors{get;private set;}public int LiveVersion{get;private set;}internal int TimingOffset{get{return LiveVersion==3?AutomapLiveV3Code.Timing:LiveVersion==4?AutomapLiveV4Code.Timing:AutomapLivePolygonHookCode.Timing;}}
  public bool Indexed{get;private set;}public bool Live{get;private set;}public int CodeSize{get{return Live?(LiveVersion==3?AutomapLiveV3Code.Size+16:LiveVersion==4?AutomapLiveV4Code.Size+16:LiveSize):Indexed?IndexedSize:Size;}}
  internal static byte[] Program(bool indexed,int payload,int[] far,bool enabled,int workspace,bool live=false,int liveVersion=5,bool fastFloors=false){return live?(liveVersion==3?AutomapLiveV3Code.Build(payload,enabled,workspace):liveVersion==4?AutomapLiveV4Code.Build(payload,enabled,workspace):AutomapLivePolygonHookCode.Build(payload,enabled,workspace,fastFloors)):indexed?AutomapSectorIndexedHookCode.Build(payload,far,enabled,workspace):AutomapSectorHookCode.Build(payload,far,enabled,workspace);}
  public int[] GeometryAddresses{get{return (int[])pointers.Clone();}}
  public AutomapSectorOwnedGeometry[] Geometry{get{return (AutomapSectorOwnedGeometry[])geometry.Clone();}}
  public int AllocatedBytes{get{return CodeSize+geometry.Sum(g=>g.Size);}}
  internal static void Account(Rom rom,byte[] target){var owned=Find(target);if(owned!=null){rom.Budget.EngineAllocated+=owned.AllocatedBytes;rom.Budget.Capacity+=owned.AllocatedBytes;}}
  static void Range(byte[] rom,int address,int size,bool code){Bin.Require(rom!=null&&rom.Length>=0x200000&&size>0&&address>=0&&address+size<=Math.Min(rom.Length,0x200000)&&(address&65535)+size<=65536&&(!code||(address>=0x1e0000&&address+size<=0x1f0000)),"Automap sector allocation exceeds its native ROM bank.");}
  static void Disjoint(IEnumerable<KeyValuePair<int,int>> ranges){var array=ranges.OrderBy(p=>p.Key).ToArray();for(int i=1;i<array.Length;i++)Bin.Require(array[i-1].Key+array[i-1].Value<=array[i].Key,"Automap sector code/geometry allocations overlap.");}
  static byte[] Native(byte[] rom){var result=(byte[])rom.Clone();Buffer.BlockCopy(AutomapSectorHookCode.Native,0,result,AutomapSectorHookCode.Hook,AutomapSectorHookCode.Native.Length);return result;}
  static void Stream(byte[] data,int sectorCount,int vertexCount=0,bool indexed=false){
   Bin.Require(data!=null&&data.Length>0&&data.Length<=65519&&sectorCount>0&&sectorCount<=205,"Invalid automap geometry payload/sector count.");int cursor=0,records=0;
   while(cursor<data.Length){int count=data[cursor++];if(count==0){Bin.Require(cursor==data.Length,"Automap geometry has trailing bytes.");return;}Bin.Require(count>=3&&count<=32&&++records<=512&&cursor<data.Length,"Invalid automap geometry record range.");Bin.Require(data[cursor++]<sectorCount,"Automap geometry references an unavailable sector.");for(int i=0;i<count;i++){Bin.Require(cursor+(indexed?2:4)<=data.Length,"Truncated automap vertex.");if(indexed){int id=Bin.U16(data,cursor);cursor+=2;if(id==65535){Bin.Require(cursor+4<=data.Length,"Truncated indexed automap literal.");cursor+=4;}else Bin.Require(vertexCount>0&&vertexCount<=1056&&id<vertexCount,"Indexed automap geometry references an unavailable vertex.");}else cursor+=4;}}
   Bin.Require(false,"Automap geometry is not terminated.");
  }
  public static AutomapSectorAllocation Read(byte[] rom,int address){
   Range(rom,address,16,true);
   bool v3=Bin.Matches(rom,address+16+AutomapLivePolygonHookCode.Metadata,Encoding.ASCII.GetBytes("DSTAML03"));
   bool v4=Bin.Matches(rom,address+16+AutomapLivePolygonHookCode.Metadata,Encoding.ASCII.GetBytes("DSTAML04"));
   if(v3||v4||Bin.Matches(rom,address+16+AutomapLivePolygonHookCode.Metadata,Encoding.ASCII.GetBytes("DSTAML05"))){
    int liveSize=v3?AutomapLiveV3Code.Size+16:v4?AutomapLiveV4Code.Size+16:LiveSize;
    Range(rom,address,liveSize,true);int workspace;bool active=v3?AutomapLiveV3Code.Read(rom,address+16,out workspace):v4?AutomapLiveV4Code.Read(rom,address+16,out workspace):AutomapLivePolygonHookCode.Read(rom,address+16,out workspace);
    Bin.Require(Bin.Matches(rom,address,EngineStorage.Wrap(Bin.Slice(rom,address+16,liveSize-16),Kind,30)),"Invalid live automap ownership header.");
    Bin.Require(Bin.Matches(rom,AutomapSectorHookCode.Hook,AutomapLivePolygonHookCode.Bridge(address+16,liveSize-16)),"Live automap hook does not reference this allocation.");AutomapSectorHookCode.ValidateLayout(Native(rom));
    AutomapFrameTimingGuard.VerifyOwned(rom,address+16,v3?AutomapLiveV3Code.Timing:v4?AutomapLiveV4Code.Timing:AutomapLivePolygonHookCode.Timing);
    return new AutomapSectorAllocation{Address=address,Enabled=active,Live=true,LiveVersion=v3?3:v4?4:5,FastFloors=!v3&&!v4&&Bin.U16(rom,address+16+94)!=0,Workspace=workspace,pointers=Enumerable.Repeat(-1,27).ToArray(),geometry=new AutomapSectorOwnedGeometry[0]};
   }
   Range(rom,address,16,true);int payload=address+16;bool indexed=Bin.Matches(rom,payload+AutomapSectorHookCode.Metadata,Encoding.ASCII.GetBytes("DSTAMI02"));int codeSize=indexed?IndexedSize:Size;Range(rom,address,codeSize,true);bool enabled;int[] far=indexed?AutomapSectorIndexedHookCode.Read(Bin.Slice(rom,payload,codeSize-16),payload,out enabled):AutomapSectorHookCode.Read(rom,payload,out enabled);Bin.Require(Bin.Matches(rom,address,EngineStorage.Wrap(Bin.Slice(rom,payload,codeSize-16),Kind,30)),"Invalid automap sector code ownership header.");Bin.Require(Bin.Matches(rom,AutomapSectorHookCode.Hook,AutomapSectorHookCode.Bridge(payload)),"Automap sector hook does not reference this allocation.");AutomapSectorHookCode.ValidateLayout(Native(rom));
   Bin.Require(far.All(p=>p==-1||p>=16),"Automap geometry pointer precedes its ownership header.");var blocks=new List<AutomapSectorOwnedGeometry>();var ranges=new List<KeyValuePair<int,int>>{new KeyValuePair<int,int>(address,codeSize)};int[] headers=far.Select(p=>p<0?-1:p-16).ToArray();
   foreach(int header in headers.Where(p=>p>=0).Distinct()){
    Range(rom,header,16,false);Bin.Require(Bin.Matches(rom,header,magic)&&Bin.U16(rom,header+8)==GeometryKind,"Unowned automap geometry pointer.");int length=Bin.U16(rom,header+10);Range(rom,header,length+16,false);byte[] data=Bin.Slice(rom,header+16,length);Bin.Require(Bin.Matches(rom,header,EngineStorage.Wrap(data,GeometryKind,header>>16)),"Invalid automap geometry ownership header.");int[] slots=Enumerable.Range(0,27).Where(i=>headers[i]==header).ToArray();foreach(int slot in slots)Stream(data,Bin.U16(rom,Rom.TableBank+0x35d2+slot*2),Bin.U16(rom,Rom.TableBank+0x33b6+slot*2),indexed);blocks.Add(new AutomapSectorOwnedGeometry{Address=header,Payload=data,References=slots});ranges.Add(new KeyValuePair<int,int>(header,length+16));
   }
   Disjoint(ranges);return new AutomapSectorAllocation{Address=address,Enabled=enabled,Indexed=indexed,Workspace=Bin.U16(rom,payload+AutomapSectorHookCode.Metadata+12),pointers=headers,geometry=blocks.ToArray()};
  }
  public static AutomapSectorAllocation Find(byte[] rom){
   if(rom==null||rom.Length<0x200000||rom[AutomapSectorHookCode.Hook]!=0xf0||rom[AutomapSectorHookCode.Hook+3]!=0xa8||rom[AutomapSectorHookCode.Hook+4]!=0x5e)return null;int p=0x1e0000+Bin.U16(rom,AutomapSectorHookCode.Hook+1),address=p-16;if(address<0x1e0000||address+Size>0x1f0000)return null;
   if(Bin.Matches(rom,p+AutomapLivePolygonHookCode.Metadata,Encoding.ASCII.GetBytes("DSTAML05"))||Bin.Matches(rom,p+AutomapLivePolygonHookCode.Metadata,Encoding.ASCII.GetBytes("DSTAML04"))||Bin.Matches(rom,p+AutomapLivePolygonHookCode.Metadata,Encoding.ASCII.GetBytes("DSTAML03"))||Bin.Matches(rom,p+AutomapSectorHookCode.Metadata,Encoding.ASCII.GetBytes("DSTAMS01"))||Bin.Matches(rom,p+AutomapSectorHookCode.Metadata,Encoding.ASCII.GetBytes("DSTAMI02"))||(Bin.Matches(rom,address,magic)&&Bin.U16(rom,address+8)==Kind))return Read(rom,address);return null;
  }
  static void CheckOthers(byte[] rom,IEnumerable<KeyValuePair<int,int>> ranges,HashSet<int> replacing){
   var others=EngineStorage.Owned(rom).Select(b=>new KeyValuePair<int,int>(b.InitialAddress,b.Data.Length)).ToList();var boost=PlayerBoostAllocation.Find(rom);if(boost!=null)others.Add(new KeyValuePair<int,int>(boost.Address,PlayerBoostAllocation.Size));foreach(var range in ranges)foreach(var other in others)if(!replacing.Contains(other.Key))Bin.Require(range.Key+range.Value<=other.Key||other.Key+other.Value<=range.Key,"Automap sector allocation overlaps another owned engine block.");
  }
  internal static void ValidateReclaim(byte[] rom,AutomapSectorAllocation owned){
   Bin.Require(owned!=null,"Missing automap reclaim owner.");
   var ranges=new[]{new KeyValuePair<int,int>(owned.Address,owned.CodeSize)}.Concat(owned.Geometry.Select(g=>new KeyValuePair<int,int>(g.Address,g.Size))).ToArray();
   CheckOthers(rom,ranges,new HashSet<int>(ranges.Select(r=>r.Key)));
  }
  static void Copy(byte[] target,int address,byte[] data){Buffer.BlockCopy(data,0,target,address,data.Length);}
  public static AutomapSectorAllocation Install(byte[] rom,int address,IEnumerable<AutomapSectorPlacement> placements,bool enabled,bool indexed=false){
   int codeSize=indexed?IndexedSize:Size;Range(rom,address,codeSize,true);AutomapSectorHookCode.ValidateLayout(rom);Bin.Require(placements!=null,"Missing automap sector placements.");var prepared=placements.Select(p=>{Bin.Require(p!=null&&p.Geometry!=null&&p.Geometry.Data!=null,"Invalid automap sector placement.");return new AutomapSectorOwnedGeometry{Address=p.Address,Payload=(byte[])p.Geometry.Data.Clone(),References=p.Slots==null?new[]{p.Geometry.Slot}:(int[])p.Slots.Clone()};}).ToArray();int[] far=Enumerable.Repeat(-1,27).ToArray();var ranges=new List<KeyValuePair<int,int>>{new KeyValuePair<int,int>(address,codeSize)};
   foreach(var block in prepared){Range(rom,block.Address,block.Size,false);Bin.Require(block.References.Length>0,"Automap geometry has no map references.");foreach(int slot in block.References){Bin.Require(slot>=0&&slot<27&&far[slot]<0,"Duplicate or invalid automap map slot.");Stream(block.Payload,Bin.U16(rom,Rom.TableBank+0x35d2+slot*2),Bin.U16(rom,Rom.TableBank+0x33b6+slot*2),indexed);far[slot]=block.Address+16;}ranges.Add(new KeyValuePair<int,int>(block.Address,block.Size));}
   Disjoint(ranges);CheckOthers(rom,ranges,new HashSet<int>());byte[] staged=(byte[])rom.Clone();foreach(var block in prepared)Copy(staged,block.Address,EngineStorage.Wrap(block.Payload,GeometryKind,block.Address>>16));Copy(staged,address,EngineStorage.Wrap(Program(indexed,address+16,far,enabled,RendererAllocation.Find(rom)!=null&&RendererAllocation.Find(rom).Enabled?RendererWorkspaceLayout.HighDetailSessionPrototype.Floors:AutomapSectorWorkspace.Floors),Kind,30));Copy(staged,AutomapSectorHookCode.Hook,AutomapSectorHookCode.Bridge(address+16));var result=Read(staged,address);Copy(rom,0,staged);return result;
  }
  internal static AutomapSectorAllocation InstallLive(byte[] rom,int address,bool enabled,int workspace){
   Range(rom,address,LiveSize,true);AutomapSectorHookCode.ValidateLayout(rom);if(FrameTimingProtection.Find(rom)==null)AutomapFrameTimingGuard.VerifyNative(rom);CheckOthers(rom,new[]{new KeyValuePair<int,int>(address,LiveSize)},new HashSet<int>());
   var staged=(byte[])rom.Clone();Copy(staged,address,EngineStorage.Wrap(AutomapLivePolygonHookCode.Build(address+16,enabled,workspace),Kind,30));Copy(staged,AutomapSectorHookCode.Hook,AutomapLivePolygonHookCode.Bridge(address+16));AutomapFrameTimingGuard.Point(staged,address+16);var result=Read(staged,address);Copy(rom,0,staged);return result;
  }
  internal static AutomapSectorAllocation UpdateFloorMode(byte[] rom,bool fast){
   var current=Find(rom);Bin.Require(current!=null&&current.Live&&current.LiveVersion==5,"Floor drawing modes require the current renderer.");var staged=(byte[])rom.Clone();Copy(staged,current.Address,EngineStorage.Wrap(Program(false,current.PayloadAddress,null,current.Enabled,current.Workspace,true,5,fast),Kind,30));var result=Read(staged,current.Address);Copy(rom,0,staged);return result;
  }
  public static AutomapSectorAllocation UpdateWorkspace(byte[] rom,int workspace){var current=Find(rom);Bin.Require(current!=null,"No owned automap sector allocation.");byte[] staged=(byte[])rom.Clone();Copy(staged,current.Address,EngineStorage.Wrap(Program(current.Indexed,current.PayloadAddress,current.pointers.Select(p=>p<0?-1:p+16).ToArray(),current.Enabled,workspace,current.Live,current.LiveVersion,current.FastFloors),Kind,30));var result=Read(staged,current.Address);Copy(rom,0,staged);return result;}
  public static AutomapSectorAllocation UpdateEnabled(byte[] rom,bool enabled){
   var current=Find(rom);Bin.Require(current!=null,"No owned automap sector allocation.");byte[] staged=(byte[])rom.Clone();Copy(staged,current.Address,EngineStorage.Wrap(Program(current.Indexed,current.PayloadAddress,current.pointers.Select(p=>p<0?-1:p+16).ToArray(),enabled,current.Workspace,current.Live,current.LiveVersion,current.FastFloors),Kind,30));var result=Read(staged,current.Address);Copy(rom,0,staged);return result;
  }
  public static AutomapSectorAllocation Repack(byte[] rom,int destination,IDictionary<int,int> geometryDestinations){
   var current=Find(rom);Bin.Require(current!=null,"No owned automap sector allocation.");Range(rom,destination,current.CodeSize,true);Bin.Require(geometryDestinations!=null&&geometryDestinations.Keys.All(p=>current.geometry.Any(g=>g.Address==p)),"Unknown automap geometry relocation source.");var prepared=current.geometry.Select(g=>new AutomapSectorOwnedGeometry{Address=geometryDestinations.ContainsKey(g.Address)?geometryDestinations[g.Address]:g.Address,Payload=(byte[])g.Payload.Clone(),References=(int[])g.References.Clone()}).ToArray();var ranges=new List<KeyValuePair<int,int>>{new KeyValuePair<int,int>(destination,current.CodeSize)};int[] far=Enumerable.Repeat(-1,27).ToArray();foreach(var block in prepared){Range(rom,block.Address,block.Size,false);ranges.Add(new KeyValuePair<int,int>(block.Address,block.Size));foreach(int slot in block.References)far[slot]=block.Address+16;}Disjoint(ranges);CheckOthers(rom,ranges,new HashSet<int>(current.geometry.Select(g=>g.Address).Concat(new[]{current.Address})));byte[] staged=(byte[])rom.Clone();foreach(var block in prepared)Copy(staged,block.Address,EngineStorage.Wrap(block.Payload,GeometryKind,block.Address>>16));Copy(staged,destination,EngineStorage.Wrap(Program(current.Indexed,destination+16,far,current.Enabled,current.Workspace,current.Live,current.LiveVersion,current.FastFloors),Kind,30));Copy(staged,AutomapSectorHookCode.Hook,AutomapSectorHookCode.Bridge(destination+16));if(current.Live)AutomapFrameTimingGuard.Point(staged,destination+16,current.TimingOffset);var result=Read(staged,destination);Copy(rom,0,staged);return result;
  }
 }
}




