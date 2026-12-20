using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;

sealed class Detector {
 readonly byte[] marker,hero;
 public Detector(string directory){
   string signature=Path.Combine(directory,"shadow.rgb");
   if(File.Exists(signature))marker=File.ReadAllBytes(signature);
   string panel=Path.Combine(directory,"painel.rgb");
   if(File.Exists(panel))hero=File.ReadAllBytes(panel);
 }
 public static void Reference(string directory,string art,string logo){
    using(var bg=Image.FromFile(art))using(var name=File.Exists(logo)?Image.FromFile(logo):null)
    using(var tile=Cover.Render(bg,name,false,false,"")){
       File.WriteAllBytes(Path.Combine(directory,"shadow.rgb"),Cover.Signature(tile,new Rectangle(Point.Empty,tile.Size)));
       using(var panel=Cover.Render(bg,name,true,false,""))
         File.WriteAllBytes(Path.Combine(directory,"painel.rgb"),Cover.Signature(panel,new Rectangle(Point.Empty,panel.Size)));
    }
 }
 public static double Similar(byte[] a,byte[] b){
    if(a==null||b==null||a.Length!=360||b.Length!=360)return 0;
    double av=a.Average(x=>(double)x),bv=b.Average(x=>(double)x),ab=0,aa=0,bb=0;
    for(int i=0;i<a.Length;i++){double x=a[i]-av,y=b[i]-bv;aa+=x*x;bb+=y*y;ab+=x*y;}
    return ab/Math.Sqrt(Math.Max(1,aa*bb));
 }
 public static int Highlight(Bitmap strip){
    double best=0,next=0;int slot=0;
    for(int i=0;i<3;i++){
       double peak=0;
       for(int y=0;y<strip.Height;y++){
          double sum=0;
          for(int k=0;k<12;k++){
             int x=(int)((i+.17+.055*k)*strip.Width/3);
             var c=strip.GetPixel(x,y);sum+=(c.R+c.G+c.B)/36.0;
          }
          peak=Math.Max(peak,sum);
       }
       if(peak>best){next=best;best=peak;slot=i+1;}else next=Math.Max(next,peak);
    }
    return best>43&&best>next*1.25&&best-next>15?slot:0;
 }
 public static Rectangle[] Views(Rectangle area){
    int h=Math.Min(area.Height,(int)Math.Round(area.Width*550d/880)),w=h*880/550;
    var scaled=new Rectangle(area.X+(area.Width-w)/2,area.Y+(area.Height-h)/2,w,h);
    int wh=area.Width*550/880;
    var wide=new Rectangle(area.X,area.Y+(area.Height-wh)/2,area.Width,wh);
    int hh=area.Height*880/550;
    var tall=new Rectangle(area.X+(area.Width-hh)/2,area.Y,hh,area.Height);
    return new[]{area,scaled,wide,tall}.Where(r=>area.Contains(Cover.At(r,128,368,624,82))).Distinct().ToArray();
 }
 public Rectangle View;
 public double Score,Panel;
 public static IEnumerable<Rectangle> Frames(Rectangle area){
    foreach(var r in Views(area))foreach(int zoom in new[]{100,90,95,105,85,110,80}){
       int w=(int)Math.Round(r.Width*zoom/100d),h=(int)Math.Round(r.Height*zoom/100d);
       var view=new Rectangle(r.X+(r.Width-w)/2,r.Y+(r.Height-h)/2,w,h);
       if(area.Contains(Cover.At(view,116,87,648,362)))yield return view;
    }
 }
 public bool Scan(Rectangle area){
    Score=Panel=0;View=Rectangle.Empty;
    if(area.Width<640||area.Height<360)return false;
    var views=Frames(area).Distinct().ToArray();
    if(views.Length==0)return false;
    var union=views.Select(r=>Cover.At(r,128,369,202,70)).Aggregate(Rectangle.Union);
    using(var t=Cover.Capture(union)){
       if(t==null)return false;
       foreach(var r in views){
          var crop=Cover.At(r,128,369,202,70);
          crop.Offset(-union.X,-union.Y);
          double s=Similar(marker,Cover.Signature(t,crop));
          if(s>Score&&s>.50){Score=s;View=r;}
          if(Score>.90)break;
       }
    }
    return !View.IsEmpty;
 }
 public static int Select(int strip,double score,bool reference){
    if(!reference)return strip;
    if(score>=.72)return 1;
    if(score<.50&&strip>=2)return strip;
    return 0;
 }
 [DllImport("user32.dll")]static extern IntPtr GetDC(IntPtr w);
 [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr w,IntPtr dc);
 [DllImport("gdi32.dll")]static extern int SetStretchBltMode(IntPtr dc,int mode);
 [DllImport("gdi32.dll")]static extern bool StretchBlt(IntPtr dest,int x,int y,int w,int h,IntPtr source,int sx,int sy,int sw,int sh,uint rop);
 static byte[] PanelSample(Rectangle area){
    if(!SystemInformation.VirtualScreen.Contains(area))return null;
    using(var small=new Bitmap(120,100,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
       using(var g=Graphics.FromImage(small)){
          var src=GetDC(IntPtr.Zero);
          if(src==IntPtr.Zero)return null;
          try{
             var dst=g.GetHdc();
             try{
                SetStretchBltMode(dst,3);
                if(!StretchBlt(dst,0,0,small.Width,small.Height,src,area.X,area.Y,area.Width,area.Height,0x00CC0020))return null;
             }finally{g.ReleaseHdc(dst);}
          }finally{ReleaseDC(IntPtr.Zero,src);}
       }
       return Cover.Signature(small,new Rectangle(Point.Empty,small.Size));
    }
 }
 public int Read(){
    if(View.IsEmpty)return 0;
    int key;
    using(var strip=Cover.Capture(Cover.At(View,126,444,627,5)))key=strip==null?0:Highlight(strip);
    if(hero==null||hero.Length!=360)return key;
    var sample=PanelSample(Cover.At(View,116,87,648,280));
    if(sample==null)return 0;
    Panel=Similar(hero,sample);
    return Select(key,Panel,true);
 }
}
sealed class LaunchFocus {
 public enum Step {Wait,Request,Minimize,Confirmed,Expired}
 int since=-1,next=0,retryMin=0;
 public static bool Other(int fg,int game,int emulator,int helper){
    return fg!=0&&fg!=game&&fg!=emulator&&fg!=helper;
 }
 public Step Check(int elapsed,bool focused,bool visible,bool minimized){
    if(focused&&visible&&minimized){
       if(since<0)since=elapsed;
       if(elapsed-since>=1800)return Step.Confirmed;
    }else since=-1;
    if(elapsed>=12000)return Step.Expired;
    if(focused&&!minimized&&elapsed>=retryMin){
       retryMin=elapsed+800;
       return Step.Minimize;
    }
    if((focused&&visible)||elapsed<next)return Step.Wait;
    next=elapsed+250;
    return Step.Request;
 }
}
sealed class Session:NativeWindow,IDisposable {
 LaunchFocus focus;
 IntPtr positioned;
 [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr w,int mode);
 [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point pt);
 [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr w);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr w);
 bool minimizedByUs,wasZoomed,reportedLoss,ourExit,lastActive;
 bool VisibleOnDisplay(Rectangle rect,int pid){
    Rectangle r=Rectangle.Intersect(rect,display);
    if(r.Width<display.Width*0.85||r.Height<display.Height*0.85)return false;
    for(int k=0;k<3;k++){
       int owner;
       var pt=new Point(r.Left+r.Width*(k+1)/4,r.Top+r.Height*(k+1)/4);
       Native.GetWindowThreadProcessId(WindowFromPoint(pt),out owner);
       if(owner!=pid)return false;
    }
    return true;
 }
 void RestoreGame(bool front){
    if(gta==null||gta.HasExited)return;
    if(minimizedByUs&&IsIconic(window)){
       ShowWindowAsync(window,front?(wasZoomed?3:9):4);
       Note("Restauração do GTA solicitada");
    }
    minimizedByUs=false;
    if(front){Native.SetForegroundWindow(window);exitDelay=18;}
 }
 readonly Profile profile; readonly Detector detect; readonly NotifyIcon tray; readonly Timer timer=new Timer{Interval=22};
 Process gta,emu;MemoryMappedFile map;MemoryMappedViewAccessor m;IntPtr window;
 bool registered,menu,blocked,ready,stopping,fullscreen,armed,loggedPad;
 int frame,previous,misses,slot,exitDelay,delay,awaitBack;Rectangle display;
 DateTime boot;bool loadMenu;
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr window);
 [DllImport("user32.dll")]static extern bool IsWindowEnabled(IntPtr window);
 static void Note(string line){try{File.AppendAllText(Path.Combine(Profile.Home,"session.log"),DateTime.Now.ToString("s")+" "+line+Environment.NewLine);}catch(IOException){}}
 public Session(Profile p){
   profile=p;detect=new Detector(Profile.Home);CreateHandle(new CreateParams());
   ShelfPad.Use(Path.GetDirectoryName(profile.Emulator));
   tray=new NotifyIcon{Icon=SystemIcons.Application,Text="JoyBridge • aguardando GTA",Visible=true};
   var mode=new MenuItem("Abrir o menu do Shadow na próxima vez");
   mode.Click+=delegate{loadMenu=!loadMenu;mode.Checked=loadMenu;};
   tray.ContextMenu=new ContextMenu(new MenuItem[]{mode,
    new MenuItem("Pasta dos saves",delegate{if(Directory.Exists(profile.States))Process.Start("explorer.exe","\""+profile.States+"\"");}),
    new MenuItem("Sair do Shadow  (F2)",delegate{Shutdown();}),
    new MenuItem("Encerrar JoyBridge",delegate{if(emu==null)Application.Exit();else Warn("Feche o Shadow com F2.");})});
   tray.ContextMenu.Popup+=delegate{mode.Checked=loadMenu;};
   timer.Tick+=delegate{try{Tick();}catch(Exception e){Note(e.GetType().Name+" na sessão");timer.Stop();if(m!=null)m.Write(4,0);Warn("Confira a conexão com o GTA e reabra o JoyBridge.");Application.Exit();}};
   timer.Start();
 }
 void Warn(string message){tray.ShowBalloonTip(3500,"JoyBridge",message,ToolTipIcon.Info);}
 void Connect(){
   foreach(var proc in Process.GetProcessesByName("vodka")){
     try{
       if(!String.Equals(proc.MainModule.FileName,profile.Game,StringComparison.OrdinalIgnoreCase)||proc.MainWindowHandle==IntPtr.Zero)continue;
       window=proc.MainWindowHandle;gta=proc;
       map=MemoryMappedFile.CreateOrOpen(@"Local\ConsolePS2_v2_"+gta.Id,72);
       m=map.CreateViewAccessor(0,72);m.Write(68,0);m.Write(0,Environment.TickCount);m.Write(4,7);
       tray.Text="JoyBridge • aguardando VISE";Note("GTA conectado");return;
     }catch(System.ComponentModel.Win32Exception){continue;}
   }
 }
 void Key(bool on){
    if(on&&!registered)registered=Native.RegisterHotKey(Handle,302,0x4000,(uint)Keys.F2);
    if(!on&&registered){Native.UnregisterHotKey(Handle,302);registered=false;}
 }
 protected override void WndProc(ref Message msg){
    if(msg.Msg==0x312&&msg.WParam.ToInt32()==302){
       if(emu!=null&&!emu.HasExited){int fg=Native.Foreground();if(fg==emu.Id||fg==gta.Id)Shutdown();}return;
    }
    base.WndProc(ref msg);
 }
 void Shutdown(){
    if(emu==null||emu.HasExited||stopping)return;
    emu.Refresh();IntPtr h=emu.MainWindowHandle;
    if(h==IntPtr.Zero||!IsWindowEnabled(h))return;
    stopping=emu.CloseMainWindow();ourExit=stopping;delay=0;Note("Saída normal solicitada");
 }
 void Launch(){
    if(emu!=null||gta==null||Native.Foreground()!=gta.Id||!ready||!menu||slot!=1)return;
    if(Process.GetProcessesByName("pcsx2-qt").Length!=0){Warn("Já existe uma sessão do PCSX2.");return;}
    string state=loadMenu||Native.Key(Keys.ShiftKey)?null:profile.Resume();loadMenu=false;
    display=Screen.FromHandle(window).Bounds;
    boot=DateTime.UtcNow;ShelfPad.Close();m.Write(4,1);m.Write(0,Environment.TickCount);
    try{
       emu=Process.Start(new ProcessStartInfo(profile.Emulator,profile.Args(state)){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(profile.Emulator)});
    }catch(System.ComponentModel.Win32Exception){m.Write(4,0);Warn("Falha ao iniciar o PCSX2.");return;}
    tray.Text="JoyBridge • F2 para salvar e sair";Note(state==null?"Shadow • menu inicial":"Shadow • retomada solicitada");
    fullscreen=stopping=armed=minimizedByUs=reportedLoss=false;delay=0;focus=new LaunchFocus();positioned=IntPtr.Zero;
    wasZoomed=IsZoomed(window);ourExit=lastActive=false;
 }
 void During(int fg){
    if(emu.HasExited){
       Key(false);m.Write(68,0);m.Write(4,0);
       bool back=fg==0||fg==emu.Id||fg==gta.Id||fg==Process.GetCurrentProcess().Id;
       emu.Dispose();emu=null;
       try{profile.Remember(boot);Note(profile.Resume()==null?"Sem estado confirmado":"Retomada disponível");}
       catch(IOException){Note("Estado indisponível");}
       menu=false;slot=0;blocked=true;misses=0;exitDelay=0;
       RestoreGame(back||minimizedByUs&&(ourExit||lastActive));
       tray.Text="JoyBridge • retorno ao GTA";return;
    }
    m.Write(4,1);
    bool sessionActive=fg==emu.Id||fg==gta.Id;
    if(fg!=0)lastActive=sessionActive;
    Key(sessionActive&&!stopping);
    if(stopping&&++delay>200){stopping=ourExit=false;delay=0;}
    if(sessionActive&&!registered&&Native.Key(Keys.F2)&&!stopping)Shutdown();
    if(stopping||gta.HasExited)return;
    if(fullscreen){
       if(minimizedByUs&&!reportedLoss&&frame%25==0&&(!IsIconic(window)||fg==gta.Id)){
          reportedLoss=true;Note("GTA restaurado antes da saída do Shadow");
       }
       return;
    }
    if(LaunchFocus.Other(fg,gta.Id,emu.Id,helperPid)){
       m.Write(68,0);fullscreen=true;Note("Troca de aplicativo durante a abertura. Foco liberado.");return;
    }
    if(DateTime.UtcNow-boot<TimeSpan.FromMilliseconds(350))return;
    emu.Refresh();IntPtr h=emu.MainWindowHandle;
    if(h==IntPtr.Zero||!IsWindowEnabled(h)||!IsWindowVisible(h))return;
    if(emu.MainWindowTitle.IndexOf("Colossus",StringComparison.OrdinalIgnoreCase)<0)return;
    Rectangle current=Native.Client(h);if(current.Width<480)return;
    if(positioned!=h){
       if(!IsIconic(h)&&current!=display)Native.SetWindowPos(h,IntPtr.Zero,display.X,display.Y,display.Width,display.Height,0x54);
       positioned=h;focus=new LaunchFocus();focusWatch=DateTime.UtcNow;
    }
    bool active=Native.GetForegroundWindow()==h&&!IsIconic(h);
    bool visible=active&&VisibleOnDisplay(current,emu.Id);
    bool iconic=IsIconic(window);
    var action=focus.Check((int)(DateTime.UtcNow-focusWatch).TotalMilliseconds,active,visible,iconic);
    if(action==LaunchFocus.Step.Minimize){
       m.Write(68,0);
       if(Native.GetForegroundWindow()==h&&ShowWindowAsync(window,7)){
          if(!minimizedByUs)Note("Minimização do GTA solicitada");
          minimizedByUs=true;
       }
       return;
    }
    if(action==LaunchFocus.Step.Request){
       if(IsIconic(h))ShowWindowAsync(h,9);
       if(active&&!visible){
          Native.SetWindowPos(h,IntPtr.Zero,display.X,display.Y,display.Width,display.Height,0x4050);
       }else if(fg==gta.Id){
          m.Write(60,emu.Id);m.Write(64,unchecked((int)h.ToInt64()));
          System.Threading.Thread.MemoryBarrier();m.Write(68,Environment.TickCount);
       }else if(fg==0||fg==helperPid)Native.SetForegroundWindow(h);
       return;
    }
    if(active)m.Write(68,0);
    if(action==LaunchFocus.Step.Wait)return;
    m.Write(68,0);fullscreen=true;
    if(action==LaunchFocus.Step.Confirmed)Note("Shadow visível em três pontos com GTA minimizado por 1,8 s");
    else {Note("Visibilidade não confirmada. Foco="+active+" visível="+visible+" minimizado="+iconic);Warn("Selecione o Shadow na barra de tarefas ou use F2 para voltar.");}
 }
 DateTime focusWatch;
 readonly int helperPid=Process.GetCurrentProcess().Id;
 void Tick(){
    frame++;if(gta==null){if(frame%25==1)Connect();return;}
    int fg=Native.Foreground();m.Write(0,Environment.TickCount);
    if(gta.HasExited&&emu==null){Application.Exit();return;}
    if(emu!=null){During(fg);return;}
    if(!ready){
       if(m.ReadInt32(4)!=8){if(frame%60==0)m.Write(4,7);return;}
       ready=true;Note("Auxiliar 0.2.4 local conectado à ponte");tray.Text="JoyBridge • pronto";
    }
    var pose=Pose.Read(m,Environment.TickCount);
    if(awaitBack>0){
       if(m.ReadInt32(4)==0){awaitBack=0;Note("Voltar recebido pela ponte");}
       else if(--awaitBack==0)m.Write(4,0);
       return;
    }
    if(exitDelay>0){
       m.Write(4,0);
       if(--exitDelay==0&&fg==gta.Id&&Cover.Near(pose)&&detect.Scan(Native.Client(window))&&detect.Read()==1){
           m.Write(4,4);awaitBack=8;Note("Voltar ao sofá solicitado");
       }
       return;
    }
    if(fg!=gta.Id||!Cover.Near(pose)||IsIconic(window)){
       m.Write(4,0);if(menu)ShelfPad.Close();menu=armed=false;slot=previous=0;if(!Cover.Near(pose))blocked=false;return;
    }
    if(!menu||frame%6==0){
       if(!menu&&frame%2!=0)return;
       bool ok=detect.Scan(Native.Client(window));
       if(!ok){
          if(++misses>=2){blocked=false;menu=false;slot=0;armed=false;ShelfPad.Close();m.Write(4,0);}
          return;
       }
       misses=0;
       if(!menu){menu=true;Note("Menu identificado • "+detect.Score.ToString("F2"));armed=false;}
    }
    int current=detect.Read();
    if(current!=slot){slot=current;armed=false;Note("Seleção "+slot+" painel "+detect.Panel.ToString("F2")+" capa "+detect.Score.ToString("F2"));}
    bool first=slot==1; m.Write(4,slot<=1?2:0);
    int pad=ShelfPad.Read(frame);
    Native.Pad xp;
    if(Native.XInputGetState(0,out xp)==0&&(xp.buttons&4096)!=0)pad|=4;
    if(ShelfPad.Attached&&!loggedPad){loggedPad=true;Note("Controle SDL conectado");}
    if(Native.Key(Keys.Enter))pad|=4;
    if(Native.Key(Keys.LButton)){
       var pt=Cursor.Position;
       if(Cover.Hero(detect.View).Contains(pt)||Cover.Tile(detect.View).Contains(pt))pad|=4;
    }
    if((pad&4)==0){armed=true;blocked=false;}
    if(first&&!blocked&&armed&&(pad&4)!=0&&(previous&4)==0){armed=false;Launch();}
    previous=pad;
 }
 public void Dispose(){
    timer.Stop();timer.Dispose();Key(false);ShelfPad.Close();
    if(minimizedByUs)RestoreGame(false);
    if(m!=null){m.Write(4,0);m.Dispose();}if(map!=null)map.Dispose();
    if(gta!=null)gta.Dispose();if(emu!=null)emu.Dispose();
    tray.Visible=false;tray.Dispose();DestroyHandle();
 }
}
