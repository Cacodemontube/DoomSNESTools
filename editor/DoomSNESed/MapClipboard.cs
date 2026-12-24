using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 public sealed class MapFragment {
  public int Version=1;public string SourceSha256,Mode;public int AnchorX,AnchorY;public Map Data;
 }
 public sealed class MapPasteResult {public Map Map;public string Mode;public int[] Selection;}
 public static class MapClipboard {
  static T Clone<T>(T value){var json=ProjectJson.Create();return json.Deserialize<T>(json.Serialize(value));}
  static int Shift(int value,int delta){long result=(long)value+delta;Bin.Require(result>=short.MinValue&&result<=short.MaxValue,"Pasted coordinates exceed the native signed 16-bit range.");return (int)result;}
  public static MapFragment Capture(Map source,string mode,IEnumerable<int> selection,string identity){
   var ids=new HashSet<int>(selection);Bin.Require(ids.Count>0,"Select map elements to copy.");
   var data=new Map{EditGeometry=mode!="Objects",RoomTexture=source.RoomTexture};var working=Clone(source);
   if(mode=="Objects"){
    Bin.Require(ids.All(i=>i>=0&&i<source.Things.Count),"Invalid thing selection.");data.Things=ids.OrderBy(i=>i).Select(i=>Clone(source.Things[i])).Where(t=>t.Type!=0).ToList();
    Bin.Require(data.Things.Count>0,"The single-player start is not duplicated. Select another object to copy.");
   }else{
    Bin.Require(mode=="Sectors"||mode=="Walls"||mode=="Vertices","Copy things, vertices, linedefs or sectors.");
    int count=mode=="Sectors"?source.Sectors.Count:mode=="Walls"?source.Walls.Count:source.Vertices.Count;Bin.Require(ids.All(i=>i>=0&&i<count),"Invalid geometry selection.");
    GeometryTools.Enable(working,working.RoomTexture==0?2:working.RoomTexture);
    var lines=Enumerable.Range(0,working.Walls.Count).Where(i=>mode=="Walls"?ids.Contains(i):mode=="Vertices"?ids.Contains(working.Walls[i].Start)&&ids.Contains(working.Walls[i].End):ids.Contains(GeometryTools.Near(working,working.Walls[i]))||ids.Contains(GeometryTools.Far(working,working.Walls[i]))).ToArray();
    var sectors=mode=="Sectors"?ids.OrderBy(i=>i).ToArray():lines.SelectMany(i=>new[]{GeometryTools.Near(working,working.Walls[i]),GeometryTools.Far(working,working.Walls[i])}).Where(i=>i>=0).Distinct().OrderBy(i=>i).ToArray();
    var vertices=lines.SelectMany(i=>new[]{working.Walls[i].Start,working.Walls[i].End}).Concat(mode=="Vertices"?ids:Enumerable.Empty<int>()).Distinct().OrderBy(i=>i).ToArray();
    var vertexMap=vertices.Select((v,i)=>new{v,i}).ToDictionary(p=>p.v,p=>p.i);var sectorMap=sectors.Select((s,i)=>new{s,i}).ToDictionary(p=>p.s,p=>p.i);
    data.Vertices=vertices.Select(i=>Clone(working.Vertices[i])).ToList();data.Sectors=sectors.Select(i=>Clone(working.Sectors[i])).ToList();
    foreach(int index in lines){
     var original=working.Walls[index];var wall=Clone(original);int near=GeometryTools.Near(working,original),far=GeometryTools.Far(working,original);var front=GeometryTools.Front(working,original);var back=GeometryTools.Back(working,original);
     if(!sectorMap.ContainsKey(near)){int swap=near;near=far;far=swap;var face=front;front=back;back=face;int vertex=wall.Start;wall.Start=wall.End;wall.End=vertex;wall.Angle=(wall.Angle+32768)&65535;}
     Bin.Require(front!=null&&sectorMap.ContainsKey(near),"Selected geometry has no valid front surface.");
     int mappedFar=sectorMap.ContainsKey(far)?sectorMap[far]:-1;var copied=GeometryTools.AddFace(data,sectorMap[near],mappedFar,front.Upper);copied.Lower=front.Lower;wall.Face=copied.Offset;wall.BackFace=-1;
     if(mappedFar>=0){var opposite=GeometryTools.AddFace(data,mappedFar,sectorMap[near],back==null?front.Upper:back.Upper);opposite.Lower=back==null?front.Lower:back.Lower;wall.BackFace=opposite.Offset;}
     wall.Start=vertexMap[wall.Start];wall.End=vertexMap[wall.End];data.Walls.Add(wall);
    }
    if(mode=="Sectors")data.Things=working.Things.Where(t=>t.Type!=0&&ids.Contains(GeometryTools.SectorAt(working,new Point(t.X,t.Y)))).Select(Clone).ToList();
   }
   var points=data.Vertices.Concat(data.Things.Select(t=>new Point(t.X,t.Y))).ToArray();Bin.Require(points.Length>0,"No map elements to copy.");
   return new MapFragment{SourceSha256=identity,Mode=mode,Data=data,AnchorX=(int)(((long)points.Min(p=>p.X)+points.Max(p=>p.X))/2),AnchorY=(int)(((long)points.Min(p=>p.Y)+points.Max(p=>p.Y))/2)};
  }
  public static MapPasteResult Paste(Map target,MapFragment fragment,Point position,string identity){
   Bin.Require(fragment!=null&&fragment.Version==1&&fragment.Data!=null&&fragment.SourceSha256==identity,"This clipboard selection belongs to a different ROM or uses an unsupported format.");
   Bin.Require(fragment.Mode=="Objects"||fragment.Mode=="Vertices"||fragment.Mode=="Walls"||fragment.Mode=="Sectors","Invalid clipboard editing mode.");
   var result=Clone(target);var data=Clone(fragment.Data);int dx=checked(position.X-fragment.AnchorX),dy=checked(position.Y-fragment.AnchorY);
   foreach(var point in data.Vertices){point.X=Shift(point.X,dx);point.Y=Shift(point.Y,dy);}foreach(var thing in data.Things){Bin.Require(thing.Type!=0,"Clipboard cannot duplicate the single-player start.");thing.X=Shift(thing.X,dx);thing.Y=Shift(thing.Y,dy);}
   int firstThing=result.Things.Count,firstVertex=result.Vertices.Count,firstWall=result.Walls.Count,firstSector=result.Sectors.Count;
   if(fragment.Mode!="Objects"){
    GeometryTools.Enable(result,result.RoomTexture==0?2:result.RoomTexture);
    var used=new HashSet<int>(result.Sectors.Select(s=>s.Tag).Concat(result.Walls.Select(w=>w.Tag)).Where(t=>t!=0));var tags=new Dictionary<int,int>();
    foreach(int old in data.Sectors.Select(s=>s.Tag).Concat(data.Walls.Select(w=>w.Tag)).Where(t=>t!=0).Distinct()){
     int fresh=Enumerable.Range(1,255).FirstOrDefault(t=>!used.Contains(t));Bin.Require(fresh!=0,"No unused native tag remains for the pasted sector/line links.");used.Add(fresh);tags[old]=fresh;
    }
    foreach(var sector in data.Sectors){if(sector.Tag!=0)sector.Tag=tags[sector.Tag];result.Sectors.Add(sector);}result.Vertices.AddRange(data.Vertices);
    foreach(var wall in data.Walls){
     Bin.Require(wall.Start>=0&&wall.Start<data.Vertices.Count&&wall.End>=0&&wall.End<data.Vertices.Count,"Clipboard has an invalid vertex reference.");
     var front=GeometryTools.Front(data,wall);var back=GeometryTools.Back(data,wall);Bin.Require(front!=null&&front.Near>=0&&front.Near<data.Sectors.Count&&front.Far>=-1&&front.Far<data.Sectors.Count,"Clipboard has an invalid sector reference.");
     var face=GeometryTools.AddFace(result,firstSector+front.Near,front.Far<0?-1:firstSector+front.Far,front.Upper);face.Lower=front.Lower;wall.Face=face.Offset;wall.BackFace=-1;
     if(front.Far>=0){Bin.Require(back!=null,"Clipboard portal has no back surface.");var opposite=GeometryTools.AddFace(result,firstSector+front.Far,firstSector+front.Near,back.Upper);opposite.Lower=back.Lower;wall.BackFace=opposite.Offset;}
     wall.Start+=firstVertex;wall.End+=firstVertex;if(wall.Tag!=0)wall.Tag=tags[wall.Tag];result.Walls.Add(wall);
    }
    GeometryTools.ValidateDraft(result);
   }
   result.Things.AddRange(data.Things);
   int first=fragment.Mode=="Objects"?firstThing:fragment.Mode=="Vertices"?firstVertex:fragment.Mode=="Walls"?firstWall:firstSector;
   int length=fragment.Mode=="Objects"?data.Things.Count:fragment.Mode=="Vertices"?data.Vertices.Count:fragment.Mode=="Walls"?data.Walls.Count:data.Sectors.Count;
   return new MapPasteResult{Map=result,Mode=fragment.Mode,Selection=Enumerable.Range(first,length).ToArray()};
  }
 }
}
