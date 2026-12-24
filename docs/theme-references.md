# Appearance references

The Mac styles use original vector drawing; no Apple system artwork or fonts
are bundled.

- Mac OS 9 Platinum: the Platinum appearance and window controls described in
  Apple's [Mac OS 8 Human Interface Guidelines](https://dev.os9.ca/techpubs/mac/pdf/HIGOS8Guidelines.pdf),
  and the archived [Mac OS 9 Book](https://vintageapple.org/macbooks/pdf/Mac_OS_9__Book_2000.pdf).
- Early Mac OS X Aqua: Apple's [Aqua Human Interface Guidelines (2002)](https://aresluna.org/ui-style-guides/Apple%20Mac/Aqua%20Human%20Interface%20Guidelines%20%282002%29.pdf).

These are Windows application themes with Windows lifecycle behavior, using
available Windows fonts. They are not macOS executable builds or system-wide
desktop themes.

GitHub renders repository Markdown and supplies heading navigation, as described
in [About READMEs](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/about-readmes).
The manual also has a generated static HTML entry point for a docs-folder site.


## Windows Media Player Visualizer

The local DoomSNESRecomp launcher uses `draw_crt_background` in
`recomp-ui/src/common/backends/imgui/launcher_imgui.cpp`. It updates a small
texture and filters it as it draws the window. The tools use their own C#
plasma and tunnel calculations with the saved RGB tint. Theme ID 11 and the
existing RGB settings file remain compatible.

`VisualizerComposition` schedules a shared 128 x 80 BGRA texture at a target
of 30 frames per second on the UI thread. The optional x64 helper in
`native/src/visualizer.cpp` uses D3D11 and DirectComposition to scale the
texture in each form's own composition tree. A second layer holds static text
and tint. Layout changes rebuild the artwork and clip regions. Interactive
controls and previews paint directly through the openings. The application
creates no visualizer popup and never samples the desktop.

A theme picker can reuse the graphics device between previews. Changing themes
disposes of all previous scenes. Hiding or minimizing a window releases its
scene until it is visible again. Hardware acceleration is preferred, with WARP
available as a software fallback. If composition is unavailable, the C# path
animates the banner and color preview. The Windows Media Player name describes
the appearance. The tools use no Microsoft skin assets or audio analysis.
