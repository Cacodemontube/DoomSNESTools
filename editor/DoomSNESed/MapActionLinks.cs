using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public sealed class MapActionLink {public int Line;public string Family,Activation,Warning="";public int[] Sectors=new int[0];public int Destination=-1;public bool Repeat;public override string ToString(){return "Line "+Line+" / "+Family+" / "+Activation+" -> "+(Sectors.Length==0?"no sectors":string.Join(", ",Sectors.Select(s=>"#"+s)))+(Warning.Length==0?"":" / WARNING: "+Warning);}}
 public static class MapActionLinks {
  static readonly int[] Reusable={1,26,27,28,42,61,62,63,70,73,74,75,77,82,86,87,88,89,90,91,97,98};
  public static MapActionLink Read(Map map,int index){Bin.Require(index>=0&&index<map.Walls.Count,"Select a linedef.");var line=map.Walls[index];var link=new MapActionLink{Line=index,Repeat=Reusable.Contains(line.Type)};if(!LineTextDocument.IsAction(line.Type)&&(line.Type<0||line.Type>=EngineActions.Flags.Length)){link.Family="Unsupported";link.Warning="Unmapped native action number;no target assumptions were made.";return link;}int type=EngineActions.Index(line);link.Activation=(EngineActions.TriggerFlags(line)&8)!=0?"Use":"Walk";link.Activation+=" / "+(link.Repeat?"repeat":"once");
   if(LineTextDocument.IsAction(line.Type)){link.Family="Text";return link;}if(type==0){link.Family="None";return link;}if(new[]{11,51,52}.Contains(type)){link.Family="Exit";return link;}
   link.Family=EngineActions.Doors[type]>0?"Door":EngineActions.Lifts[type]!="0"?"Lift":EngineActions.Floors[type]!="0"?"Floor":EngineActions.Ceilings[type]!="0"?"Crusher":type==7||type==8?"Stairs":type==13||type==35?"Light":type==39||type==97?"Teleport":"Unsupported";
   if(link.Family=="Unsupported"){link.Warning="No verified sector target mapping for this action.";return link;}
   if(EngineActions.Doors[type]==1){int far=GeometryTools.Far(map,line);link.Sectors=far>=0?new[]{far}:new int[0];if(line.Tag!=0)link.Warning="Manual doors operate their back sector;the tag is ignored.";}
   else if(line.Tag!=0||link.Family=="Light"||link.Family=="Teleport")link.Sectors=Enumerable.Range(0,map.Sectors.Count).Where(s=>map.Sectors[s].Tag==line.Tag).ToArray();
   if(link.Sectors.Length==0)link.Warning+=" No matching native target;motion lists require a nonzero tag.";
   if(link.Family=="Stairs"&&link.Sectors.Length>0){var chain=new List<int>();int start=link.Sectors[0],current=start;while(!chain.Contains(current)){chain.Add(current);var next=map.Walls.FirstOrDefault(w=>GeometryTools.Near(map,w)==current&&GeometryTools.Far(map,w)>=0&&!chain.Contains(GeometryTools.Far(map,w))&&map.Sectors[GeometryTools.Far(map,w)].FloorTexture==map.Sectors[start].FloorTexture);if(next==null)break;current=GeometryTools.Far(map,next);}if(link.Sectors.Length>1)link.Warning+=" Stairs start at the first matching sector;remaining same-tag seeds are ignored.";link.Sectors=chain.ToArray();}
   if(type==9&&link.Sectors.Length>0){int extra=link.Sectors[0]-1;if(extra<0)link.Warning+=" Invalid native donut sector ordering.";else link.Sectors=link.Sectors.Concat(new[]{extra}).Distinct().ToArray();}
   if(link.Family=="Teleport"){link.Destination=map.Things.FindIndex(t=>t.Type==5&&link.Sectors.Contains(GeometryTools.SectorAt(map,new Point(t.X,t.Y))));if(link.Destination<0)link.Warning+=" No teleport destination in matching sectors.";}
   return link;
  }
  public static List<MapActionLink> ReadAll(Map map){return Enumerable.Range(0,map.Walls.Count).Where(i=>map.Walls[i].Type!=0).Select(i=>Read(map,i)).ToList();}
 }
}
