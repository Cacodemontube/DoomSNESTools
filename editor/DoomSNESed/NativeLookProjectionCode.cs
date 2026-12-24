using System;
namespace DoomSNESed {
 // Projection foundation only. Input routing, per-frame publication and the
 // complete wall/floor/sky graph must be integrated before exposing mouselook.
 public static class NativeLookProjectionCode {
  public const int Limit=42,Height=144,NativeHorizon=71;
  public static void Validate(int offset){Bin.Require(offset>=-Limit&&offset<=Limit,"Vertical look exceeds the native projection range.");}
  public static void BindHorizon(byte[] code,int at,int register,int offset){
   Validate(offset);Bin.Require(code!=null&&at>=0&&at+2<=code.Length&&register>=0&&register<15&&Bin.Matches(code,at,new byte[]{(byte)(0xa0+register),NativeHorizon}),"Native vertical projection instruction differs from its declared source.");
   code[at+1]=(byte)(NativeHorizon+offset);
  }
  // mkray.c's inverse slope uses two adjacent centre rows, not one row with
  // division by zero. Extend the original table on BOTH sides before slicing.
  public static byte[] BuildSlopeTable(){
   var result=new byte[(Height+2*Limit)*2];
   for(int i=0;i<result.Length/2;i++){int y=i-Limit,distance=y<=NativeHorizon?NativeHorizon+1-y:y-NativeHorizon;Bin.W16(result,i*2,Math.Min(32767,65536/distance));}
   return result;
  }
  public static byte[] BuildSlopeWindow(int offset){Validate(offset);return Bin.Slice(BuildSlopeTable(),(Limit-offset)*2,Height*2);}
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  // Only for the two audited entry BRA/NOP alignment runs. This is not a
  // general dead-code remover: preserve all overlapping operand entries.
  public static byte[] TrimSkippedByte(byte[] source,int pc,int removed){
   Bin.Require(source!=null&&(pc==0xcb46&&removed==26||pc==0xd159&&removed==24)&&removed<source.Length&&source[removed]==0,"Unsupported inline alignment removal.");
   int branch=pc==0xcb46?17:13,first=branch+3;Bin.Require(source[branch]==5&&source[branch+2]==1&&branch+2+(sbyte)source[branch+1]>removed,"Inline alignment is not skipped by its native branch.");for(int i=first;i<=removed;i++)Bin.Require(source[i]==0,"Inline alignment contains live instructions.");
   Func<int,int> moved=offset=>{Bin.Require(offset!=removed,"Native projection enters removed alignment.");return offset-(offset>removed?1:0);};var result=new byte[source.Length-1];Buffer.BlockCopy(source,0,result,0,removed);Buffer.BlockCopy(source,removed+1,result,removed,source.Length-removed-1);
   for(int p=0;p<source.Length;){int op=source[p],size=Length(op);Bin.Require(p+size<=source.Length&&!(p<removed&&p+size>removed),"Partial compact projection instruction.");if(p==removed){Bin.Require(size==1,"Removed alignment is an operand.");p++;continue;}int at=moved(p);
    if(op>=5&&op<=15){int target=p+2+(sbyte)source[p+1];Bin.Require(target>=0&&target<source.Length,"Compact projection branch leaves graph.");int delta=moved(target)-at-2;Bin.Require(delta>=-128&&delta<=127,"Compact projection branch exceeds range.");result[at+1]=(byte)delta;}
    else if(op==0xfb||op==0xfd||op==0xff){int target=Bin.U16(source,p+1)-pc;if(target>=0&&target<source.Length)Bin.W16(result,at+1,pc+moved(target));}p+=size;
   }return result;
  }
  // Replace only declared IBT projection centres with flag-preserving LMS
  // loads. The caller must own/publish the short-page word before rendering.
  // These three audited graphs use FB/FD/FF for internal code addresses;
  // arbitrary GSU programs cannot use this narrowly scoped relocation rule.
  public static byte[] Dynamic(byte[] source,int pc,int horizonWord,params int[] sites){
   Bin.Require(source!=null&&sites!=null&&sites.Length>0&&pc>=0&&pc<=65535&&source.Length<=65536-pc-sites.Length&&horizonWord>=0&&horizonWord<=510&&(horizonWord&1)==0,"Invalid dynamic native projection layout.");
   var selected=new System.Collections.Generic.HashSet<int>(sites);Bin.Require(selected.Count==sites.Length,"Duplicate native projection site.");
   var moved=new int[source.Length+1];var boundary=new bool[source.Length+1];int extra=0;
   for(int p=0;p<source.Length;){int size=Length(source[p]);Bin.Require(p+size<=source.Length,"Partial native projection instruction.");boundary[p]=true;
    bool replace=selected.Contains(p);if(replace){Bin.Require(source[p]>=0xa0&&source[p]<=0xae&&source[p+1]==NativeHorizon,"Unmapped dynamic native projection centre.");}
    for(int i=0;i<size;i++)moved[p+i]=p+i+extra;if(replace)extra++;p+=size;
   }
   boundary[source.Length]=true;moved[source.Length]=source.Length+extra;foreach(int site in sites)Bin.Require(site>=0&&site<source.Length&&boundary[site],"Native projection site is not an instruction boundary.");
   var result=new byte[source.Length+extra];
   for(int p=0;p<source.Length;){int op=source[p],size=Length(op),at=moved[p];
    if(selected.Contains(p)){result[at]=0x3d;result[at+1]=(byte)op;result[at+2]=(byte)(horizonWord/2);}
    else {
     Buffer.BlockCopy(source,p,result,at,size);
     if(op>=5&&op<=15){int target=p+2+(sbyte)source[p+1];Bin.Require(target>=0&&target<source.Length&&!selected.Contains(target-1),"Native projection branch leaves its graph or enters a replaced operand.");int delta=moved[target]-at-2;Bin.Require(delta>=-128&&delta<=127,"Dynamic native projection branch exceeds range.");result[at+1]=(byte)delta;}
     else if(op==0xfb||op==0xfd||op==0xff){int target=Bin.U16(source,p+1)-pc;if(target>=0&&target<source.Length){
      // The audited native graphs intentionally reuse operand bytes as entry
      // instructions. Preserve those overlapping entries byte-for-byte; only
      // a replaced horizon operand would lose its original interpretation.
      Bin.Require(!selected.Contains(target-1),"Native projection code address enters a replaced operand.");Bin.W16(result,at+1,pc+moved[target]);}}
    }
    p+=size;
   }
   return result;
  }
 }
}
