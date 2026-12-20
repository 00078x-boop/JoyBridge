using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Globalization;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading;

static class Native {
 [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr w,int id,uint mod,uint vk);
 [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr w,int id);
 [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr w,int mode);
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr w);
 [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr w, out int pid);
 [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr w, out R rect);
 [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr w, ref Point p);
 [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr w,IntPtr after,int x,int y,int width,int height,uint flags);
 [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] public static extern IntPtr GetStyle(IntPtr w,int index);
 [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")] public static extern IntPtr SetStyle(IntPtr w,int index,IntPtr style);
 [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);
 [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
 [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr w,int m,IntPtr a,IntPtr b);
 [DllImport("xinput1_4.dll")] public static extern uint XInputGetState(uint n,out Pad p);
 [StructLayout(LayoutKind.Sequential)] public struct Pad { public uint packet; public ushort buttons; public byte lt,rt; public short x,y,rx,ry; }
 public struct R { public int l,t,r,b; }
 public static int Foreground(){int id; GetWindowThreadProcessId(GetForegroundWindow(),out id);return id;}
 public static bool Key(Keys k){return (GetAsyncKeyState((int)k)&0x8000)!=0;}
 public static Rectangle Client(IntPtr w){
   R r; Point p=Point.Empty;
   if(!GetClientRect(w,out r)||!ClientToScreen(w,ref p)||r.r<320||r.b<200) return Rectangle.Empty;
   return new Rectangle(p.X,p.Y,r.r,r.b);
 }
}

// SDL is used for the shelf only. Release the DualSense before starting PCSX2.
static class ShelfPad {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr LoadLibraryEx(string path,IntPtr f,uint flags);
 [DllImport("SDL3.dll",CallingConvention=CallingConvention.Cdecl)]static extern byte SDL_SetHint(string key,string value);
 public static void Use(string folder){
   string dll=Path.Combine(folder,"SDL3.dll");
   if(!File.Exists(dll)||LoadLibraryEx(dll,IntPtr.Zero,0x900)==IntPtr.Zero){failed=true;return;}
   try{SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS","1");}
   catch(EntryPointNotFoundException){failed=true;}
 }
 public static bool Attached {get{return pad!=IntPtr.Zero;}}
 const string lib="SDL3.dll";
 [DllImport(lib)]static extern byte SDL_InitSubSystem(uint flag);
 [DllImport(lib)]static extern void SDL_QuitSubSystem(uint flag);
 [DllImport(lib)]static extern IntPtr SDL_GetGamepads(out int count);
 [DllImport(lib)]static extern IntPtr SDL_OpenGamepad(uint id);
 [DllImport(lib)]static extern byte SDL_GamepadConnected(IntPtr p);
 [DllImport(lib)]static extern void SDL_CloseGamepad(IntPtr p);
 [DllImport(lib)]static extern void SDL_UpdateGamepads();
 [DllImport(lib)]static extern void SDL_free(IntPtr ptr);
 [DllImport(lib)]static extern byte SDL_GetGamepadButton(IntPtr p,int button);
 [DllImport(lib)]static extern short SDL_GetGamepadAxis(IntPtr p,int axis);
 static bool init,failed;static IntPtr pad;static int since=-25;
 public static void Close(){
   if(pad!=IntPtr.Zero)SDL_CloseGamepad(pad);pad=IntPtr.Zero;
   if(init)SDL_QuitSubSystem(0x2000);init=false;since=-25;
 }
 public static int Read(int frame){
   if(failed)return 0;
   try{
      if(!init){init=SDL_InitSubSystem(0x2000)!=0;if(!init){failed=true;return 0;}}
      SDL_UpdateGamepads();
      if(pad!=IntPtr.Zero&&SDL_GamepadConnected(pad)==0){SDL_CloseGamepad(pad);pad=IntPtr.Zero;}
      if(pad==IntPtr.Zero&&frame-since>=25){
         int n;since=frame;IntPtr ids=SDL_GetGamepads(out n);
         if(ids!=IntPtr.Zero){if(n>0)pad=SDL_OpenGamepad((uint)Marshal.ReadInt32(ids));SDL_free(ids);}
      }
      if(pad==IntPtr.Zero)return 0;
      short y=SDL_GetGamepadAxis(pad,1);
      return (SDL_GetGamepadButton(pad,11)!=0||y< -22000?1:0) |
             (SDL_GetGamepadButton(pad,12)!=0||y>22000?2:0) |
             (SDL_GetGamepadButton(pad,0)!=0?4:0) | (SDL_GetGamepadButton(pad,1)!=0?8:0) |
             (SDL_GetGamepadButton(pad,13)!=0||SDL_GetGamepadAxis(pad,0)< -17500?256:0) |
             (SDL_GetGamepadButton(pad,14)!=0||SDL_GetGamepadAxis(pad,0)>17500?512:0);
   }catch(DllNotFoundException){failed=true;}catch(EntryPointNotFoundException){failed=true;}
   return 0;
 }
}
class Pose {
 public uint scene; public float[] v=new float[10];
 public bool Valid(){
   return v.All(x=>!float.IsNaN(x)&&Math.Abs(x)<100000) && v[9]>0 && v[9]<180 &&
      v.Take(3).Any(x=>x!=0)&&v.Skip(3).Take(3).Any(x=>x!=0);
 }
 public static Pose Read(MemoryMappedViewAccessor m,int now){
   if(m==null)return null;
   var seq=m.ReadInt32(8);
   if(seq==0||(seq&1)!=0 || unchecked((uint)(now-m.ReadInt32(12)))>700)return null;
   var p=new Pose{scene=m.ReadUInt32(16)};
   m.ReadArray<float>(20,p.v,0,10);
   Thread.MemoryBarrier();
   return m.ReadInt32(8)==seq && p.Valid()?p:null;
 }
 public bool Matches(Pose p){
   if(p==null||!Valid()||!p.Valid()||scene!=p.scene)return false;
   for(int i=0;i<10;i++){
     double d=Math.Abs(p.v[i]-v[i]);
     if(i>=6 && i<=8)d=Math.Abs(Math.IEEERemainder(d,Math.PI*2));
     if(d>(i<3?0.65:i<6?0.18:i<9?0.065:0.6))return false;
   }
   return true;
 }
 public void Save(string file){
   File.WriteAllText(file,scene+" "+String.Join(" ",v.Select(f=>f.ToString("R",CultureInfo.InvariantCulture))));
 }
 public static Pose Load(string file){
   if(!File.Exists(file))return null;
   string[] s=File.ReadAllText(file).Trim().Split(' '); Pose p=new Pose();
   if(s.Length!=11||!UInt32.TryParse(s[0],out p.scene))return null;
   for(int i=0;i<10;i++)if(!float.TryParse(s[i+1],NumberStyles.Float,CultureInfo.InvariantCulture,out p.v[i]))return null;
   return p.Valid()?p:null;
 }
}

