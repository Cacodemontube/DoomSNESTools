using System;using System.Linq;using System.Drawing;using System.Collections.Generic;
namespace DoomSNESed {
 public static class WeaponRecut {
  sealed class Block {public int X,Y;public Color[] Colors=new Color[64];}
  static byte[] Tile(byte[] master,int width,int tile){var data=new byte[64];for(int y=0;y<8;y++)for(int x=0;x<8;x++)data[y*8+x]=master[(tile/(width/8)*8+y)*width+tile%(width/8)*8+x];return data;}
  static void Store(byte[] master,int width,int tile,byte[] pixels){for(int y=0;y<8;y++)for(int x=0;x<8;x++)master[(tile/(width/8)*8+y)*width+tile%(width/8)*8+x]=pixels[y*8+x];}
  public static GraphicReplacement Import(Rom rom,NativeGraphic asset,int frame,GraphicReplacement staged,Bitmap image){
   Bin.Require(image.Width==320&&image.Height==256,"Recutting requires a320 x256image.");int weapon=asset.Screen-11;Bin.Require(weapon>=0&&weapon<8&&frame>=0&&frame<WeaponTiles.FrameCount(weapon),"Unknown weapon image.");
   var colors=new Color[320*256];Color background=image.GetPixel(0,0);for(int y=0;y<256;y++)for(int x=0;x<320;x++){var c=image.GetPixel(x,y);if(c.A<128||background.A>=128&&c.ToArgb()==background.ToArgb())c=Color.Transparent;colors[y*320+x]=c;}
   List<Block> blocks=null;
   for(int phaseY=0;phaseY<8;phaseY++)for(int phaseX=0;phaseX<8;phaseX++){
    var trial=new Dictionary<int,Block>();bool valid=true;
    for(int y=0;y<256&&valid;y++)for(int x=0;x<320;x++)if(colors[y*320+x].A>=128){int bx=(int)Math.Floor((x-phaseX)/8.0)*8+phaseX,by=(int)Math.Floor((y-phaseY)/8.0)*8+phaseY;if(bx<0||bx>255||by<0||by>248){valid=false;break;}int key=by*320+bx;Block block;if(!trial.TryGetValue(key,out block)){block=new Block{X=bx,Y=by};trial.Add(key,block);}block.Colors[(y-by)*8+x-bx]=colors[y*320+x];}
    if(valid&&(blocks==null||trial.Count<blocks.Count))blocks=trial.Values.OrderBy(b=>b.Y).ThenBy(b=>b.X).ToList();
   }
   Bin.Require(blocks!=null,"Artwork exceeds native signed OAM coordinates. Keep it within the original CUT positioning range (tile origins0..255,0..248).");if(blocks.Count==0)blocks.Add(new Block{X=128,Y=128});
   var cut=staged==null?null:staged.WeaponCut;var frames=Enumerable.Range(0,WeaponTiles.FrameCount(weapon)).Select(f=>WeaponTiles.Frame(rom.Bytes,weapon,f,cut)).ToArray();
   var master=staged==null?HudAssets.Pixels(HudAssets.Data(rom.Bytes,asset.Screen),asset.Width,asset.Height):(byte[])staged.Pixels.Clone();int originalTileCount=staged!=null&&staged.WeaponCut!=null&&staged.WeaponCut.TileCount>0?staged.WeaponCut.TileCount:WeaponCutStorage.Length(rom.Bytes,weapon,3)/32;int tileCount=224;Array.Resize(ref master,128*112);
   var protectedTiles=new HashSet<int>(frames.Where((v,f)=>f!=frame).SelectMany(c=>c).Select(c=>c.Tile));var free=new HashSet<int>(Enumerable.Range(0,tileCount).Where(t=>!protectedTiles.Contains(t)));
   var tilePixels=Enumerable.Range(0,tileCount).Select(t=>Tile(master,asset.Width,t)).ToArray();var palette=Enumerable.Range(128,128).Select(i=>AssetPreview.Palette(rom,i)).ToArray();var cells=new List<WeaponTiles.Cell>();int baseFlags=frames[frame][0].Flags&0x31;
   foreach(var block in blocks){int bestPalette=0;long bestError=long.MaxValue;byte[] bestPixels=null;
    for(int p=0;p<8;p++){long error=0;var pixels=new byte[64];for(int i=0;i<64;i++){Color c=block.Colors[i];if(c.A<128)continue;int best=int.MaxValue,index=1;for(int k=1;k<16;k++){Color q=palette[p*16+k];int d=(c.R-q.R)*(c.R-q.R)+(c.G-q.G)*(c.G-q.G)+(c.B-q.B)*(c.B-q.B);if(d<best){best=d;index=k;}}pixels[i]=(byte)index;error+=best;}if(error<bestError){bestError=error;bestPalette=p;bestPixels=pixels;}}
    int tile=-1,flip=0;for(int t=0;t<tileCount&&tile<0;t++)for(int f=0;f<4;f++){bool same=true;for(int y=0;y<8&&same;y++)for(int x=0;x<8;x++)if(bestPixels[y*8+x]!=tilePixels[t][((f&2)!=0?7-y:y)*8+((f&1)!=0?7-x:x)]){same=false;break;}if(same){tile=t;flip=f;break;}}
    if(tile<0){Bin.Require(free.Count>0,"Recut needs more unique tiles than this weapon's native "+tileCount+"-tile budget. Simplify the image or reuse colors/details; other animation images are preserved.");tile=free.Min();tilePixels[tile]=bestPixels;Store(master,asset.Width,tile,bestPixels);}
    free.Remove(tile);cells.Add(new WeaponTiles.Cell{Tile=tile,X=block.X,Y=block.Y,Palette=128+bestPalette*16,FlipX=(flip&1)!=0,FlipY=(flip&2)!=0,Flags=baseFlags|(bestPalette<<1)|((flip&1)!=0?64:0)|((flip&2)!=0?128:0)});
   }
   frames[frame]=cells.ToArray();var chars=new List<byte>();var misc=new List<byte>();var images=new byte[frames.Length*4];var sequences=new Dictionary<string,int>();
   for(int f=0;f<frames.Length;f++){
    var list=frames[f];string key=string.Join(",",list.Select(c=>c.Tile));int at;if(!sequences.TryGetValue(key,out at)){at=chars.Count;sequences.Add(key,at);int last=0;
     for(int p=0;p<list.Length;){int value=list[p].Tile,count=1;if(value==0){while(count<4&&p+count<list.Length&&list[p+count].Tile==0)count++;chars.Add((byte)(0xf8+count-1));}
      else if(value==last){while(count<8&&p+count<list.Length&&list[p+count].Tile==value)count++;chars.Add((byte)(0xf0+count-1));}
      else if(value==last+1){while(count<16&&p+count<list.Length&&list[p+count].Tile==value+count)count++;chars.Add((byte)(0xe0+count-1));last+=count;}
      else{chars.Add((byte)(value>>8));chars.Add((byte)value);last=value;}p+=count;
     }
    }
    Bin.W16(images,f*4,at);Bin.W16(images,f*4+2,misc.Count);misc.Add((byte)list.Length);foreach(var cell in list){misc.Add((byte)cell.Flags);misc.Add(unchecked((byte)(cell.X-128)));misc.Add(unchecked((byte)(cell.Y-128)));}
   }
   int finalTiles=Math.Max(originalTileCount,frames.SelectMany(c=>c).Max(c=>c.Tile)+1),finalHeight=((finalTiles+15)/16)*8;Array.Resize(ref master,128*finalHeight);var result=new GraphicReplacement{Screen=asset.Screen,Id=asset.Id,Width=asset.Width,Height=finalHeight,Pixels=master,WeaponCut=new WeaponCutData{Images=images,Chars=chars.ToArray(),Misc=misc.ToArray(),TileCount=finalTiles}};WeaponCutStorage.Validate(rom.Bytes,weapon,result.WeaponCut,tileCount);
   // Decode our output instead of trusting the writer's character opcodes.
   for(int f=0;f<frames.Length;f++){var decoded=WeaponTiles.Frame(rom.Bytes,weapon,f,result.WeaponCut);Bin.Require(decoded.Length==frames[f].Length&&decoded.Select(c=>c.Tile).SequenceEqual(frames[f].Select(c=>c.Tile)),"Recut character stream failed independent decoding.");}
   return result;
  }
 }
}
