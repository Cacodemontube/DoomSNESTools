using System;
using System.Collections.Generic;
namespace DoomSNESed {
 // Unregistered source-derived high-detail program. Banks must be reserved by
 // the caller; this builder never patches an input ROM or enables a UI profile.
 public sealed class RendererSessionBlock {
  public readonly int Bank,PC;readonly byte[] code;
  internal RendererSessionBlock(int bank,int pc,byte[] bytes){Bank=bank;PC=pc;code=(byte[])bytes.Clone();}
  public byte[] Code{get{return (byte[])code.Clone();}}
  public int Length{get{return code.Length;}}
 }
 public sealed class RendererSessionProgram {
  public readonly int GeometryBank,DrawingBank;public readonly bool CompactStrips;readonly RendererSessionBlock[] blocks;readonly Func<int,int> drawingAddress;
  public const int FirstEntry=0x9000,SecondEntry=0x9400,ThirdEntry=0x9480,DrawEntry=0x9500;
  public RendererSessionBlock[] Blocks{get{return (RendererSessionBlock[])blocks.Clone();}}
  RendererSessionProgram(int geometry,int drawing,List<RendererSessionBlock> code,Func<int,int> address,bool compactStrips=false){CompactStrips=compactStrips;GeometryBank=geometry;DrawingBank=drawing;blocks=code.ToArray();drawingAddress=address;}
  public int DrawingAddress(int originalPC){return drawingAddress(originalPC);}
  // Floor ranges depend on the prewall clip zones, not on the emitted wall
  // plots. Trace them first so the wall arena starts after actual floor data
  // instead of reserving all forty floor records in every strip.
  internal RendererSessionProgram WithViewPasses(int pc){
   return new RendererSessionProgram(GeometryBank,DrawingBank,PwadHighViews.Build(this,pc),drawingAddress,CompactStrips);
  }
  internal RendererSessionProgram WithVisibilityGuard(int pc,bool legacySky=false){
   return new RendererSessionProgram(GeometryBank,DrawingBank,PwadVisibility.High(this,pc,legacySky),drawingAddress,CompactStrips);
  }
  internal RendererSessionProgram WithAdaptiveStrips(int pc,bool guarded=false){
   return new RendererSessionProgram(GeometryBank,DrawingBank,RendererAdaptiveStrips.Build(this,pc,guarded),drawingAddress,CompactStrips);
  }
  public RendererSessionProgram WithDynamicWallArena(bool enabled){
   if(!enabled)return this;var code=new List<RendererSessionBlock>();var m=EngineRamLayout.HighDetailPrototype;var w=RendererWorkspaceLayout.HighDetailSessionPrototype;
   int pre=DrawingAddress(0x8000),floors=DrawingAddress(0x6400),walls=DrawingAddress(0x6200),images=DrawingAddress(0x7400),colours=DrawingAddress(0x2000),rectangles=DrawingAddress(0xc000);int changed=0;
   foreach(var block in blocks){byte[] b=block.Code;if(block.Bank==DrawingBank){
    if(block.PC==pre){int at=0x4997-RendererPreWallsCode.RetailHook;Bin.Require(b[at]==0xf0&&Bin.U16(b,at+1)==walls,"Unknown prewall allocation continuation.");Bin.W16(b,at+1,floors);changed++;}
    else if(block.PC==floors){var needle=new byte[]{0xf0,(byte)colours,(byte)(colours>>8),0xa8,(byte)DrawingBank,0x3d,0x98,1};int found=-1;for(int p=0;p<=b.Length-needle.Length;p++)if(Bin.Matches(b,p,needle)){Bin.Require(found<0,"Ambiguous floor continuation.");found=p;}Bin.Require(found>=0,"Unknown early floor continuation.");Bin.W16(b,found+1,walls);changed++;}
    else if(block.PC==walls){Bin.Require(Bin.Matches(b,14,new byte[]{0xf9,(byte)w.Walls,(byte)(w.Walls>>8)}),"Unknown wall arena initializer.");Buffer.BlockCopy(m.WordInstruction(false,9,"TRFloorsEnd"),0,b,14,3);changed++;}
    else if(block.PC==images){Bin.Require(b[1]==0xf0&&Bin.U16(b,2)==floors,"Unknown image continuation.");Bin.W16(b,2,colours);changed++;}
    else if(block.PC==rectangles){int found=-1;var needle=new byte[]{0xf2,(byte)w.Walls,(byte)(w.Walls>>8)};for(int p=0;p<=b.Length-needle.Length;p++)if(Bin.Matches(b,p,needle)){Bin.Require(found<0,"Ambiguous rectangle arena bound.");found=p;}Bin.Require(found>=0,"Unknown rectangle arena bound.");Buffer.BlockCopy(m.WordInstruction(false,2,"TRFloorsEnd"),0,b,found,3);changed++;}
   }code.Add(new RendererSessionBlock(block.Bank,block.PC,b));}
   Bin.Require(changed==5,"Dynamic wall arena requires the bounded-floor renderer graph.");return new RendererSessionProgram(GeometryBank,DrawingBank,code,drawingAddress,CompactStrips);
  }
  internal RendererSessionProgram WithMapProjection(byte[] rom){
   int address=PwadProjection.Address(rom);
   if(address==0)return this;
   int segments=DrawingAddress(0x1800),objects=DrawingAddress(0x7c00),walls=DrawingAddress(0x8000);
   var code=new List<RendererSessionBlock>(blocks);int changed=0;
   for(int i=0;i<code.Count;i++){
    var block=code[i];if(block.Bank!=DrawingBank)continue;
    int hook=block.PC==segments?RendererSegmentProjectionCode.RetailHook:
             block.PC==objects?RendererObjectProducerCode.RetailHook:
             block.PC==walls?RendererPreWallsCode.RetailHook:-1;
    if(hook<0)continue;
    byte[] data=block.Code;PwadProjection.Bind(data,0,hook,address);
    code[i]=new RendererSessionBlock(block.Bank,block.PC,data);changed++;
   }
   Bin.Require(changed==3,"Missing extended projection blocks in high detail.");
   return new RendererSessionProgram(GeometryBank,DrawingBank,code,drawingAddress,CompactStrips);
  }
  public RendererSessionProgram WithSpriteDirectory(SpriteCatalogDirectory directory){
   if(directory==null)return this;int producer=DrawingAddress(0x7c00),images=DrawingAddress(0x7400);bool foundProducer=false,foundImages=false;var code=new List<RendererSessionBlock>(blocks);
   for(int i=0;i<code.Count;i++){var block=code[i];if(block.Bank!=DrawingBank)continue;byte[] bytes=null;
    if(block.PC==producer){bytes=SpriteCatalogBindings.Producer(block.Code,directory);foundProducer=true;}
    else if(block.PC==images){bytes=SpriteCatalogBindings.Images(block.Code,directory);foundImages=true;}
    if(bytes!=null)code[i]=new RendererSessionBlock(block.Bank,block.PC,bytes);
   }
   Bin.Require(foundProducer&&foundImages,"Renderer sprite producer/image pass was not found.");return new RendererSessionProgram(GeometryBank,DrawingBank,code,drawingAddress,CompactStrips);
  }
  public RendererSessionProgram WithObjectDefinitions(int objects){
   int entry=DrawingAddress(0x7300),index=Array.FindIndex(blocks,b=>b.Bank==DrawingBank&&b.PC==entry);Bin.Require(index>=0,"Renderer object colour pass was not found.");
   var original=blocks[index];byte[] before=original.Code,after=RendererObjectColoursCode.WithObjectDefinitions(before,objects);bool same=true;for(int i=0;i<before.Length;i++)if(before[i]!=after[i]){same=false;break;}if(same)return this;
   // Blocks expose copies of their bytes and are immutable. Reuse unchanged
   // blocks instead of cloning the entire renderer for this three-byte edit.
   var code=new List<RendererSessionBlock>(blocks);code[index]=new RendererSessionBlock(original.Bank,original.PC,after);return new RendererSessionProgram(GeometryBank,DrawingBank,code,drawingAddress,CompactStrips);
  }
  public RendererSessionProgram WithLegacyObjectList(bool enabled){
   if(!enabled)return this;
   int entry=DrawingAddress(0x7c00);var code=new List<RendererSessionBlock>();bool found=false;
   foreach(var block in blocks){byte[] bytes=block.Code;
    if(block.Bank==DrawingBank&&block.PC==entry){
     bytes=SuperFxRevisionCode.LegacyObjectList(bytes,block.PC,0x47e4-RendererObjectProducerCode.RetailHook);
     foreach(var other in blocks)if(other!=block&&other.Bank==block.Bank)
      Bin.Require(other.PC>=block.PC+bytes.Length||other.PC+other.Length<=block.PC,"Legacy object list exceeds renderer alignment padding.");
     found=true;
    }code.Add(new RendererSessionBlock(block.Bank,block.PC,bytes));
   }
   Bin.Require(found,"Renderer object producer was not found.");return new RendererSessionProgram(GeometryBank,DrawingBank,code,drawingAddress,CompactStrips);
  }
  public RendererSessionProgram WithHighDetail(bool enabled){
   int[] virtualGates={RendererAutomapGateCode.FirstGate,RendererAutomapGateCode.SecondGate,RendererAutomapGateCode.ThirdGate,RendererAutomapGateCode.DrawAGate,RendererAutomapGateCode.DrawBGate,RendererAutomapGateCode.DrawCGate};var gates=new Dictionary<int,int>();for(int i=0;i<virtualGates.Length;i++)gates.Add(DrawingAddress(virtualGates[i]),i==0?9:i<3?13:15);var code=new List<RendererSessionBlock>();
   foreach(var block in blocks){byte[] bytes=block.Code;int displacement;if(block.Bank==DrawingBank&&gates.TryGetValue(block.PC,out displacement)){Bin.Require(bytes[3]==0xe0,"Unknown renderer detail gate.");bytes[4]=(byte)(enabled?0x0b:1);bytes[5]=(byte)(enabled?displacement:1);bytes[6]=1;}code.Add(new RendererSessionBlock(block.Bank,block.PC,bytes));}
   return new RendererSessionProgram(GeometryBank,DrawingBank,code,drawingAddress,CompactStrips);
  }
  public RendererSessionProgram WithAlwaysOverlay(bool enabled){
   if(!enabled)return this;int[] gates={RendererAutomapGateCode.FirstGate,RendererAutomapGateCode.SecondGate,RendererAutomapGateCode.ThirdGate,RendererAutomapGateCode.DrawAGate,RendererAutomapGateCode.DrawBGate,RendererAutomapGateCode.DrawCGate};int[] maps={0xe9d7,0xe9ce,0xe9c5};var code=new List<RendererSessionBlock>();foreach(var block in blocks){byte[] bytes=block.Code;if(block.Bank==DrawingBank){int gate=Array.FindIndex(gates,g=>DrawingAddress(g)==block.PC);if(gate>=0){var b=new List<byte>();if(gate>=3){int min=(gate-3)*36,max=min+36;b.AddRange(new byte[]{0xf0,(byte)min,0});b.AddRange(EngineRamLayout.Retail.WordInstruction(true,0,"RLMinPixX"));b.AddRange(new byte[]{0xf0,(byte)max,0});b.AddRange(EngineRamLayout.Retail.WordInstruction(true,0,"RLMaxPixX"));}int target=gate==0?FirstEntry:gate==1?SecondEntry:gate==2?ThirdEntry:DrawEntry;int continuation=gate<3?0xc833:maps[gate-3];b.AddRange(new byte[]{0xf3,(byte)continuation,(byte)(continuation>>8),0xff,(byte)DrawingAddress(target),(byte)(DrawingAddress(target)>>8),1});Bin.Require(b.Count<=bytes.Length,"Overlay gate exceeds existing reservation.");while(b.Count<bytes.Length)b.Add(1);bytes=b.ToArray();}else if(CompactStrips?block.PC==DrawingAddress(0x7b00):block.PC==DrawingAddress(0x7a00)||block.PC==DrawingAddress(0x7a40)||block.PC==DrawingAddress(0x7a80)){int at=CompactStrips?0:6;Bin.Require(bytes[at]==0x3d&&bytes[at+1]==0xa0,"Unknown strip mode load.");bytes[at]=0xf0;bytes[at+1]=bytes[at+2]=0;}}code.Add(new RendererSessionBlock(block.Bank,block.PC,bytes));}return new RendererSessionProgram(GeometryBank,DrawingBank,code,drawingAddress,CompactStrips);
  }  public RendererSessionProgram WithToggledOverlay(bool enabled){
   if(!enabled)return this;int[] gates={RendererAutomapGateCode.FirstGate,RendererAutomapGateCode.SecondGate,RendererAutomapGateCode.ThirdGate,RendererAutomapGateCode.DrawAGate,RendererAutomapGateCode.DrawBGate,RendererAutomapGateCode.DrawCGate};int[] maps={0xe9d7,0xe9ce,0xe9c5},misc={0xe50d,0xe528,0xe549};var code=new List<RendererSessionBlock>();foreach(var block in blocks){byte[] bytes=block.Code;if(block.Bank==DrawingBank){int gate=Array.FindIndex(gates,g=>DrawingAddress(g)==block.PC);if(gate>=0){var b=new List<byte>();if(gate>=3){int strip=gate-3,min=strip*36,max=min+36;b.AddRange(new byte[]{0xa0,(byte)min});b.AddRange(EngineRamLayout.Retail.WordInstruction(true,0,"RLMinPixX"));b.AddRange(new byte[]{0xa0,(byte)max});b.AddRange(EngineRamLayout.Retail.WordInstruction(true,0,"RLMaxPixX"));b.AddRange(EngineRamLayout.Retail.WordInstruction(false,0,"AutoMapMode"));b.AddRange(new byte[]{0xe0,0xf3,(byte)misc[strip],(byte)(misc[strip]>>8),0x0b,4,1,0xf3,(byte)maps[strip],(byte)(maps[strip]>>8)});}else b.AddRange(new byte[]{0xf3,0x33,0xc8});int target=gate==0?FirstEntry:gate==1?SecondEntry:gate==2?ThirdEntry:DrawEntry;b.AddRange(new byte[]{0xff,(byte)DrawingAddress(target),(byte)(DrawingAddress(target)>>8),1});Bin.Require(b.Count<=bytes.Length,"Toggled overlay gate exceeds reservation.");while(b.Count<bytes.Length)b.Add(1);bytes=b.ToArray();}else if(CompactStrips?block.PC==DrawingAddress(0x7b00):block.PC==DrawingAddress(0x7a00)||block.PC==DrawingAddress(0x7a40)||block.PC==DrawingAddress(0x7a80)){int at=CompactStrips?0:6;Bin.Require(bytes[at]==0x3d&&bytes[at+1]==0xa0,"Unknown strip mode load.");bytes[at]=0xf0;bytes[at+1]=bytes[at+2]=0;}}code.Add(new RendererSessionBlock(block.Bank,block.PC,bytes));}return new RendererSessionProgram(GeometryBank,DrawingBank,code,drawingAddress,CompactStrips);
  }
  static byte[] PhaseStrip(int pc,int strip,RendererWorkspaceLayout workspace,EngineRamLayout symbols,int nextPC,int bank){
   var code=new List<byte>(new byte[]{0xf1,0x33,0xc8,0x3e,0xa1,0xfe});code.AddRange(RendererStripSetupCode.Build(pc+6,strip,workspace,symbols,nextPC,bank));return code.ToArray();
  }
  static byte[] FirstCopy(int pc,RendererWorkspaceLayout workspace,int continuation,int inputs,bool track=false,int latch=-1){
   byte[] body=RendererContextCode.BuildCopy(pc,0,workspace.OriginalContext,pc+19);var code=new List<byte>();for(int i=0;i<body.Length-4;i++)code.Add(body[i]);if(track)code.AddRange(new byte[]{0xa0,3,0x3e,0xa0,0xff});if(latch>=0)code.AddRange(InputCall(pc+code.Count+7,latch));code.AddRange(InputCall(continuation,inputs));return code.ToArray();
  }
  static byte[] InputCall(int continuation,int inputs){return new byte[]{0xfb,(byte)continuation,(byte)(continuation>>8),0xff,(byte)inputs,(byte)(inputs>>8),1};}
  public static RendererSessionProgram Build(int geometryBank,int drawingBank){return Build(geometryBank,drawingBank,false,null,null);}
  public static RendererSessionProgram BuildPhased(int geometryBank,int drawingBank){return Build(geometryBank,drawingBank,true,null,null);}
  // Development graph: caller owns the horizon cell and CPU publication.
  // Packing must include the extra LMS/sky bytes before resolving addresses.
  public static RendererSessionProgram BuildLookPhased(int geometryBank,int drawingBank,int horizonWord,bool boundedFloors=false,bool compactStrips=false){return Build(geometryBank,drawingBank,true,null,null,boundedFloors,compactStrips,horizonWord);}
  // Compact native code in a caller-reserved supported bank. Reservation and
  // existing-asset ownership are deliberately separate from code placement.
  public static RendererSessionProgram BuildPacked(int bank,int start){
   Bin.Require(bank>=0x40&&bank<=0x5f&&start>=0&&start<65536&&(start&1)==0,"Invalid packed renderer reservation.");
   RendererSessionProgram seed=BuildPhased(0x5e,0x5f);var locations=new Dictionary<int,int>();int cursor=start;
   foreach(var block in seed.blocks){cursor=(cursor+1)&~1;Bin.Require(cursor+block.Length<=65536,"Packed renderer exceeds its reserved bank.");locations.Add((block.Bank<<16)|block.PC,cursor);cursor+=block.Length;}
   Func<int,int,int> translate=(oldBank,pc)=>{foreach(var block in seed.blocks)if(block.Bank==oldBank&&pc>=block.PC&&pc<block.PC+block.Length)return locations[(oldBank<<16)|block.PC]+pc-block.PC;throw new InvalidOperationException("Unknown renderer code address: "+oldBank.ToString("x")+":"+pc.ToString("x"));};
   return Build(bank,bank,true,p=>translate(0x5f,p),p=>translate(0x5e,p));
  }
  public static RendererSessionProgram BuildPackedPair(int geometryBank,int geometryStart,int drawingBank,int drawingStart,bool boundedFloors=false,bool compactStrips=false,int horizonWord=-1){return BuildPackedPair(geometryBank,geometryStart,drawingBank,drawingStart,boundedFloors,compactStrips,horizonWord,false);}
  public static RendererSessionProgram BuildPackedPair(int geometryBank,int geometryStart,int drawingBank,int drawingStart,bool boundedFloors,bool compactStrips,int horizonWord,bool frameLatch){return BuildPackedPairCore(geometryBank,geometryStart,drawingBank,drawingStart,boundedFloors,compactStrips,horizonWord,frameLatch,-1);}
  public static RendererSessionProgram BuildSharedPair(int geometryBank,int geometryStart,int drawingBank,int drawingStart,int sharedTable){Bin.Require(sharedTable>=0x1f0030&&sharedTable<=0x200000-456&&(sharedTable&65535)<=65536-456,"Shared look table must fit the CPU loader bank.");return BuildPackedPairCore(geometryBank,geometryStart,drawingBank,drawingStart,true,true,0x1fa,true,sharedTable);}
  static RendererSessionProgram BuildPackedPairCore(int geometryBank,int geometryStart,int drawingBank,int drawingStart,bool boundedFloors,bool compactStrips,int horizonWord,bool frameLatch,int sharedTable){
   Bin.Require(geometryBank>=0x40&&geometryBank<=0x5f&&drawingBank>=0x40&&drawingBank<=0x5f&&geometryStart>=0&&drawingStart>=0&&(geometryStart&1)==0&&(drawingStart&1)==0,"Invalid renderer bank reservations.");
   var seed=Build(0x5e,0x5f,true,null,null,boundedFloors,compactStrips,horizonWord,frameLatch,sharedTable);var locations=new Dictionary<int,int>();int g=geometryStart,d=drawingStart;
   foreach(var block in seed.blocks){int cursor=block.Bank==0x5e?g:d;cursor=(cursor+1)&~1;Bin.Require(cursor+block.Length<=65536,"Packed renderer bank reservation overflows.");locations.Add((block.Bank<<16)|block.PC,cursor);if(block.Bank==0x5e)g=cursor+block.Length;else d=cursor+block.Length;}
   Func<int,int,int> translate=(oldBank,pc)=>{foreach(var block in seed.blocks)if(block.Bank==oldBank&&pc>=block.PC&&pc<block.PC+block.Length)return locations[(oldBank<<16)|block.PC]+pc-block.PC;throw new InvalidOperationException("Unknown renderer block address.");};
   return Build(geometryBank,drawingBank,true,p=>translate(0x5f,p),p=>translate(0x5e,p),boundedFloors,compactStrips,horizonWord,frameLatch,sharedTable);
  }
  static RendererSessionProgram Build(int geometryBank,int drawingBank,bool phased,Func<int,int> drawing,Func<int,int> geometry,bool boundedFloors=false,bool compactStrips=false,int horizonWord=-1,bool frameLatch=false,int sharedTable=-1){
   Bin.Require(geometryBank>=0x40&&geometryBank<=0x5f&&drawingBank>=0x40&&drawingBank<=0x5f&&(geometryBank!=drawingBank||drawing!=null),"Renderer requires two independently reserved Super FX ROM banks (40-5f).");
   Func<int,int> D=drawing??(p=>p),G=geometry??(p=>p);
   Bin.Require(horizonWord==-1||horizonWord>=EngineRamLayout.Retail.Bytes&&horizonWord<=510&&(horizonWord&1)==0&&horizonWord!=RendererPhaseBridgeCode.PhaseReturnOffset,"Native look horizon overlaps live renderer state.");
   Func<int,byte[],int[],byte[]> look=(pc,bytes,sites)=>horizonWord<0?bytes:NativeLookProjectionCode.Dynamic(bytes,pc,horizonWord,sites);
   Bin.Require(!frameLatch||horizonWord==0x1fa,"Frame latch requires the owned look horizon.");var m=EngineRamLayout.HighDetailPrototype;var ws=RendererWorkspaceLayout.HighDetailSessionPrototype;var blocks=new List<RendererSessionBlock>();
   Action<int,int,byte[]> add=(bank,pc,bytes)=>{Bin.Require(pc>=0&&bytes!=null&&pc+bytes.Length<=65536,"Renderer block crosses bank.");foreach(var previous in blocks)Bin.Require(previous.Bank!=bank||pc>=previous.PC+previous.Length||previous.PC>=pc+bytes.Length,"Renderer code blocks overlap: "+bank.ToString("X2")+":"+pc.ToString("X4")+"+"+bytes.Length+" and "+previous.PC.ToString("X4")+"+"+previous.Length);blocks.Add(new RendererSessionBlock(bank,pc,bytes));};
add(geometryBank,G(0x5000),RendererBspCode.BuildAtAreaBase(G(0x5000),m,D(0x1d00),drawingBank,ws.AreaList));add(drawingBank,D(0x1d00),RendererVertexInitCode.Build(D(0x1d00),m,RendererVertexInitCode.RetailVertexBase,D(0x1b00),drawingBank));add(drawingBank,D(0x1b00),RendererSegmentRotationCode.Build(D(0x1b00),m,D(0x180d),drawingBank));add(drawingBank,D(0x1800),RendererSegmentProjectionCode.Build(D(0x1800),m,true,D(0x1400),drawingBank));add(drawingBank,D(0x1400),RendererVisibleSegmentsCode.Build(D(0x1400),m,true,D(0x1208),drawingBank));add(drawingBank,D(0x1200),RendererSegmentDepthCode.Build(D(0x1200),m,true,D(0x7f08),drawingBank));add(drawingBank,D(0x7f00),RendererSegmentHeightsCode.Build(D(0x7f00),m,D(0x6d08),drawingBank));add(drawingBank,D(0x6d00),RendererSegmentMaterialsCode.Build(D(0x6d00),m,D(0x1008),drawingBank));add(drawingBank,D(0x1000),RendererSegmentTexturePositionsCode.Build(D(0x1000),m,D(0x7c08),drawingBank));add(drawingBank,D(0x7c00),RendererObjectProducerCode.Build(D(0x7c00),m,true,D(0x7a00),drawingBank));
for(int strip=0;strip<3;strip++)add(drawingBank,D(0x7a00+strip*0x40),compactStrips?RendererStripSetupCode.BuildBounds(D(0x7a00+strip*0x40),strip,ws,D(0x7b00)):(phased?RendererStripSetupCode.Build(D(0x7a00+strip*0x40),strip,ws,m,D(0x7800),drawingBank):PhaseStrip(D(0x7a00+strip*0x40),strip,ws,m,D(0x7800),drawingBank)));if(compactStrips)add(drawingBank,D(0x7b00),RendererStripSetupCode.BuildShared(D(0x7b00),ws,m,D(0x7800),drawingBank));add(drawingBank,D(0x7800),RendererSegmentClipCode.Build(D(0x7800),ws,m,D(0x600f),drawingBank));add(drawingBank,D(0x6000),RendererWallDistancesCode.Build(D(0x6000),m,D(0x8000),drawingBank));add(drawingBank,D(0x8000),look(D(0x8000),RendererPreWallsCode.Build(D(0x8000),ws,m,D(0x6200),drawingBank,compactStrips),new[]{0x5a,0x88}));add(drawingBank,D(0x6200),look(D(0x6200),RendererWallPlotsCode.Build(D(0x6200),ws,m,D(0x7000),drawingBank),new[]{0xab}));add(drawingBank,D(0x7000),look(D(0x7000),RendererObjectTraceCode.BuildPhysical(D(0x7000),ws,m,D(0x7308),drawingBank),new[]{0x35}));add(drawingBank,D(0x7300),RendererObjectColoursCode.Build(D(0x7300),m,D(0x7418),drawingBank));add(drawingBank,D(0x7400),RendererObjectImagesCode.Build(D(0x7400),m,true,D(0x6400),drawingBank));add(drawingBank,D(0x6400),RendererTraceFloorsCode.Build(D(0x6400),ws,m,D(0x2000),drawingBank));add(drawingBank,D(0x2000),RendererWallColoursCode.Build(D(0x2000),m,D(0x3008),drawingBank));add(drawingBank,D(0x3000),boundedFloors?RendererWallTexturesCode.BuildMirrored(D(0x3000),m,G(0x2000),geometryBank,D(0x4000),drawingBank,true):RendererWallTexturesCode.Build(D(0x3000),m,true,G(0x2000),geometryBank,D(0x660f),drawingBank));if(boundedFloors)add(drawingBank,D(0xc000),RendererFloorRectangleCode.Build(D(0xc000),ws,m,drawingBank,D(0x6800),D(0x6b00),D(0x7500),-1,true).Code);else add(drawingBank,D(0x6600),RendererFloorPlotsCode.Build(D(0x6600),ws,m,D(0x6800),drawingBank));add(drawingBank,D(0x6800),RendererFloorColoursCode.Build(D(0x6800),ws,m,drawingBank,boundedFloors?RendererFloorRectangleCode.Build(D(0xc000),ws,m,drawingBank,D(0x6800),D(0x6b00),D(0x7500),-1,true).Draw:-1));add(drawingBank,D(0x6900),RendererFramebufferClearCode.BuildStrip(D(0x6900),D(0x5000)));add(drawingBank,D(0x5000),RendererWallStripCode.Build(D(0x5000),ws,m,0x5c,D(0x6a00)));
var floorStub=new System.Collections.Generic.List<byte>(m.WordInstruction(false,11,"TRObjPlotPtr"));floorStub.AddRange(new byte[]{0xa0,0x5c,0x3f,0xdf,0xff,(byte)D(0x6b00),(byte)(D(0x6b00)>>8),1});if(boundedFloors){floorStub.Clear();floorStub.AddRange(new byte[]{0xff,(byte)D(0xc000),(byte)(D(0xc000)>>8),1});}add(drawingBank,D(0x6a00),floorStub.ToArray());add(drawingBank,D(0x6b00),RendererFloorStreamCode.Build(D(0x6b00),m,0x5c,D(0x7600),horizonWord));var objectStub=new System.Collections.Generic.List<byte>(m.WordInstruction(false,11,"TRObjPlotPtr"));objectStub.AddRange(new byte[]{0xa4,0x5c,0xa0,0,0x3d,0x4e,0xff,(byte)D(0x7500),(byte)(D(0x7500)>>8),1});if(boundedFloors){var floor=RendererFloorRectangleCode.Build(D(0xc000),ws,m,drawingBank,D(0x6800),D(0x6b00),D(0x7500),-1,true);objectStub.Clear();objectStub.AddRange(new byte[]{0xff,(byte)floor.Advance,(byte)(floor.Advance>>8),1});}add(drawingBank,D(0x7600),objectStub.ToArray());add(drawingBank,D(0x7500),RendererObjectColumnsCode.Build(D(0x7500),m,drawingBank));add(drawingBank,D(0x4000),new byte[]{0x3d,0x4c,0xff,(byte)D(0x9800),(byte)(D(0x9800)>>8),1});add(geometryBank,G(0x2000),boundedFloors?RendererScreenAngles.BuildMirrored(true):RendererScreenAngles.Build(true));add(drawingBank,D(0x9000),FirstCopy(D(0x9000),ws,D(0x9300),D(0xa000),horizonWord>=0,frameLatch?D(0xb200):-1));add(drawingBank,D(0xa000),RendererContextFieldsCode.BuildInputsReturning(D(0xa000),ws,m,phased));
var enter=new System.Collections.Generic.List<byte>(new byte[]{0xf1,(byte)D(phased?0x4000:0x6900),(byte)(D(phased?0x4000:0x6900)>>8)});enter.AddRange(m.WordInstruction(true,1,"PTRLBuildDone"));enter.AddRange(new byte[]{0xf1,(byte)D(0x4000),(byte)(D(0x4000)>>8)});enter.AddRange(m.WordInstruction(true,1,"RLNextCode"));enter.AddRange(RendererPhaseBridgeCode.BuildJump(D(0x9300)+enter.Count,G(0x5000),geometryBank));add(drawingBank,D(0x9300),enter.ToArray());
add(drawingBank,D(0x9400),InputCall(D(0x9430),D(0x9600)));add(drawingBank,D(0x9430),InputCall(D(0x7a40),D(0xa000)));add(drawingBank,D(0x9480),InputCall(D(0x94b0),D(0x9600)));add(drawingBank,D(0x94b0),InputCall(D(0x7a80),D(0xa000)));
add(drawingBank,D(0x9600),horizonWord>=0?RendererContextCode.BuildLookResumeReturning(D(0x9600),ws):RendererContextCode.BuildResumePreservingCpuInputsReturning(D(0x9600),ws));add(drawingBank,D(0x9800),horizonWord>=0?RendererContextCode.BuildLookLeave(D(0x9800),ws,D(0x9840)):RendererContextCode.BuildLeavePreservingCpuInputs(D(0x9800),ws,D(0x9840)));add(drawingBank,D(0x9840),RendererContextFieldsCode.BuildOutputs(D(0x9840),ws,m,D(0x9900)));add(drawingBank,D(0x9900),RendererPhaseBridgeCode.BuildContextReturn(D(0x9900),ws));

   if(phased){add(drawingBank,D(DrawEntry),InputCall(D(0x9530),D(0x9600)));var drawSetup=new List<byte>();drawSetup.AddRange(InputCall(D(0x6900),D(0xa000)));add(drawingBank,D(0x9530),drawSetup.ToArray());}
   if(phased){
    add(drawingBank,D(RendererAutomapGateCode.FirstGate),RendererAutomapGateCode.Build(D(RendererAutomapGateCode.FirstGate),D(FirstEntry),drawingBank,new byte[0],RendererAutomapGateCode.BspReplay,new byte[]{0xf3,0x33,0xc8}));
    add(drawingBank,D(RendererAutomapGateCode.SecondGate),RendererAutomapGateCode.Build(D(RendererAutomapGateCode.SecondGate),D(SecondEntry),drawingBank,new byte[]{0xa3,0x24,0xa4,0x48},0xc815,new byte[]{0xf3,0x33,0xc8}));
    add(drawingBank,D(RendererAutomapGateCode.ThirdGate),RendererAutomapGateCode.Build(D(RendererAutomapGateCode.ThirdGate),D(ThirdEntry),drawingBank,new byte[]{0xa3,0x48,0xa4,0x6c},0xc80e,new byte[]{0xf3,0x33,0xc8}));
    int[] gates={RendererAutomapGateCode.DrawAGate,RendererAutomapGateCode.DrawBGate,RendererAutomapGateCode.DrawCGate};int[] walls={0xe15d,0xe157,0xe151},maps={0xe9d7,0xe9ce,0xe9c5},misc={0xe50d,0xe528,0xe549};
    for(int strip=0;strip<3;strip++)add(drawingBank,D(gates[strip]),RendererAutomapGateCode.Build(D(gates[strip]),D(DrawEntry),drawingBank,new byte[]{0xf1,(byte)walls[strip],(byte)(walls[strip]>>8),0xf2,(byte)maps[strip],(byte)(maps[strip]>>8)},RendererAutomapGateCode.DrawReplay,new byte[]{0xf3,(byte)misc[strip],(byte)(misc[strip]>>8)}));
   }
   if(frameLatch){if(sharedTable>=0)add(drawingBank,D(0xb200),NativeLookFrameLatchCode.BuildShared(D(0xb200),sharedTable&65535,0x40+(sharedTable>>16),drawingBank,-1));else{add(drawingBank,D(0xb200),NativeLookFrameLatchCode.Build(D(0xb200),D(0xb400),drawingBank,-1));add(drawingBank,D(0xb400),NativeLookProjectionCode.BuildSlopeTable());}}
   return new RendererSessionProgram(geometryBank,drawingBank,blocks,D,compactStrips);
  }
 }
}





