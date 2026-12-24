using System;using System.Collections.Generic;using System.IO;using System.Linq;
namespace DoomSNESed {
 public sealed class AutomapSectorMapGeometry {
  public int Slot,PolygonCount,SourceAreas,SourceVertices,SourceSectors;
  public byte[] Data;
 }
 // Build-time geometry only. Clips native convex BSP leaves by ancestor
 // partitions and directed wall segments; it never joins open linedefs or
 // rewrites collision geometry. Runtime colors remain live sector RAM values.
 public static class AutomapSectorGeometry {
  struct P {public double X,Y;public P(double x,double y){X=x;Y=y;}}
  sealed class Builder {
   readonly byte[] bytes;readonly int slot,bank,bsp,root,vertexBase,vertexCount,sectorCount,segmentCount;
   readonly HashSet<int> visiting=new HashSet<int>(),nodes=new HashSet<int>(),areas=new HashSet<int>();
   readonly List<byte[]> records=new List<byte[]>();readonly List<P> vertices=new List<P>();
   int Word(int table){return Bin.U16(bytes,Rom.TableBank+table+slot*2);}
   int Address(int table,int offset){return bank|((Word(table)+offset)&65535);}
   void Range(int p,int length){Bin.Require(p>=0&&length>0&&p+length<=Math.Min(bytes.Length,ExpandedLevelSpace.Limit)&&(p&65535)+length<=65536,"Automap geometry exceeds a native ROM bank.");}
   public Builder(byte[] bytes,int slot){
    Bin.Require(bytes!=null&&bytes.Length>=0x200000&&slot>=0&&slot<27,"Invalid automap geometry source/slot.");Bin.Require(!RomLayout.SourceBuilt(bytes),"Automap sector geometry for relocated source engines is not mapped.");this.bytes=bytes;this.slot=slot;int p=Rom.TableBank+0x32a8+slot*4;bank=ExpandedLevelSpace.Bank(bytes[p+2]);bsp=Bin.U16(bytes,p)|bank;root=Word(0x3314);vertexCount=Word(0x33b6);sectorCount=Word(0x35d2);segmentCount=Word(0x34c4);
    Bin.Require(vertexCount>0&&vertexCount<=1056&&sectorCount>0&&sectorCount<=205&&segmentCount>0&&segmentCount<=2438&&root<32768&&root%28==0,"Invalid native automap geometry counts/root.");Range(bsp,root+28);vertexBase=Address(0x3380,Rom.VertexRam);Range(vertexBase,vertexCount*4);Range(Address(0x3458,11),segmentCount*11);
    for(int i=0;i<vertexCount;i++)vertices.Add(new P(Bin.S16(bytes,vertexBase+i*4),Bin.S16(bytes,vertexBase+i*4+2)));
   }
   static List<P> Clip(List<P> polygon,double x,double y,double dx,double dy,bool left){
    var result=new List<P>();if(polygon.Count==0)return result;Func<P,double> side=p=>(dx*(p.Y-y)-dy*(p.X-x))*(left?1:-1);P previous=polygon[polygon.Count-1];double a=side(previous);
    foreach(P current in polygon){double b=side(current);if((a>=0)!=(b>=0)){double f=a/(a-b);result.Add(new P(previous.X+(current.X-previous.X)*f,previous.Y+(current.Y-previous.Y)*f));}if(b>=0)result.Add(current);previous=current;a=b;}Bin.Require(result.Count<=384,"Automap polygon clipping exceeds its build-time bound.");return result;
   }
   P Vertex(int encoded){int offset=encoded-Rom.VertexRam;Bin.Require(offset>=0&&offset%4==0&&offset/4<vertexCount,"Invalid automap segment vertex.");return vertices[offset/4];}
   void Walk(int reference,List<P> polygon,int depth){
    Bin.Require(depth<=128&&visiting.Add(reference),"Automap BSP is cyclic or too deep.");try{
     if((reference&32768)!=0){
      Bin.Require((reference&32767)%4==0&&areas.Add(reference)&&areas.Count<=512,"Invalid or shared native automap area.");int area=Address(0x334a,reference);Range(area,4);int count=bytes[area],offset=Bin.U16(bytes,area+1),sector=bytes[area+3];Bin.Require(count>0&&offset%11==0&&offset/11+count<=segmentCount&&sector<sectorCount,"Invalid native automap area segment/sector range.");int first=Address(0x3458,offset+11);Range(first,count*11);
      for(int i=0;i<count;i++){int seg=first+i*11;P a=Vertex(Bin.U16(bytes,seg)),b=Vertex(Bin.U16(bytes,seg+2));polygon=Clip(polygon,a.X,a.Y,b.X-a.X,b.Y-a.Y,false);}
      double sum=0;for(int i=0;i<polygon.Count;i++){P a=polygon[i],b=polygon[(i+1)%polygon.Count];sum+=a.X*b.Y-b.X*a.Y;}if(Math.Abs(sum)/2<0.0001)return;
      var points=new List<short>();foreach(P point in polygon){double x=Math.Round(Math.Round(point.X*256)/256),y=Math.Round(Math.Round(point.Y*256)/256);Bin.Require(x>=short.MinValue&&x<=short.MaxValue&&y>=short.MinValue&&y<=short.MaxValue,"Automap polygon exceeds signed native coordinates.");short sx=(short)x,sy=(short)y;if(points.Count>=2&&points[points.Count-2]==sx&&points[points.Count-1]==sy)continue;points.Add(sx);points.Add(sy);}if(points.Count>=4&&points[0]==points[points.Count-2]&&points[1]==points[points.Count-1])points.RemoveRange(points.Count-2,2);if(points.Count<6)return;Bin.Require(points.Count<=64,"Automap polygon needs more than32 vertices.");
      using(var stream=new MemoryStream())using(var w=new BinaryWriter(stream)){w.Write((byte)(points.Count/2));w.Write((byte)sector);foreach(short value in points)w.Write(value);w.Flush();records.Add(stream.ToArray());}
     }else{
      Bin.Require(reference%28==0&&reference<=root&&nodes.Add(reference),"Invalid or shared native automap BSP node.");int node=bank|((bsp+reference)&65535);Range(node,28);int y=Bin.S16(bytes,node),dx=Bin.S16(bytes,node+2),x=Bin.S16(bytes,node+4),dy=Bin.S16(bytes,node+6);Bin.Require(dx!=0||dy!=0,"Degenerate native automap BSP partition.");Walk(Bin.U16(bytes,node+16),Clip(polygon,x,y,dx,dy,true),depth+1);Walk(Bin.U16(bytes,node+26),Clip(polygon,x,y,dx,dy,false),depth+1);
     }
    }finally{visiting.Remove(reference);}
   }
   public AutomapSectorMapGeometry Build(){
    double minX=vertices.Min(p=>p.X)-1,maxX=vertices.Max(p=>p.X)+1,minY=vertices.Min(p=>p.Y)-1,maxY=vertices.Max(p=>p.Y)+1;Walk(root,new List<P>{new P(minX,minY),new P(maxX,minY),new P(maxX,maxY),new P(minX,maxY)},0);
    using(var stream=new MemoryStream()){foreach(byte[] record in records)stream.Write(record,0,record.Length);stream.WriteByte(0);Bin.Require(stream.Length<=65519,"Automap geometry does not fit one native bank allocation.");return new AutomapSectorMapGeometry{Slot=slot,PolygonCount=records.Count,SourceAreas=areas.Count,SourceVertices=vertexCount,SourceSectors=sectorCount,Data=stream.ToArray()};}
   }
  }
  public static AutomapSectorMapGeometry Build(byte[] bytes,int slot){return new Builder(bytes,slot).Build();}
 }
}
