namespace DoomSNESed {
    // rage.a RAGE3000 runs after Title. RAGE4000, reached by an in-game
    // restart, bypasses it. Keep the existing map operand at $5F:FABA.
    // The disabled episode page provides exactly 40 bytes in the menu bank.
    internal static class NewGamePrompt {
        internal const byte Marker=0xd7;
        const int Boot=NativeStartupFlow.StartMap-3,PostDrawC=0x1c01d5;
        static readonly byte[] NativeStart={0xc2,0x20,0xa9};
        static readonly byte[] Ask={0x4c,0x7c,0xa9};                 // JMP $A97C
        internal static readonly byte[] Open={0x20,0x8b,0xa9};       // JSR $A98B
        internal static readonly byte[] Program={
            0xc2,0x20,                                             // REP #$20
            0xa9,0x00,0x50,0x8d,0xee,0x06,                        // MenuSkillLevel = pause + first-open flag
            0xaf,0xba,0xfa,0x5f,0x4c,0xbc,0xfa,                   // original map and RAGE4000
            0x20,0x12,0xa8,                                       // translate current difficulty to row
            0x2c,0xee,0x06,0x50,0x0c,                             // BVC ordinary pause
            0x8d,0xee,0x06,0x68,                                  // save row (consumes flags), pop JSR
            0xa9,0x5f,0x00,0x85,0x84,                             // MenuData bank
            0x4c,0xcb,0xa7,                                       // _RLEMCSkillMenu
            0x60,0,0,0,0
        };
        // rlgsu.a _RLGSUPostDrawC runs from work RAM at the safe pause
        // boundary, after the display is enabled. Never jump into cartridge
        // ROM from the active draw loop. Only the $1000 pause bit is tested.
        // Ordinary MenuSkillLevel values are 0..4 and contribute no bits.
        static readonly byte[] NativePause={
            0xad,0xf4,6,0x29,0,0x10,0xf0,9,0x24,0x33,0x10,5,0xa9,0,0x40,0x14,0x2b
        };
        static readonly byte[] FirstPause={
            0xad,0xf4,6,0x0d,0xee,6,                               // PlayerJoy | MenuSkillLevel
            0x29,0,0x10,0x24,0x33,0x10,4,                          // pause bit, wait for FrameCount < 0
            0x0a,0x0a,0x14,0x2b                                   // $1000 -> rlfHalt, TRB RLFlags
        };
        internal static bool Matches(byte[] image){
            return Bin.Matches(image,Boot,Ask)&&Bin.Matches(image,PostDrawC,FirstPause)
                &&Bin.Matches(image,NewGameChoices.Episode,Program)
                &&Bin.Matches(image,NewGameChoices.Open,Open)
                &&image[NewGameChoices.Skill+17]==Marker;
        }
        internal static bool Allowed(EngineSettings settings,byte[] source){
            // A practice list or a recorded demo controls its own first map.
            if(XbandRoulette.Get(settings,source))return false;
            var demo=NativeDemoOptions.Current(settings,source);
            return demo==null||!demo.Enabled||demo.Removed;
        }
        internal static void Change(Rom rom,byte[] image,bool enabled){
            Bin.Require(Bin.Matches(image,Boot,enabled?NativeStart:Ask)
                &&Bin.Matches(image,PostDrawC,enabled?NativePause:FirstPause)
                &&Bin.Matches(image,PostDrawC+NativePause.Length,new byte[]{0xa9,1,0,0x14,0x2b,0x60}),
                "The title or pause routine has an unknown layout. Cannot change the initial difficulty prompt.");
            NewGameChoices.Write(rom,image,Boot,enabled?Ask:NativeStart);
            NewGameChoices.Write(rom,image,PostDrawC,enabled?FirstPause:NativePause);
        }
    }
}
