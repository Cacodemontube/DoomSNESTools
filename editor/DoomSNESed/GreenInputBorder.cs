using System;using System.Drawing;using System.Runtime.CompilerServices;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace DoomSNESed {
 // Keep Windows' text editing/accessibility, but paint the one-pixel frame in
 // the green theme instead of letting the OS accent underline leak through.
 internal static class GreenInputBorder {
  static readonly ConditionalWeakTable<TextBoxBase,Frame> Frames=new ConditionalWeakTable<TextBoxBase,Frame>();
  internal static void Apply(TextBoxBase input){if(input==null||(input.Name!="RomInput"&&input.Name!="PWADInput"))return;Frames.GetValue(input,c=>new Frame(c)).Set(ThemePreferences.Mode==0);}
  sealed class Frame:NativeWindow {
   readonly TextBoxBase owner;BorderStyle previous;bool active;
   [DllImport("uxtheme.dll",CharSet=CharSet.Unicode)]static extern int SetWindowTheme(IntPtr window,string app,string classes);
   [DllImport("user32.dll")]static extern IntPtr GetWindowDC(IntPtr window);
   [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr window,IntPtr dc);
   internal Frame(TextBoxBase control){owner=control;owner.HandleCreated+=delegate{if(active)Attach();};owner.HandleDestroyed+=delegate{if(Handle!=IntPtr.Zero)ReleaseHandle();};}
   internal void Set(bool enabled){
    if(enabled==active){if(active)Paint();return;}
    if(enabled){previous=owner.BorderStyle;active=true;owner.BorderStyle=BorderStyle.FixedSingle;if(owner.IsHandleCreated)Attach();}
    else{active=false;if(Handle!=IntPtr.Zero)ReleaseHandle();if(owner.IsHandleCreated)SetWindowTheme(owner.Handle,null,null);owner.BorderStyle=previous;owner.Invalidate();}
   }
   void Attach(){if(owner.IsDisposed)return;if(Handle!=owner.Handle){if(Handle!=IntPtr.Zero)ReleaseHandle();AssignHandle(owner.Handle);}SetWindowTheme(owner.Handle,"","");Paint();}
   void Paint(){if(!active||owner.IsDisposed||Handle==IntPtr.Zero)return;IntPtr dc=GetWindowDC(Handle);if(dc==IntPtr.Zero)return;try{using(var g=Graphics.FromHdc(dc))ControlPaint.DrawBorder(g,new Rectangle(0,0,owner.Width,owner.Height),owner.Focused?Theme.Accent:Theme.Border,ButtonBorderStyle.Solid);}finally{ReleaseDC(Handle,dc);}}
   protected override void WndProc(ref Message message){base.WndProc(ref message);if(message.Msg==0x85||message.Msg==7||message.Msg==8||message.Msg==0xf||message.Msg==0x318)Paint();}
  }
 }
}
