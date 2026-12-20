using System;
using System.IO;
using System.Threading;
using System.Diagnostics;
using System.Windows.Forms;
static class Program {
 [STAThread] static int Main(string[] args){
    try{
       Native.SetProcessDpiAwarenessContext(new IntPtr(-4));
       Application.EnableVisualStyles();
       Directory.CreateDirectory(Profile.Home);
       bool first;
       using(var mutex=new Mutex(true,@"Local\ConsolePS2_Aux_v1",out first)){
          if(!first){MessageBox.Show("Encerre o auxiliar anterior na bandeja do Windows antes de abrir o JoyBridge.");return 1;}
          Profile p=Profile.Load();
#if !INSTALL
          if(args.Length==4&&args[0]=="--local"){
             p=new Profile(args[1],args[2],args[3]);p.Check();p.Save();p.Remember(DateTime.MinValue.AddDays(1));
          }
#endif
          if(p==null||args.Length==0){
#if INSTALL
             using(var setup=new Setup(p)){if(setup.ShowDialog()!=DialogResult.OK)return 0;}
             p=Profile.Load();
#else
             if(p==null)throw new IOException("Escolha o perfil local.");
#endif
          }
          p.Check();
          using(var b=new Session(p))Application.Run();
       }
       return 0;
    } catch(Exception e){
       if(args.Length>0){File.AppendAllText(Path.Combine(Profile.Home,"session.log"),"Falha ao iniciar • "+e.Message+Environment.NewLine);}
       else MessageBox.Show(e.Message,"JoyBridge");
       return 2;
    }
 }
}
