using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Compact draw lists only: pixels remain in the original raw CUT tile banks.
 // First20 bytes are ten native WeaponType/2 directory words. Each populated
 // directory points to six frame words (WeaponFrame/2 byte index). Lists have
 // six-byte tile records: pointer, GSU bank, signed X/Y offsets, native flags;
 // a zero bank terminates a list. Back-to-front order matches OAM priority.
 public static class AutomapWeaponFrameData {
  static int Address(int bank,int pointer,int length,byte[] source){int p=(bank&63)*65536+pointer;Bin.Require(bank>=0x40&&bank<=0x5f&&length>0&&pointer<=65536-length&&p<=source.Length-length,"Weapon layer references tiles or CUT metadata outside ROM.");return p;}
  public static byte[] Build(byte[] source,int address){
   Bin.Require(source!=null&&source.Length>=0x200000&&!RomLayout.SourceBuilt(source)&&address>=0&&address<0x200000,"Weapon layer requires mapped native ROM draw lists.");
   var owner=AdditionalWeaponCatalog.Find(source);var data=new List<byte>(new byte[20]);var shared=new Dictionary<string,int>();
   for(int weapon=0;weapon<10;weapon++){
    var entry=owner==null?null:owner.Project.Entries.FirstOrDefault(e=>e.Slot==weapon);if(weapon>=8&&entry==null)continue;int template=weapon<8?weapon:entry.Program.Template;
    var fields=new int[11];for(int i=0;i<fields.Length;i++)fields[i]=weapon<8?Bin.U16(source,0x1c0000+NativeWeaponGraphicsCode.Sources[i]-0x2000+weapon*2):Bin.U16(source,owner.Payload+AdditionalWeaponModule.Graphics+NativeWeaponGraphicsCode.Table+i*4+(weapon-8)*2);
    Bin.Require(fields[0]>=1&&fields[0]<=6&&fields[10]==WeaponTiles.FrameCount(template)*4,"Weapon layer animation table differs from its native template.");
    int imageBank=fields[2]&255,tileBank=fields[2]>>8,tileBase=Address(tileBank,fields[3],fields[4],source);
    var cut=new WeaponCutData{Images=Bin.Slice(source,Address(imageBank,fields[9],fields[10],source),fields[10]),Chars=Bin.Slice(source,Address(imageBank,fields[7],fields[8],source),fields[8]),Misc=Bin.Slice(source,Address(imageBank,fields[5],fields[6],source),fields[6]),TileCount=fields[4]/32};
    WeaponCutStorage.Validate(source,template,cut,cut.TileCount);int group=data.Count;data.AddRange(new byte[12]);int cursor=0x1c0aa1+fields[1];var offsets=new List<int>();
    for(int frame=0;frame<fields[0];frame++){
     var cells=new List<WeaponTiles.Cell>();bool end=false;for(int image=0;image<8;image++){Bin.Require(cursor>=0x1c0aa1&&cursor<=0x1c0b4b,"Weapon frame list escapes its native table.");int value=Bin.U16(source,cursor);cursor+=2;if(value==65535){end=true;break;}Bin.Require((value&3)==0&&value/4<WeaponTiles.FrameCount(template),"Weapon layer animation references an unknown CUT image.");cells.AddRange(WeaponTiles.Frame(source,template,value/4,cut));}
     Bin.Require(end&&cells.Count>0&&cells.Count<=96,"Weapon layer frame exceeds the native OAM budget.");var list=new List<byte>();foreach(var cell in cells.AsEnumerable().Reverse()){
      int tile=tileBase+cell.Tile*32;Bin.Require(cell.Tile>=0&&cell.Tile<cut.TileCount&&(tile&65535)<=65504,"Weapon layer tile exceeds its raw allocation.");list.Add((byte)tile);list.Add((byte)(tile>>8));list.Add((byte)tileBank);list.Add((byte)(cell.X-128));list.Add((byte)(cell.Y-128));list.Add((byte)cell.Flags);
     }list.AddRange(new byte[6]);string key=Convert.ToBase64String(list.ToArray());int offset;if(!shared.TryGetValue(key,out offset)){offset=data.Count;shared.Add(key,offset);data.AddRange(list);}offsets.Add(offset);
    }
    for(int frame=0;frame<6;frame++){int pointer=address+offsets[frame<offsets.Count?frame:0];data[group+frame*2]=(byte)pointer;data[group+frame*2+1]=(byte)(pointer>>8);}data[weapon*2]=(byte)(address+group);data[weapon*2+1]=(byte)((address+group)>>8);
   }
   Bin.Require(data.Count<=0x200000-address&&(address&65535)+data.Count<=65536,"Weapon layer draw lists exceed their native ROM bank.");return data.ToArray();
  }
 }
}
