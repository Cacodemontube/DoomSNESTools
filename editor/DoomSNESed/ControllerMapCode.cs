using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Historical menu-only prototype: not installed or used for gameplay.
 // Its Masks/Identity/Validate helpers are shared by ControllerPollCode, the
 // active mapper. Keep the prototype executable separate from live ownership.
 public static class ControllerMapCode {
  public const int Kind=50,Size=512,Table=488,Hook=0x1c0810;
  public static readonly int[] Masks={0x8000,0x4000,0x2000,0x1000,0x0800,0x0400,0x0200,0x0100,0x0080,0x0040,0x0020,0x0010};
  public static readonly byte[] Native={0xf4,0x0e,0x08,0xf4,0x13,0x09};
  public static int[] Identity(){return Enumerable.Range(1,12).ToArray();}
  public static void Validate(int[] map){Bin.Require(map!=null&&map.Length==12&&map.All(v=>v>=0&&v<=12),"Choose a SNES controller button, or Disabled, for each action.");}
  static void CallNative(TitleMenuInputCode.Code code,int pc,int routine){int resume=pc+code.Bytes.Count+11;code.Emit(0x4b);code.Word(0xf4,resume-1);code.Word(0xf4,0x080e);code.Emit(0x5c,(byte)routine,(byte)(routine>>8),0x5c);}
  public static byte[] Build(int payload,int[] map){Validate(map);int pc=payload&65535;Bin.Require(payload>=0&&pc+Size<=65536,"Controller input helper crosses a CPU bank.");var code=new TitleMenuInputCode.Code(pc);CallNative(code,pc,0x0816);
   if(!map.SequenceEqual(Identity())){code.Word(0xad,0x06b3);code.Word(0x29,255);code.If(0xd0,"convert");code.Word(0xae,0x06b1);code.Word(0xa0,0);for(int i=0;i<12;i++){if(map[i]==0)continue;code.Emit(0x8a);code.Word(0x89,Masks[map[i]-1]);code.If(0xf0,"next"+i);code.Emit(0x98);code.Word(0x09,Masks[i]);code.Emit(0xa8);code.Mark("next"+i);}code.Emit(0x98);code.Word(0x8d,0x06b1);code.Mark("convert");}
   CallNative(code,pc,0x0914);code.Emit(0x6b);code.Finish();Bin.Require(code.Bytes.Count<=Table,"Controller mapping exceeds its helper allocation.");while(code.Bytes.Count<Table)code.Emit(0xea);code.Bytes.AddRange(map.Select(v=>(byte)v));while(code.Bytes.Count<Size)code.Emit(0xea);return code.Bytes.ToArray();
  }
  public static byte[] Bridge(int payload){Bin.Require(payload>=0&&payload+Size<=0x200000,"Controller input helper is outside native ROM.");int address=payload+0x400000;return new[]{(byte)0x5c,(byte)address,(byte)(address>>8),(byte)(address>>16),(byte)0xea,(byte)0xea};}
  public static int[] Read(byte[] data,int payload){Bin.Require(payload>=0&&payload+Size<=data.Length,"Truncated controller mapping.");var map=Enumerable.Range(0,12).Select(i=>(int)data[payload+Table+i]).ToArray();Validate(map);return map;}
  public static EngineBlob Find(byte[] rom){if(rom==null||rom.Length<0x200000||Bin.Matches(rom,Hook,Native))return null;Bin.Require(rom[Hook]==0x5c&&rom[Hook+3]>=0x40&&rom[Hook+3]<=0x5f,"Unsupported native input entry; controller remapping was not installed.");int payload=Bin.U16(rom,Hook+1)+(rom[Hook+3]-0x40)*65536,address=payload-16;Bin.Require(address>=0&&(payload&65535)+Size<=65536&&payload+Size<=rom.Length,"Invalid controller input allocation.");var data=EngineStorage.Wrap(Build(payload,Read(rom,payload)),Kind,address>>16);Bin.Require(Bin.Matches(rom,address,data)&&Bin.Matches(rom,Hook,Bridge(payload)),"Controller input helper ownership or code was changed.");return new EngineBlob{Kind=Kind,RequiredBank=31,InitialAddress=address,Data=data,Pointers=new[]{Hook+1}};}
  internal static int Rebase(EngineBlob blob,Rom source,byte[] target,int address){int payload=address<0x200000?address+16:0x1f0010;var data=EngineStorage.Wrap(Build(payload,Read(blob.Data,16)),Kind,payload>>16);Buffer.BlockCopy(data,0,blob.Data,0,data.Length);Buffer.BlockCopy(data,0,target,address,data.Length);var bridge=Bridge(payload);int changed=0;for(int i=0;i<bridge.Length;i++){if(source.Bytes[Hook+i]!=bridge[i])changed++;target[Hook+i]=bridge[i];}return changed;}
 }
}
