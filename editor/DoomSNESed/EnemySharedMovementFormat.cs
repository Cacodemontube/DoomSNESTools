using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Text;
namespace DoomSNESed {
 // Owned compact movement format. GSU enemies
 // already use independent table pointers, so equal normal/Nightmare pairs
 // can share one unchanged64-byte table.
 public static class EnemySharedMovementFormat {
  public const int FooterSize=32,TableSize=64;
  static readonly byte[] magic=Encoding.ASCII.GetBytes("DSTMOV01");
  static void VerifyTable(byte[] table){for(int skill=0;skill<2;skill++){int speed=table[skill*32];Bin.Require(speed<=127&&table.Skip(skill*32).Take(32).SequenceEqual(EnemyEngine.Velocities(speed)),"Shared movement vectors differ from their native speed.");}}
  public static byte[] Build(byte[] tables){
   Bin.Require(tables!=null&&tables.Length==9*TableSize,"Expected nine enemy movement tables.");var unique=new List<byte[]>();var map=new int[9];
   for(int i=0;i<9;i++){byte[] table=tables.Skip(i*TableSize).Take(TableSize).ToArray();VerifyTable(table);int index=unique.FindIndex(t=>t.SequenceEqual(table));if(index<0){index=unique.Count;unique.Add(table);}map[i]=index;}
   byte[] body=new byte[unique.Count*TableSize+FooterSize];for(int i=0;i<unique.Count;i++)Buffer.BlockCopy(unique[i],0,body,i*TableSize,TableSize);int footer=unique.Count*TableSize;Buffer.BlockCopy(magic,0,body,footer,magic.Length);body[footer+8]=(byte)unique.Count;for(int i=0;i<9;i++)body[footer+9+i]=(byte)map[i];return body;
  }
  public static int[] Offsets(byte[] body){
   Bin.Require(body!=null&&body.Length>=96&&body.Length<=608&&(body.Length-FooterSize)%TableSize==0,"Invalid shared movement body size.");int footer=body.Length-FooterSize,count=footer/TableSize;
   Bin.Require(Bin.Matches(body,footer,magic)&&body[footer+8]==count,"Invalid shared movement metadata.");
   var tables=new byte[9*TableSize];var offsets=new int[9];for(int i=0;i<9;i++){int index=body[footer+9+i];Bin.Require(index<count,"Shared movement index exceeds its allocation.");offsets[i]=index*TableSize;Buffer.BlockCopy(body,offsets[i],tables,i*TableSize,TableSize);}
   Bin.Require(body.SequenceEqual(Build(tables)),"Shared movement differs from its exact canonical tables and mapping.");return offsets;
  }
  public static byte[] Expand(byte[] body){int[] offsets=Offsets(body);byte[] tables=new byte[9*TableSize];for(int i=0;i<9;i++)Buffer.BlockCopy(body,offsets[i],tables,i*TableSize,TableSize);return tables;}
  public static bool SavesSpace(byte[] body){Offsets(body);return body.Length<9*TableSize;}
 }
}
