; Port of the original DoomFX Sculptured Software visual sequence.
; Original engine source: Randal Linden / Sculptured Software.
; See README.md and the repository DoomFX GPL-3.0 source notice.
; Optional original sound-driver calls are excluded from this visual port.
.setcpu "65816"
.smart
.a16
.i16
.segment "SCULPT"
Decompress = $3fe033
.export Entry
Entry:
jsl $4eff12
jsl SculpturedLightDemo
rtl
INIDISP = $2100
OBJSEL = $2101
OAMADDL = $2102
OAMADDH = $2103
OAMDATA = $2104
BGMODE = $2105
MOSAIC = $2106
BG1SC = $2107
BG2SC = $2108
BG3SC = $2109
BG4SC = $210a
BG12NBA = $210b
BG34NBA = $210c
BG1HOFS = $210d
BG1VOFS = $210e
BG2HOFS = $210f
BG2VOFS = $2110
BG3HOFS = $2111
BG3VOFS = $2112
BG4HOFS = $2113
BG4VOFS = $2114
VMAINC = $2115
VMADDL = $2116
VMADDH = $2117
VMDATAL = $2118
VMDATAH = $2119
M7SEL = $211a
M7A = $211b
M7B = $211c
M7C = $211d
M7D = $211e
M7X = $211f
M7Y = $2120
CGADD = $2121
CGDATA = $2122
W12SEL = $2123
W34SEL = $2124
WOBJSEL = $2125
WH0 = $2126
WH1 = $2127
WH2 = $2128
WH3 = $2129
WBGLOG = $212a
WOBJLOG = $212b
TM = $212c
TS = $212d
TMW = $212e
TSW = $212f
CGSWSEL = $2130
CGADSUB = $2131
COLDATA = $2132
SETINI = $2133
_MPYL = $2134
_MPYM = $2135
_MPYH = $2136
_SLHV = $2137
_OAMDATA = $2138
_VMDATAL = $2139
_VMDATAH = $213a
_CGDATA = $213b
_OPHCT = $213c
_OPVCT = $213d
_STAT77 = $213e
_STAT78 = $213f
APUIO0 = $2140
APUIO1 = $2141
APUIO2 = $2142
APUIO3 = $2143
WMDATA = $2180
WMADDL = $2181
WMADDH = $2182
WMADDB = $2183
NMITIMEN = $4200
WRIO = $4201
WRMPYA = $4202
WRMPYB = $4203
WRDIVL = $4204
WRDIVH = $4205
WRDIVB = $4206
HTIMEL = $4207
HTIMEH = $4208
VTIMEL = $4209
VTIMEH = $420a
MDMAEN = $420b
HDMAEN = $420c
MEMSEL = $420d
_RDNMI = $4210
_TIMEUP = $4211
_HVBJOY = $4212
_RDIO = $4213
_RDDIVL = $4214
_RDDIVH = $4215
_RDMPYL = $4216
_RDMPYH = $4217
JOY1L = $4218
JOY1H = $4219
JOY2L = $421a
JOY2H = $421b
JOY3L = $421c
JOY3H = $421d
JOY4L = $421e
JOY4H = $421f
DMA0INC = $4300
DMA0DEST = $4301
DMA0A1L = $4302
DMA0A1H = $4303
DMA0A1B = $4304
DMA0NUML = $4305
DMA0NUMH = $4306
DMA0ADDL = $4305
DMA0ADDH = $4306
DMA0BANK = $4307
DMA0A2L = $4308
DMA0A2H = $4309
DMA0LINE = $430a
DMA1INC = $4310
DMA1DEST = $4311
DMA1A1L = $4312
DMA1A1H = $4313
DMA1A1B = $4314
DMA1NUML = $4315
DMA1NUMH = $4316
DMA1ADDL = $4315
DMA1ADDH = $4316
DMA1BANK = $4317
DMA1A2L = $4318
DMA1A2H = $4319
DMA1LINE = $431a
DMA2INC = $4320
DMA2DEST = $4321
DMA2A1L = $4322
DMA2A1H = $4323
DMA2A1B = $4324
DMA2NUML = $4325
DMA2NUMH = $4326
DMA2ADDL = $4325
DMA2ADDH = $4326
DMA2BANK = $4327
DMA2A2L = $4328
DMA2A2H = $4329
DMA2LINE = $432a
DMA3INC = $4330
DMA3DEST = $4331
DMA3A1L = $4332
DMA3A1H = $4333
DMA3A1B = $4334
DMA3NUML = $4335
DMA3NUMH = $4336
DMA3ADDL = $4335
DMA3ADDH = $4336
DMA3BANK = $4337
DMA3A2L = $4338
DMA3A2H = $4339
DMA3LINE = $433a
DMA4INC = $4340
DMA4DEST = $4341
DMA4A1L = $4342
DMA4A1H = $4343
DMA4A1B = $4344
DMA4NUML = $4345
DMA4NUMH = $4346
DMA4ADDL = $4345
DMA4ADDH = $4346
DMA4BANK = $4347
DMA4A2L = $4348
DMA4A2H = $4349
DMA4LINE = $434a
DMA5INC = $4350
DMA5DEST = $4351
DMA5A1L = $4352
DMA5A1H = $4353
DMA5A1B = $4354
DMA5NUML = $4355
DMA5NUMH = $4356
DMA5ADDL = $4355
DMA5ADDH = $4356
DMA5BANK = $4357
DMA5A2L = $4358
DMA5A2H = $4359
DMA5LINE = $435a
DMA6INC = $4360
DMA6DEST = $4361
DMA6A1L = $4362
DMA6A1H = $4363
DMA6A1B = $4364
DMA6NUML = $4365
DMA6NUMH = $4366
DMA6ADDL = $4365
DMA6ADDH = $4366
DMA6BANK = $4367
DMA6A2L = $4368
DMA6A2H = $4369
DMA6LINE = $436a
DMA7INC = $4370
DMA7DEST = $4371
DMA7A1L = $4372
DMA7A1H = $4373
DMA7A1B = $4374
DMA7NUML = $4375
DMA7NUMH = $4376
DMA7ADDL = $4375
DMA7ADDH = $4376
DMA7BANK = $4377
DMA7A2L = $4378
DMA7A2H = $4379
DMA7LINE = $437a
MaxViewScanLines = 224
MaxOAMs = 128
MaxCHRs = 512
oamsX = 0
oamsY = 1
oamsChr = 2
oamsFlags = 3
oamfVFlip = $80
oamfHFlip = $40
oamfPri = $30
oamfPri0 = $00
oamfPri1 = $10
oamfPri2 = $20
oamfPri3 = $30
oamfColour = $0e
oamfChrH = $01
sfxR0 = $3000
sfxR1 = $3002
sfxR2 = $3004
sfxR3 = $3006
sfxR4 = $3008
sfxR5 = $300a
sfxR6 = $300c
sfxR7 = $300e
sfxR8 = $3010
sfxR9 = $3012
sfxR10 = $3014
sfxR11 = $3016
sfxR12 = $3018
sfxR13 = $301a
sfxR14 = $301c
sfxR15 = $301e
sfxSFR = $3030
sfxPCB = $3034
sfxSCR = $303a
sfxCONFIG = $3037
sfxSCBR = $3038
sfxCLK = $3039
GSUBRKRAM = $000100
GSUCOPRAM = $000104
GSUABORTRAM = $000100
GSUNMIRAM = $000108
GSUIRQRAM = $00010c
NMITIMEN_XS = $40ff40
SCR_XS = $40ff43
.segment "SCULPT_ART"
.export SCULPT_CHRSET
SCULPT_CHRSET:
; original sculpt.a:24
.incbin "SCULPT.DEF"
.export SCULPT_SCREEN
SCULPT_SCREEN:
; original sculpt.a:27
.incbin "SCULPT.MAP"
.export SCULPT_PALSET
SCULPT_PALSET:
.export SculptColorPallette
SculptColorPallette:
; original sculpt.a:31
.incbin "SCULPT.RGB"
SculptFadeInRate = $100
SculptFadeOutRate = $100
SculptDelayToStart = 30
SculptDelayAtEnd = 120
SculptController1 = %1011000010000000
SculptController2 = %1011000010000000
; original sculpt.a:68
.a16
.i16
SculptLogoCharAddr = $3000
SculptLogoMapAddr = $5800
SculptLightMapAddr = $5c00
SculptLightCharAddr = $6000
SculptClearLeft = $7000
SculptClearCenter = $7200
SculptClearRight = $7400
SculptWindowXfer = $7600
SculptPallette = $0
SculptPacked = 1
SculptCount = 4
SculptTemp = 6
SculptSourceY = 8
SculptSourceX = 10
SculptColumn = 12
SculptCurrentColumn = 14
SculptCurrentRow = 16
SculptAndMask = 18
SculptOrMask = 20
SculptBits = 22
SculptPoints = 26
SculptPointCount = 46
SculptDeltaY = 48
SculptDeltaX = 50
SculptAddStep = 52
SculptCompareStep = 54
SculptStepValue = 56
SculptByteOffset = 58
SculptSetA = 60
SculptSetX = 62
SculptSetY = 64
SculptRead = 66
SculptPackedBits = 69
SculptPackedLength = 70
SculptPackedOffset = 72
SculptRightLeft = 74
SculptCharIndex = 76
SculptZpSize = 86
SculptCharBuffer = $7e6000
SculptBitMap1 = $7e6000
SculptBitMap2 = $7ea800
SculptLogoMap = $7ee000
SculptLightMap = $7ee800
SculptMapBuffer = $7ef000
SculptWindowEdges = $7ef800
SculptDmaWindowSpace = $7efc00
.segment "SCULPT"
.export SculptWindowHDmaTable
SculptWindowHDmaTable:
; original sculpt.a:155
.byte 128+112
; original sculpt.a:156
.word .loword(SculptDmaWindowSpace)
; original sculpt.a:157
.byte 128+112
; original sculpt.a:158
.word .loword(SculptDmaWindowSpace+448)
; original sculpt.a:159
.byte 0
.export SculptMaskTable
SculptMaskTable:
; original sculpt.a:162
.word $8080,$4040,$2020,$1010,$808,$404,$202,$101
.export SculptClearValues
SculptClearValues:
; original sculpt.a:165
.word $feff,$ff00,$1
.export SculpturedLightDemo
SculpturedLightDemo:
; original sculpt.a:174
rep #48
.a16
.i16
; original sculpt.a:180
pea .loword(0)
; original sculpt.a:181
plb
; original sculpt.a:182
phb
; original sculpt.a:183
pld
; original sculpt.a:184
.export Reloc_0
Reloc_0:
ldx #.loword(.loword(SCULPT_CHRSET))
; original sculpt.a:185
ldy #.loword(.loword(SculptCharBuffer))
; original sculpt.a:186
.export Reloc_1
Reloc_1:
lda #.loword(((SculptCharBuffer>>8)&$ff00)|(^SCULPT_CHRSET))
; original sculpt.a:187
jsl Decompress
; original sculpt.a:189
.export Reloc_2
Reloc_2:
ldx #.loword(.loword(SCULPT_SCREEN))
; original sculpt.a:190
ldy #.loword(.loword(SculptMapBuffer))
; original sculpt.a:191
.export Reloc_3
Reloc_3:
lda #.loword(((SculptMapBuffer>>8)&$ff00)|(^SCULPT_CHRSET))
; original sculpt.a:192
jsl Decompress
; original sculpt.a:194
tsc
; original sculpt.a:195
sec
; original sculpt.a:196
sbc #.loword(SculptZpSize)
; original sculpt.a:197
tcs
; original sculpt.a:198
pha
; original sculpt.a:199
pld
; original sculpt.a:200
pea .loword(0)
; original sculpt.a:201
plb
; original sculpt.a:202
plb
; original sculpt.a:203
sei
; original sculpt.a:209
sep #32
.a8
; original sculpt.a:210
stz HDMAEN
; original sculpt.a:211
lda #.lobyte(1)
; original sculpt.a:212
sta NMITIMEN
; original sculpt.a:213
phd
; original sculpt.a:214
pea .loword($2100)
; original sculpt.a:215
pld
; original sculpt.a:217
sta z:<BGMODE
; original sculpt.a:218
lda #.lobyte($80)
; original sculpt.a:219
sta z:<INIDISP
; original sculpt.a:220
stz z:<MOSAIC
; original sculpt.a:221
ldx #.loword(SculptLightMapAddr|(SculptLogoMapAddr>>8))
; original sculpt.a:222
stx z:<BG1SC
; original sculpt.a:223
lda #.lobyte((SculptLightCharAddr|(SculptLogoCharAddr>>4))>>8)
; original sculpt.a:224
sta z:<BG12NBA
; original sculpt.a:225
lda #.lobyte(-1)
; original sculpt.a:226
stz z:<BG1HOFS
; original sculpt.a:227
stz z:<BG1HOFS
; original sculpt.a:228
sta z:<BG1VOFS
; original sculpt.a:229
stz z:<BG1VOFS
; original sculpt.a:230
stz z:<BG2HOFS
; original sculpt.a:231
stz z:<BG2HOFS
; original sculpt.a:232
sta z:<BG2VOFS
; original sculpt.a:233
stz z:<BG2VOFS
; original sculpt.a:234
lda #.lobyte($80)
; original sculpt.a:235
sta VMAINC
; original sculpt.a:236
lda #.lobyte($f0)
; original sculpt.a:237
sta z:<W12SEL
; original sculpt.a:238
stz z:<WOBJSEL
; original sculpt.a:239
ldy #.loword($4)
; original sculpt.a:240
sty z:<WBGLOG
; original sculpt.a:241
ldx #.loword($201)
; original sculpt.a:242
stx z:<TM
; original sculpt.a:243
dex
; original sculpt.a:244
stx z:<TMW
; original sculpt.a:245
ldx #.loword($2102)
; original sculpt.a:246
stx z:<CGSWSEL
; original sculpt.a:247
ldx #.loword($00e0)
; original sculpt.a:248
stx z:<COLDATA
; original sculpt.a:249
pld
; original sculpt.a:257
pea .loword($007e)
; original sculpt.a:258
plb
; original sculpt.a:267
rep #32
.a16
; original sculpt.a:268
lda #.loword(10)
; original sculpt.a:269
sta SculptCount
; original sculpt.a:270
ldx #.loword(0)
.export L_BuildMapLoop
L_BuildMapLoop:
; original sculpt.a:272
ldy #.loword(-2)
.export L_BuildMapRow1
L_BuildMapRow1:
; original sculpt.a:274
iny
; original sculpt.a:275
iny
; original sculpt.a:276
lda a:.loword(SculptMapBuffer+(64*25)),y
; original sculpt.a:277
sta a:.loword(SculptLightMap),x
; original sculpt.a:278
lda a:.loword(SculptMapBuffer+(64*26)),y
; original sculpt.a:279
sta a:.loword(SculptLightMap+64),x
; original sculpt.a:280
lda a:.loword(SculptMapBuffer+(64*27)),y
; original sculpt.a:281
sta a:.loword(SculptLightMap+128),x
; original sculpt.a:282
inx
; original sculpt.a:283
inx
; original sculpt.a:284
cpy #.loword(30)
; original sculpt.a:285
bcs :+
.export Reloc_4
Reloc_4:
jmp .loword(L_BuildMapRow1)
:
.export L_BuildMapRow2
L_BuildMapRow2:
; original sculpt.a:287
lda a:.loword(SculptMapBuffer+(64*25)),y
; original sculpt.a:288
eor #.loword($4000)
; original sculpt.a:289
sta a:.loword(SculptLightMap),x
; original sculpt.a:290
lda a:.loword(SculptMapBuffer+(64*26)),y
; original sculpt.a:291
eor #.loword($4000)
; original sculpt.a:292
sta a:.loword(SculptLightMap+64),x
; original sculpt.a:293
lda a:.loword(SculptMapBuffer+(64*27)),y
; original sculpt.a:294
eor #.loword($4000)
; original sculpt.a:295
sta a:.loword(SculptLightMap+128),x
; original sculpt.a:296
inx
; original sculpt.a:297
inx
; original sculpt.a:298
dey
; original sculpt.a:299
dey
; original sculpt.a:300
bmi :+
.export Reloc_5
Reloc_5:
jmp .loword(L_BuildMapRow2)
:
; original sculpt.a:301
txa
; original sculpt.a:302
adc #.loword(128-1)
; original sculpt.a:303
tax
; original sculpt.a:304
dec SculptCount
; original sculpt.a:305
beq :+
.export Reloc_6
Reloc_6:
jmp .loword(L_BuildMapLoop)
:
; original sculpt.a:313
ldx #.loword($7fe)
.export L_SculptMapLoop
L_SculptMapLoop:
; original sculpt.a:315
txa
; original sculpt.a:316
lsr a
; original sculpt.a:317
cpx #.loword(20)
; original sculpt.a:318
bcs :+
.export Reloc_7
Reloc_7:
jmp .loword(L_ClearSculptMap)
:
; original sculpt.a:319
cpx #.loword(1152)
; original sculpt.a:320
bcs :+
.export Reloc_8
Reloc_8:
jmp .loword(L_SetSculptMap)
:
.export L_ClearSculptMap
L_ClearSculptMap:
; original sculpt.a:322
lda #.loword(0)
.export L_SetSculptMap
L_SetSculptMap:
; original sculpt.a:324
sta a:.loword(SculptLogoMap),x
; original sculpt.a:325
dex
; original sculpt.a:326
dex
; original sculpt.a:327
bmi :+
.export Reloc_9
Reloc_9:
jmp .loword(L_SculptMapLoop)
:
; original sculpt.a:333
plb
; original sculpt.a:335
sep #32
.a8
; original sculpt.a:336
phd
; original sculpt.a:337
pea .loword($4300)
; original sculpt.a:338
pld
; original sculpt.a:340
lda #.lobyte(1)
; original sculpt.a:341
sta z:<DMA0INC
; original sculpt.a:342
sta z:<DMA1INC
; original sculpt.a:343
lda #.lobyte($81)
; original sculpt.a:344
sta z:<DMA5INC
; original sculpt.a:345
stz z:<DMA6INC
; original sculpt.a:346
lda #.lobyte($44)
; original sculpt.a:347
sta z:<DMA7INC
; original sculpt.a:348
lda #.lobyte(.lobyte(VMDATAL))
; original sculpt.a:349
sta z:<DMA0DEST
; original sculpt.a:350
sta z:<DMA1DEST
; original sculpt.a:351
lda #.lobyte(.lobyte(_VMDATAL))
; original sculpt.a:352
sta z:<DMA5DEST
; original sculpt.a:353
lda #.lobyte(.lobyte(CGDATA))
; original sculpt.a:354
sta z:<DMA6DEST
; original sculpt.a:355
lda #.lobyte(.lobyte(WH0))
; original sculpt.a:356
sta z:<DMA7DEST
; original sculpt.a:362
lda #.lobyte(.bankbyte(SculptLogoMap))
; original sculpt.a:363
ldx #.loword(.loword(SculptLogoMap))
; original sculpt.a:364
sta z:<DMA0A1B
; original sculpt.a:365
stx z:<DMA0A1L
; original sculpt.a:366
lda #.lobyte(.bankbyte(SculptCharBuffer))
; original sculpt.a:367
ldx #.loword(.loword(SculptCharBuffer))
; original sculpt.a:368
sta z:<DMA1A1B
; original sculpt.a:369
stx z:<DMA1A1L
; original sculpt.a:370
ldx #.loword($1000)
; original sculpt.a:371
stx z:<DMA0NUML
; original sculpt.a:372
ldx #.loword($2000)
; original sculpt.a:373
stx z:<DMA1NUML
; original sculpt.a:374
ldx #.loword(SculptLogoMapAddr)
; original sculpt.a:375
stx VMADDL
; original sculpt.a:376
lda #.lobyte($3)
; original sculpt.a:377
sta MDMAEN
; original sculpt.a:378
pld
; original sculpt.a:386
rep #32
.a16
; original sculpt.a:387
ldx #.loword(4)
.export L_SetClearVram
L_SetClearVram:
; original sculpt.a:389
.export Reloc_10
Reloc_10:
lda f:SculptClearValues,X
; original sculpt.a:390
ldy #.loword($200)
.export L_SetClearLoop
L_SetClearLoop:
; original sculpt.a:392
sta VMDATAL
; original sculpt.a:393
dey
; original sculpt.a:394
beq :+
.export Reloc_11
Reloc_11:
jmp .loword(L_SetClearLoop)
:
; original sculpt.a:395
dex
; original sculpt.a:396
dex
; original sculpt.a:397
bmi :+
.export Reloc_12
Reloc_12:
jmp .loword(L_SetClearVram)
:
; original sculpt.a:405
ldx #.loword($6fe)
.export L_CalcVramAddrs
L_CalcVramAddrs:
; original sculpt.a:407
lda f:SculptMapBuffer,x
; original sculpt.a:408
and #.loword($3ff)
; original sculpt.a:409
asl a
; original sculpt.a:410
asl a
; original sculpt.a:411
asl a
; original sculpt.a:412
asl a
; original sculpt.a:413
adc #.loword(SculptLightCharAddr)
; original sculpt.a:414
sta f:SculptMapBuffer,x
; original sculpt.a:415
dex
; original sculpt.a:416
dex
; original sculpt.a:417
bmi :+
.export Reloc_13
Reloc_13:
jmp .loword(L_CalcVramAddrs)
:
; original sculpt.a:425
sep #16
.i8
; original sculpt.a:426
lda #.loword(.loword(SculptMapBuffer))
; original sculpt.a:427
ldx #.lobyte(.bankbyte(SculptMapBuffer))
; original sculpt.a:428
sta SculptRead
; original sculpt.a:429
stx SculptRead+2
; original sculpt.a:430
lda #.loword(.loword(SculptBitMap1))
; original sculpt.a:431
ldx #.lobyte(.bankbyte(SculptBitMap1))
; original sculpt.a:432
sta DMA5A1L
; original sculpt.a:433
stx DMA5A1B
; original sculpt.a:434
rep #16
.i16
; original sculpt.a:435
ldx #.loword($20)
; original sculpt.a:436
.export Reloc_14
Reloc_14:
jsr .loword(L_ReadBackChars)
; original sculpt.a:444
lda f:SculptMapBuffer
; original sculpt.a:445
sta f:SculptMapBuffer+(13*64)+2
; original sculpt.a:446
sta f:SculptMapBuffer+(14*64)+2
; original sculpt.a:447
sta f:SculptMapBuffer+(13*64)+60
; original sculpt.a:448
sta f:SculptMapBuffer+(14*64)+60
; original sculpt.a:449
.export Reloc_15
Reloc_15:
jsr .loword(L_ReadBackChars)
; original sculpt.a:456
ldx #.loword(32*((10*32)+2))
; original sculpt.a:457
stz SculptTemp
.export L_ClearSculptLoop
L_ClearSculptLoop:
; original sculpt.a:459
lda #.loword(28)
; original sculpt.a:460
sta SculptCount
.export L_ClearRowLoop
L_ClearRowLoop:
; original sculpt.a:462
ldy #.loword(8)
; original sculpt.a:463
bit SculptTemp
; original sculpt.a:464
bpl :+
.export Reloc_16
Reloc_16:
jmp .loword(L_ClearCharLoop)
:
; original sculpt.a:465
dey
; original sculpt.a:466
inx
; original sculpt.a:467
inx
.export L_ClearCharLoop
L_ClearCharLoop:
; original sculpt.a:469
lda #.loword($ff00)
; original sculpt.a:470
sta f:SculptBitMap2+16,x
; original sculpt.a:471
lda #.loword($0)
; original sculpt.a:472
sta f:SculptBitMap2,x
; original sculpt.a:473
inx
; original sculpt.a:474
inx
; original sculpt.a:475
dey
; original sculpt.a:476
beq :+
.export Reloc_17
Reloc_17:
jmp .loword(L_ClearCharLoop)
:
; original sculpt.a:477
txa
; original sculpt.a:478
clc
; original sculpt.a:479
adc #.loword(16)
; original sculpt.a:480
tax
; original sculpt.a:481
dec SculptCount
; original sculpt.a:482
beq :+
.export Reloc_18
Reloc_18:
jmp .loword(L_ClearRowLoop)
:
; original sculpt.a:483
dec SculptTemp
; original sculpt.a:484
adc #.loword(128)
; original sculpt.a:485
tax
; original sculpt.a:486
cmp #.loword((32*((14*32)+2))+1)
; original sculpt.a:487
bcs :+
.export Reloc_19
Reloc_19:
jmp .loword(L_ClearSculptLoop)
:
; original sculpt.a:494
sep #32
.a8
; original sculpt.a:495
ldx #.loword(SculptLogoCharAddr)
; original sculpt.a:496
stx VMADDL
; original sculpt.a:497
lda #.lobyte(.bankbyte(SculptBitMap2))
; original sculpt.a:498
ldx #.loword(.loword(SculptBitMap2))
; original sculpt.a:499
sta DMA0A1B
; original sculpt.a:500
stx DMA0A1L
; original sculpt.a:501
ldx #.loword($4800)
; original sculpt.a:502
stx DMA0NUML
; original sculpt.a:503
stz CGADD
; original sculpt.a:504
.export Reloc_20
Reloc_20:
lda #.lobyte(.bankbyte(SculptColorPallette))
; original sculpt.a:505
.export Reloc_21
Reloc_21:
ldx #.loword(.loword(SculptColorPallette))
; original sculpt.a:506
sta DMA6A1B
; original sculpt.a:507
stx DMA6A1L
; original sculpt.a:508
ldx #.loword(64)
; original sculpt.a:509
stx DMA6NUML
; original sculpt.a:510
lda #.lobyte($41)
; original sculpt.a:511
sta MDMAEN
; original sculpt.a:518
rep #32
.a16
; original sculpt.a:519
stz SculptSourceY
; original sculpt.a:520
.export Reloc_22
Reloc_22:
jsr .loword(L_TransferAndClearWindow)
; original sculpt.a:521
.export Reloc_23
Reloc_23:
jsr .loword(L_TransferAndClearWindow)
; original sculpt.a:522
lda #.loword(239)
; original sculpt.a:523
sta SculptColumn
; original sculpt.a:524
.export Reloc_24
Reloc_24:
jsr .loword(L_TransferRow)
; original sculpt.a:525
ldx #.loword(8)
; original sculpt.a:526
.export Reloc_25
Reloc_25:
jsr .loword(L_DmaChars)
; original sculpt.a:533
sep #16
.i8
; original sculpt.a:534
.export Reloc_26
Reloc_26:
lda #.loword(.loword(SculptWindowHDmaTable))
; original sculpt.a:535
.export Reloc_27
Reloc_27:
ldx #.lobyte(.bankbyte(SculptWindowHDmaTable))
; original sculpt.a:536
sta DMA7A1L
; original sculpt.a:537
stx DMA7A1B
; original sculpt.a:538
ldx #.lobyte(.bankbyte(SculptDmaWindowSpace))
; original sculpt.a:539
stx DMA7BANK
; original sculpt.a:540
ldx #.lobyte($80)
; original sculpt.a:541
stx HDMAEN
; original sculpt.a:542
lda #.loword(0)
; original sculpt.a:543
clc
.export L_FadeUpLoop
L_FadeUpLoop:
; original sculpt.a:545
.export Reloc_28
Reloc_28:
jsr .loword(L_WaitVBlank)
; original sculpt.a:546
adc #.loword(SculptFadeInRate)
; original sculpt.a:547
cmp #.loword($0f00)
; original sculpt.a:548
bcs :+
.export Reloc_29
Reloc_29:
jmp .loword(L_SetFadeIn)
:
; original sculpt.a:549
lda #.loword($0f00)
.export L_SetFadeIn
L_SetFadeIn:
; original sculpt.a:551
xba
; original sculpt.a:552
tax
; original sculpt.a:553
xba
; original sculpt.a:554
stx INIDISP
; original sculpt.a:555
bcs :+
.export Reloc_30
Reloc_30:
jmp .loword(L_FadeUpLoop)
:
; original sculpt.a:556
rep #16
.i16
; original sculpt.a:557
ldx #.loword(SculptDelayToStart)
; original sculpt.a:558
.export Reloc_31
Reloc_31:
jsr .loword(L_WaitX)
; original sculpt.a:574
lda #.loword(101)
; original sculpt.a:575
sta SculptSourceY
; original sculpt.a:576
lda #.loword(16)
; original sculpt.a:577
sta SculptColumn
.export L_CutLoop
L_CutLoop:
; original sculpt.a:580
.export Reloc_32
Reloc_32:
jsr .loword(L_SetSource)
; original sculpt.a:581
.export Reloc_33
Reloc_33:
jsr .loword(L_TransferRow)
; original sculpt.a:582
.export Reloc_34
Reloc_34:
jsr .loword(L_DrawDust)
; original sculpt.a:583
ldx #.loword(8)
; original sculpt.a:584
.export Reloc_35
Reloc_35:
jsr .loword(L_WaitDmaChars)
; original sculpt.a:585
.export Reloc_36
Reloc_36:
jsr .loword(L_TransferAndClearWindow)
; original sculpt.a:586
inc SculptColumn
; original sculpt.a:587
lda SculptColumn
; original sculpt.a:588
cmp #.loword(239)
; original sculpt.a:589
bcs :+
.export Reloc_37
Reloc_37:
jmp .loword(L_CutLoop)
:
; original sculpt.a:596
ldx #.loword(30)
.export L_CopyChangeLoop
L_CopyChangeLoop:
; original sculpt.a:598
lda f:SculptBitMap1+32,x
; original sculpt.a:599
sta f:SculptBitMap1+(32*((32*13)+14)),x
; original sculpt.a:600
lda f:SculptBitMap1+64,x
; original sculpt.a:601
sta f:SculptBitMap1+(32*((32*13)+29)),x
; original sculpt.a:602
lda f:SculptBitMap1+96,x
; original sculpt.a:603
sta f:SculptBitMap1+(32*((32*14)+29)),x
; original sculpt.a:604
dex
; original sculpt.a:605
dex
; original sculpt.a:606
bmi :+
.export Reloc_38
Reloc_38:
jmp .loword(L_CopyChangeLoop)
:
; original sculpt.a:613
.export Reloc_39
Reloc_39:
jsr .loword(L_WaitVBlank)
; original sculpt.a:614
sep #32
.a8
; original sculpt.a:615
stz HDMAEN
; original sculpt.a:616
lda #.lobyte($10)
; original sculpt.a:617
sta CGADD
; original sculpt.a:618
asl a
; original sculpt.a:619
sta DMA6NUML
; original sculpt.a:620
asl a
; original sculpt.a:621
sta MDMAEN
; original sculpt.a:622
asl a
; original sculpt.a:623
sta HDMAEN
; original sculpt.a:630
rep #32
.a16
; original sculpt.a:631
lda #.loword(105)
; original sculpt.a:632
sta SculptSourceY
; original sculpt.a:633
lda #.loword(240)
; original sculpt.a:634
sta SculptColumn
.export L_CutSlashLoop
L_CutSlashLoop:
; original sculpt.a:637
.export Reloc_40
Reloc_40:
jsr .loword(L_SetSource)
; original sculpt.a:638
.export Reloc_41
Reloc_41:
jsr .loword(L_TransferSlash)
; original sculpt.a:639
.export Reloc_42
Reloc_42:
jsr .loword(L_DrawDust)
; original sculpt.a:640
ldx #.loword(2)
; original sculpt.a:641
.export Reloc_43
Reloc_43:
jsr .loword(L_WaitDmaChars)
; original sculpt.a:642
.export Reloc_44
Reloc_44:
jsr .loword(L_TransferAndClearWindow)
; original sculpt.a:643
lda SculptColumn
; original sculpt.a:644
sec
; original sculpt.a:645
sbc #.loword(8)
; original sculpt.a:646
and #.loword($fff8)
; original sculpt.a:647
sta SculptColumn
; original sculpt.a:648
bmi :+
.export Reloc_45
Reloc_45:
jmp .loword(L_CutSlashLoop)
:
; original sculpt.a:655
ldx #.loword(SculptDelayAtEnd)
; original sculpt.a:656
.export Reloc_46
Reloc_46:
jsr .loword(L_WaitX)
.export L_RudeExit
L_RudeExit:
; original sculpt.a:658
sep #16
.i8
; original sculpt.a:659
lda #.loword($0f00)
; original sculpt.a:660
sec
.export L_FadeDownLoop
L_FadeDownLoop:
; original sculpt.a:662
.export Reloc_47
Reloc_47:
jsr .loword(L_WaitVBlank)
; original sculpt.a:663
sbc #.loword(SculptFadeOutRate)
; original sculpt.a:664
bcs :+
.export Reloc_48
Reloc_48:
jmp .loword(L_ForceOff)
:
; original sculpt.a:665
cmp #.loword($100)
; original sculpt.a:666
bcc :+
.export Reloc_49
Reloc_49:
jmp .loword(L_SetFadeOut)
:
.export L_ForceOff
L_ForceOff:
; original sculpt.a:668
lda #.loword($8000)
.export L_SetFadeOut
L_SetFadeOut:
; original sculpt.a:670
xba
; original sculpt.a:671
tax
; original sculpt.a:672
xba
; original sculpt.a:673
stx INIDISP
; original sculpt.a:674
bcc :+
.export Reloc_50
Reloc_50:
jmp .loword(L_FadeDownLoop)
:
; original sculpt.a:675
rep #16
.i16
; original sculpt.a:676
stz MDMAEN
; original sculpt.a:677
tsc
; original sculpt.a:678
clc
; original sculpt.a:679
adc #.loword(SculptZpSize)
; original sculpt.a:680
tcs
; original sculpt.a:682
pea .loword(0)
; original sculpt.a:683
plb
; original sculpt.a:684
phb
; original sculpt.a:685
pld
; original sculpt.a:687
rtl
.export L_WaitXLoop
L_WaitXLoop:
; original sculpt.a:701
.export Reloc_51
Reloc_51:
jsr .loword(L_WaitVBlank)
.export L_WaitX
L_WaitX:
; original sculpt.a:706
dex
; original sculpt.a:707
beq :+
.export Reloc_52
Reloc_52:
jmp .loword(L_WaitXLoop)
:
.export L_WaitVBlank
L_WaitVBlank:
; original sculpt.a:709
sep #32
.a8
.export L_WaitOutBlankLoop
L_WaitOutBlankLoop:
; original sculpt.a:711
bit _HVBJOY
; original sculpt.a:712
bpl :+
.export Reloc_53
Reloc_53:
jmp .loword(L_WaitOutBlankLoop)
:
.export L_WaitInBlankLoop
L_WaitInBlankLoop:
; original sculpt.a:714
bit _HVBJOY
; original sculpt.a:715
bmi :+
.export Reloc_54
Reloc_54:
jmp .loword(L_WaitInBlankLoop)
:
; original sculpt.a:716
rep #32
.a16
; original sculpt.a:717
rts
.export L_ReadBackChars
L_ReadBackChars:
; original sculpt.a:748
ldy #.loword(0)
.export L_ReadBackLoop
L_ReadBackLoop:
; original sculpt.a:750
lda [SculptRead],y
; original sculpt.a:751
sta VMADDL
; original sculpt.a:752
lda _VMDATAL
; original sculpt.a:753
stx DMA5NUML
; original sculpt.a:754
stx MDMAEN
; original sculpt.a:755
iny
; original sculpt.a:756
iny
; original sculpt.a:757
cpy #.loword(576*2)
; original sculpt.a:758
beq :+
.export Reloc_55
Reloc_55:
jmp .loword(L_ReadBackLoop)
:
; original sculpt.a:759
rts
.export L_WaitDmaChars
L_WaitDmaChars:
; original sculpt.a:769
.export Reloc_56
Reloc_56:
jsr .loword(L_WaitVBlank)
.export L_DmaChars
L_DmaChars:
; original sculpt.a:771
lda #.loword(SculptBitMap2>>8)
; original sculpt.a:772
sta DMA0A1H
; original sculpt.a:773
sep #32
.a8
; original sculpt.a:774
stz HDMAEN
; original sculpt.a:775
rep #32
.a16
; original sculpt.a:776
ldy #.loword($8001)
.export L_DrawCharsLoop
L_DrawCharsLoop:
; original sculpt.a:778
lda SculptCharIndex,x
; original sculpt.a:779
lsr a
; original sculpt.a:780
adc #.loword(SculptLogoCharAddr)
; original sculpt.a:781
sta VMADDL
; original sculpt.a:782
lda SculptCharIndex,x
; original sculpt.a:783
adc #.loword(.loword(SculptBitMap2))
; original sculpt.a:784
sta DMA0A1L
; original sculpt.a:785
lda #.loword($20)
; original sculpt.a:786
sta DMA0NUML
; original sculpt.a:787
sty MDMAEN
; original sculpt.a:788
dex
; original sculpt.a:789
dex
; original sculpt.a:790
bmi :+
.export Reloc_57
Reloc_57:
jmp .loword(L_DrawCharsLoop)
:
; original sculpt.a:791
sep #32
.a8
; original sculpt.a:792
lda #.lobyte($80)
; original sculpt.a:793
sta HDMAEN
; original sculpt.a:794
rep #32
.a16
; original sculpt.a:795
rts
.export L_TransferAndClearWindow
L_TransferAndClearWindow:
; original sculpt.a:804
sep #16
.i8
; original sculpt.a:805
ldx #.lobyte(.bankbyte(SculptWindowEdges))
; original sculpt.a:806
stx DMA0A1B
; original sculpt.a:807
stx DMA5A1B
; original sculpt.a:808
lda #.loword(.loword(SculptWindowEdges))
; original sculpt.a:809
sta DMA0A1L
; original sculpt.a:810
lda #.loword(.loword(SculptDmaWindowSpace))
; original sculpt.a:811
sta DMA5A1L
; original sculpt.a:812
lda #.loword(896)
; original sculpt.a:813
sta DMA0NUML
; original sculpt.a:814
sta DMA5NUML
; original sculpt.a:815
ldx #.lobyte(1)
; original sculpt.a:816
ldy #.lobyte($20)
; original sculpt.a:817
lda #.loword(SculptWindowXfer)
; original sculpt.a:818
sta VMADDL
; original sculpt.a:819
stx MDMAEN
; original sculpt.a:820
sta VMADDL
; original sculpt.a:821
sty MDMAEN
; original sculpt.a:822
lda #.loword(.loword(SculptWindowEdges))
; original sculpt.a:823
sta DMA5A1L
; original sculpt.a:824
lda #.loword(896)
; original sculpt.a:825
sta DMA5NUML
; original sculpt.a:826
ldx SculptSourceY
; original sculpt.a:827
bne :+
.export Reloc_58
Reloc_58:
jmp .loword(L_BeginningClear)
:
; original sculpt.a:828
cpx #.lobyte(102)
; original sculpt.a:829
bcc :+
.export Reloc_59
Reloc_59:
jmp .loword(L_SkipForSlash)
:
; original sculpt.a:830
lda #.loword(SculptClearCenter)
; original sculpt.a:831
ldx SculptCompareStep
; original sculpt.a:832
cpx #.lobyte(-1)
; original sculpt.a:833
bne :+
.export Reloc_60
Reloc_60:
jmp .loword(L_ClearAddr)
:
.export L_SkipForSlash
L_SkipForSlash:
; original sculpt.a:835
lda #.loword(SculptClearLeft)
; original sculpt.a:836
ldx SculptColumn
; original sculpt.a:837
cpx SculptSourceX
; original sculpt.a:838
bcs :+
.export Reloc_61
Reloc_61:
jmp .loword(L_ClearAddr)
:
.export L_BeginningClear
L_BeginningClear:
; original sculpt.a:840
lda #.loword(SculptClearRight)
.export L_ClearAddr
L_ClearAddr:
; original sculpt.a:842
sta VMADDL
; original sculpt.a:843
sty MDMAEN
; original sculpt.a:844
rep #16
.i16
; original sculpt.a:845
rts
.export L_SetSource
L_SetSource:
; original sculpt.a:853
stz SculptPointCount
; original sculpt.a:854
lda SculptColumn
; original sculpt.a:855
asl a
; original sculpt.a:856
adc SculptColumn
; original sculpt.a:857
asl a
; original sculpt.a:858
adc SculptColumn
; original sculpt.a:859
adc #.loword(128)
; original sculpt.a:860
lsr a
; original sculpt.a:861
lsr a
; original sculpt.a:862
lsr a
; original sculpt.a:863
sta SculptSourceX
; original sculpt.a:864
ldy #.loword(1)
; original sculpt.a:865
lda SculptColumn
; original sculpt.a:866
sec
; original sculpt.a:867
sbc SculptSourceX
; original sculpt.a:868
bmi :+
.export Reloc_62
Reloc_62:
jmp .loword(L_SetDeltaX)
:
; original sculpt.a:869
eor #.loword($ffff)
; original sculpt.a:870
inc a
; original sculpt.a:871
ldy #.loword(-1)
.export L_SetDeltaX
L_SetDeltaX:
; original sculpt.a:873
dec a
; original sculpt.a:874
sta SculptCompareStep
; original sculpt.a:875
sty SculptDeltaX
; original sculpt.a:876
rts
.export L_TransferRow
L_TransferRow:
; original sculpt.a:886
pea .loword($007e)
; original sculpt.a:887
plb
; original sculpt.a:889
lda SculptColumn
; original sculpt.a:890
and #.loword($7)
; original sculpt.a:891
asl a
; original sculpt.a:892
tax
; original sculpt.a:893
.export Reloc_63
Reloc_63:
lda f:SculptMaskTable,x
; original sculpt.a:894
sta SculptAndMask
; original sculpt.a:895
eor #.loword($ffff)
; original sculpt.a:896
sta SculptOrMask
; original sculpt.a:897
lda SculptColumn
; original sculpt.a:898
and #.loword($fff8)
; original sculpt.a:899
asl a
; original sculpt.a:900
asl a
; original sculpt.a:901
clc
; original sculpt.a:902
adc #.loword((32*32)*10)
; original sculpt.a:903
tay
; original sculpt.a:904
lda #.loword(80)
; original sculpt.a:905
sta SculptCount
.export L_TransferCharLoop
L_TransferCharLoop:
; original sculpt.a:907
lsr a
; original sculpt.a:908
lsr a
; original sculpt.a:909
sbc #.loword(20-1)
; original sculpt.a:910
tax
; original sculpt.a:911
tya
; original sculpt.a:912
sta SculptCharIndex,x
.export L_TransferBitLoop
L_TransferBitLoop:
; original sculpt.a:914
ldx SculptAndMask
; original sculpt.a:915
txa
; original sculpt.a:916
and a:.loword(SculptBitMap1),y
; original sculpt.a:917
sta SculptBits
; original sculpt.a:918
txa
; original sculpt.a:919
and a:.loword(SculptBitMap1+16),y
; original sculpt.a:920
sta SculptBits+2
; original sculpt.a:921
txa
; original sculpt.a:922
and #.loword($ff00)
; original sculpt.a:923
dec a
; original sculpt.a:924
tax
; original sculpt.a:925
cpx SculptBits+2
; original sculpt.a:926
rol a
; original sculpt.a:927
cpx SculptBits+1
; original sculpt.a:928
rol a
; original sculpt.a:929
cpx SculptBits
; original sculpt.a:930
rol a
; original sculpt.a:931
cpx SculptBits-1
; original sculpt.a:932
rol a
; original sculpt.a:933
and #.loword($000f)
; original sculpt.a:934
tax
; original sculpt.a:935
cpx #.loword(5)
; original sculpt.a:936
lda SculptPointCount
; original sculpt.a:937
bit #.loword(2)
; original sculpt.a:938
beq :+
.export Reloc_64
Reloc_64:
jmp .loword(L_CheckEndPoint)
:
; original sculpt.a:939
bcs :+
.export Reloc_65
Reloc_65:
jmp .loword(L_SetPoint)
:
; original sculpt.a:940
cpx #.loword(7)
; original sculpt.a:941
bcs :+
.export Reloc_66
Reloc_66:
jmp .loword(L_DrawOnly)
:
; original sculpt.a:942
.export Reloc_67
Reloc_67:
jmp .loword(L_NextPixel)
.export L_CheckEndPoint
L_CheckEndPoint:
; original sculpt.a:944
bcs :+
.export Reloc_68
Reloc_68:
jmp .loword(L_DrawOnly)
:
; original sculpt.a:945
cpx #.loword(7)
.export L_SetPoint
L_SetPoint:
; original sculpt.a:947
tax
; original sculpt.a:948
lda SculptCount
; original sculpt.a:949
sta SculptPoints,x
; original sculpt.a:950
inx
; original sculpt.a:951
inx
; original sculpt.a:952
stx SculptPointCount
; original sculpt.a:953
bcc :+
.export Reloc_69
Reloc_69:
jmp .loword(L_NextPixel)
:
.export L_DrawOnly
L_DrawOnly:
; original sculpt.a:955
lda SculptOrMask
; original sculpt.a:956
and a:.loword(SculptBitMap2),y
; original sculpt.a:957
ora SculptBits
; original sculpt.a:958
sta a:.loword(SculptBitMap2),y
; original sculpt.a:959
lda SculptOrMask
; original sculpt.a:960
and a:.loword(SculptBitMap2+16),y
; original sculpt.a:961
ora SculptBits+2
; original sculpt.a:962
sta a:.loword(SculptBitMap2+16),y
.export L_NextPixel
L_NextPixel:
; original sculpt.a:964
iny
; original sculpt.a:965
iny
; original sculpt.a:966
inc SculptCount
; original sculpt.a:967
tya
; original sculpt.a:968
bit #.loword($000e)
; original sculpt.a:969
beq :+
.export Reloc_70
Reloc_70:
jmp .loword(L_TransferBitLoop)
:
; original sculpt.a:970
clc
; original sculpt.a:971
adc #.loword((32*32)-16)
; original sculpt.a:972
tay
; original sculpt.a:973
lda SculptCount
; original sculpt.a:974
cmp #.loword(120)
; original sculpt.a:975
bcs :+
.export Reloc_71
Reloc_71:
jmp .loword(L_TransferCharLoop)
:
; original sculpt.a:976
plb
; original sculpt.a:978
rts
.export L_TransferSlash
L_TransferSlash:
; original sculpt.a:988
pea .loword($007e)
; original sculpt.a:989
plb
; original sculpt.a:991
lda SculptColumn
; original sculpt.a:992
and #.loword($fff8)
; original sculpt.a:993
asl a
; original sculpt.a:994
asl a
; original sculpt.a:995
adc #.loword((32*32)*13)
; original sculpt.a:996
tay
; original sculpt.a:997
sta SculptCharIndex
; original sculpt.a:998
adc #.loword(1024)
; original sculpt.a:999
sta SculptCharIndex+2
; original sculpt.a:1000
lda #.loword(104)
; original sculpt.a:1001
sta SculptCount
.export L_TransferBitSlashLoop
L_TransferBitSlashLoop:
; original sculpt.a:1003
lda a:.loword(SculptBitMap1),y
; original sculpt.a:1004
sta a:.loword(SculptBitMap2),y
; original sculpt.a:1005
and #.loword($8080)
; original sculpt.a:1006
sta SculptBits
; original sculpt.a:1007
lda a:.loword(SculptBitMap1+16),y
; original sculpt.a:1008
sta a:.loword(SculptBitMap2+16),y
; original sculpt.a:1009
and #.loword($8080)
; original sculpt.a:1010
sta SculptBits+2
; original sculpt.a:1011
ldx #.loword($7fff)
; original sculpt.a:1012
cpx SculptBits+2
; original sculpt.a:1013
rol a
; original sculpt.a:1014
cpx SculptBits+1
; original sculpt.a:1015
rol a
; original sculpt.a:1016
cpx SculptBits
; original sculpt.a:1017
rol a
; original sculpt.a:1018
cpx SculptBits-1
; original sculpt.a:1019
rol a
; original sculpt.a:1020
and #.loword($000f)
; original sculpt.a:1021
tax
; original sculpt.a:1022
lda SculptPointCount
; original sculpt.a:1023
bit #.loword(2)
; original sculpt.a:1024
beq :+
.export Reloc_72
Reloc_72:
jmp .loword(L_CheckEndSlash)
:
; original sculpt.a:1025
cpx #.loword(11)
; original sculpt.a:1026
bcc :+
.export Reloc_73
Reloc_73:
jmp .loword(L_NextSlash)
:
; original sculpt.a:1027
cpx #.loword(8)
; original sculpt.a:1028
bcs :+
.export Reloc_74
Reloc_74:
jmp .loword(L_NextSlash)
:
; original sculpt.a:1029
bcc :+
.export Reloc_75
Reloc_75:
jmp .loword(L_SetSlash)
:
.export L_CheckEndSlash
L_CheckEndSlash:
; original sculpt.a:1031
cpx #.loword(8)
; original sculpt.a:1032
bcs :+
.export Reloc_76
Reloc_76:
jmp .loword(L_SetSlash)
:
; original sculpt.a:1033
cpx #.loword(11)
; original sculpt.a:1034
bcs :+
.export Reloc_77
Reloc_77:
jmp .loword(L_NextSlash)
:
.export L_SetSlash
L_SetSlash:
; original sculpt.a:1036
tax
; original sculpt.a:1037
lda SculptCount
; original sculpt.a:1038
sta SculptPoints,x
; original sculpt.a:1039
inx
; original sculpt.a:1040
inx
; original sculpt.a:1041
stx SculptPointCount
.export L_NextSlash
L_NextSlash:
; original sculpt.a:1043
iny
; original sculpt.a:1044
iny
; original sculpt.a:1045
inc SculptCount
; original sculpt.a:1046
tya
; original sculpt.a:1047
bit #.loword($000e)
; original sculpt.a:1048
beq :+
.export Reloc_78
Reloc_78:
jmp .loword(L_TransferBitSlashLoop)
:
; original sculpt.a:1049
clc
; original sculpt.a:1050
adc #.loword((32*32)-16)
; original sculpt.a:1051
tay
; original sculpt.a:1052
lda SculptCount
; original sculpt.a:1053
cmp #.loword(120)
; original sculpt.a:1054
bcs :+
.export Reloc_79
Reloc_79:
jmp .loword(L_TransferBitSlashLoop)
:
; original sculpt.a:1055
plb
; original sculpt.a:1057
rts
.export L_DrawDust
L_DrawDust:
; original sculpt.a:1065
pea .loword($007e)
; original sculpt.a:1066
plb
; original sculpt.a:1068
lda a:.loword(SculptWindowEdges)
; original sculpt.a:1069
cmp #.loword($ff00)
; original sculpt.a:1070
bne :+
.export Reloc_80
Reloc_80:
jmp .loword(L_DoneDrawDust)
:
; original sculpt.a:1071
ldx SculptPointCount
; original sculpt.a:1072
stz SculptPoints,x
; original sculpt.a:1073
ldx SculptPoints
; original sculpt.a:1074
bne :+
.export Reloc_81
Reloc_81:
jmp .loword(L_DoneDrawDust)
:
; original sculpt.a:1075
ldy SculptPoints+2
; original sculpt.a:1076
lda #.loword(0)
; original sculpt.a:1077
.export Reloc_82
Reloc_82:
jsr .loword(L_SetWindow)
; original sculpt.a:1078
ldx SculptPoints+4
; original sculpt.a:1079
bne :+
.export Reloc_83
Reloc_83:
jmp .loword(L_DoneDrawDust)
:
; original sculpt.a:1080
ldy SculptPoints+6
; original sculpt.a:1081
lda #.loword(2)
; original sculpt.a:1082
.export Reloc_84
Reloc_84:
jsr .loword(L_SetWindow)
; original sculpt.a:1083
ldx SculptPoints+8
; original sculpt.a:1084
bne :+
.export Reloc_85
Reloc_85:
jmp .loword(L_DoneDrawDust)
:
; original sculpt.a:1085
ldy SculptPoints+10
; original sculpt.a:1086
lda #.loword(0)
; original sculpt.a:1087
.export Reloc_86
Reloc_86:
jsr .loword(L_SetWindow)
.export L_DoneDrawDust
L_DoneDrawDust:
; original sculpt.a:1089
plb
; original sculpt.a:1091
rts
.export L_SetWindow
L_SetWindow:
; original sculpt.a:1103
sta SculptSetA
; original sculpt.a:1104
sty SculptSetY
; original sculpt.a:1105
stx SculptSetX
; original sculpt.a:1106
txa
; original sculpt.a:1107
asl a
; original sculpt.a:1108
asl a
; original sculpt.a:1109
adc SculptSetA
; original sculpt.a:1110
tax
; original sculpt.a:1111
tya
; original sculpt.a:1112
asl a
; original sculpt.a:1113
asl a
; original sculpt.a:1114
adc SculptSetA
; original sculpt.a:1115
sta SculptTemp
; original sculpt.a:1116
ldy #.loword(0)
; original sculpt.a:1117
lda SculptColumn
; original sculpt.a:1118
cmp SculptSourceX
; original sculpt.a:1119
xba
; original sculpt.a:1120
bcs :+
.export Reloc_87
Reloc_87:
jmp .loword(L_ColumnLoop)
:
; original sculpt.a:1121
iny
; original sculpt.a:1122
xba
; original sculpt.a:1123
ora #.loword($ff00)
.export L_ColumnLoop
L_ColumnLoop:
; original sculpt.a:1125
sta a:.loword(SculptWindowEdges),x
; original sculpt.a:1126
inx
; original sculpt.a:1127
inx
; original sculpt.a:1128
inx
; original sculpt.a:1129
inx
; original sculpt.a:1130
cpx SculptTemp
; original sculpt.a:1131
bcs :+
.export Reloc_88
Reloc_88:
jmp .loword(L_ColumnLoop)
:
; original sculpt.a:1132
bne :+
.export Reloc_89
Reloc_89:
jmp .loword(L_ColumnLoop)
:
; original sculpt.a:1133
sty SculptRightLeft
.export L_StartLine1
L_StartLine1:
; original sculpt.a:1135
ldx SculptSetX
; original sculpt.a:1136
tya
; original sculpt.a:1137
cpx SculptSourceY
; original sculpt.a:1138
bne :+
.export Reloc_90
Reloc_90:
jmp .loword(L_StartLine2)
:
; original sculpt.a:1139
bcc :+
.export Reloc_91
Reloc_91:
jmp .loword(L_DoLine1)
:
; original sculpt.a:1140
eor #.loword(1)
.export L_DoLine1
L_DoLine1:
; original sculpt.a:1142
ora SculptSetA
; original sculpt.a:1143
.export Reloc_92
Reloc_92:
jsr .loword(L_LineFromX)
.export L_StartLine2
L_StartLine2:
; original sculpt.a:1145
ldx SculptSetY
; original sculpt.a:1146
lda SculptRightLeft
; original sculpt.a:1147
cpx SculptSourceY
; original sculpt.a:1148
bne :+
.export Reloc_93
Reloc_93:
jmp .loword(L_DoneLine)
:
; original sculpt.a:1149
bcs :+
.export Reloc_94
Reloc_94:
jmp .loword(L_DoLine2)
:
; original sculpt.a:1150
eor #.loword(1)
.export L_DoLine2
L_DoLine2:
; original sculpt.a:1152
ora SculptSetA
.export L_LineFromX
L_LineFromX:
; original sculpt.a:1163
sta SculptByteOffset
; original sculpt.a:1164
lda SculptColumn
; original sculpt.a:1165
sta SculptCurrentColumn
; original sculpt.a:1166
txa
; original sculpt.a:1167
asl a
; original sculpt.a:1168
asl a
; original sculpt.a:1169
adc SculptByteOffset
; original sculpt.a:1170
sta SculptCurrentRow
; original sculpt.a:1171
ldy #.loword(4-1)
; original sculpt.a:1172
txa
; original sculpt.a:1173
sec
; original sculpt.a:1174
sbc SculptSourceY
; original sculpt.a:1175
bmi :+
.export Reloc_95
Reloc_95:
jmp .loword(L_SetDeltaY)
:
; original sculpt.a:1176
eor #.loword($ffff)
; original sculpt.a:1177
inc a
; original sculpt.a:1178
ldy #.loword(-5)
.export L_SetDeltaY
L_SetDeltaY:
; original sculpt.a:1180
sta SculptAddStep
; original sculpt.a:1181
lsr a
; original sculpt.a:1182
tax
; original sculpt.a:1183
sty SculptDeltaY
; original sculpt.a:1184
ldy SculptCurrentRow
; original sculpt.a:1185
.export Reloc_96
Reloc_96:
jmp .loword(L_LineEntry)
.export L_AdvanceLine
L_AdvanceLine:
; original sculpt.a:1187
txa
; original sculpt.a:1188
adc SculptAddStep
; original sculpt.a:1189
tax
.export L_OverflowLoop
L_OverflowLoop:
; original sculpt.a:1191
sbc SculptCompareStep
; original sculpt.a:1192
bcs :+
.export Reloc_97
Reloc_97:
jmp .loword(L_DoneOverflow)
:
; original sculpt.a:1193
tax
; original sculpt.a:1194
tya
; original sculpt.a:1195
adc SculptDeltaY
; original sculpt.a:1196
cmp #.loword(224*4)
; original sculpt.a:1197
bcc :+
.export Reloc_98
Reloc_98:
jmp .loword(L_DoneLine)
:
; original sculpt.a:1198
tay
.export L_LineEntry
L_LineEntry:
; original sculpt.a:1200
lda a:.loword(SculptWindowEdges),y
; original sculpt.a:1201
and #.loword($ff00)
; original sculpt.a:1202
ora SculptCurrentColumn
; original sculpt.a:1203
sta a:.loword(SculptWindowEdges),y
; original sculpt.a:1204
txa
; original sculpt.a:1205
.export Reloc_99
Reloc_99:
jmp .loword(L_OverflowLoop)
.export L_DoneOverflow
L_DoneOverflow:
; original sculpt.a:1207
lda SculptCurrentColumn
; original sculpt.a:1208
adc SculptDeltaX
; original sculpt.a:1209
sta SculptCurrentColumn
; original sculpt.a:1210
cmp #.loword(256)
; original sculpt.a:1211
bcs :+
.export Reloc_100
Reloc_100:
jmp .loword(L_AdvanceLine)
:
.export L_DoneLine
L_DoneLine:
; original sculpt.a:1213
rts
