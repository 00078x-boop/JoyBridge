using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
static class Checks {
 static int n;
 static void Check(bool test,string name){if(!test)throw new Exception(name);n++;}
 [STAThread] static int Main(string[] args){
  try{
   for(int launch=1;launch<=5;launch++){
     var focus=new LaunchFocus();
     Check(focus.Check(0,false,false,false)==LaunchFocus.Step.Request,"primeiro pedido");
     Check(focus.Check(100,false,false,false)==LaunchFocus.Step.Wait,"sem emitir por quadro");
     Check(focus.Check(260,false,false,false)==LaunchFocus.Step.Request,"repetir se GTA continua em foco");
     Check(focus.Check(290,true,false,false)==LaunchFocus.Step.Minimize,"foco sem imagem");
     Check(focus.Check(350,true,true,false)!=LaunchFocus.Step.Confirmed,"GTA ainda visível");
     Check(focus.Check(600,false,false,true)==LaunchFocus.Step.Request,"perda de foco");
     Check(focus.Check(800,true,true,true)==LaunchFocus.Step.Wait,"aguardando estabilidade");
     Check(focus.Check(1400,true,true,true)==LaunchFocus.Step.Wait,"meio segundo não confirma");
     Check(focus.Check(1900,true,false,true)==LaunchFocus.Step.Request,"imagem encoberta invalida confirmação");
     Check(focus.Check(2200,true,true,true)==LaunchFocus.Step.Wait,"imagem recuperada");
     Check(focus.Check(3300,true,true,false)==LaunchFocus.Step.Minimize,"GTA voltou à frente");
     Check(focus.Check(3600,true,true,true)==LaunchFocus.Step.Wait,"recomeça o intervalo");
     Check(focus.Check(5400,true,true,true)==LaunchFocus.Step.Confirmed,"janela estável");
   }
   Check(new LaunchFocus().Check(12000,true,false,true)==LaunchFocus.Step.Expired,"parar após limite");
   Check(LaunchFocus.Other(5,1,2,3)&&!LaunchFocus.Other(1,1,2,3),"respeitar outro app");
   Check(Detector.Select(2,.95,true)==1,"painel do Shadow em zoom de 90%");
   Check(Detector.Select(1,.27,true)==0,"faixa azul sozinha não abre o Shadow");
   Check(Detector.Select(3,.19,true)==3,"terceiro jogo");
   Check(Detector.Select(2,.33,true)==2,"segundo jogo");
   Check(Detector.Select(3,.61,true)==0,"transição bloqueada");
   Check(Detector.Select(1,0,false)==1,"compatibilidade com perfil antigo");
   string home=args[0],root=Path.Combine(home,"Jogo com espaço"),stage=Path.Combine(home,"dist");
   Directory.CreateDirectory(root);Directory.CreateDirectory(stage);
   string card=Path.Combine(root,"meu cartão.ps2");File.WriteAllText(card,"save teste");
   string original=Profile.Hash(card);
   foreach(string s in Install.Names)File.WriteAllText(Path.Combine(stage,Path.GetFileName(s)),"v1");
   Install.Apply(root,stage,home,false);
   Check(Install.Names.All(s=>File.ReadAllText(Path.Combine(root,s))=="v1"),"install");
   foreach(string s in Install.Names)File.WriteAllText(Path.Combine(stage,Path.GetFileName(s)),"v2");
   Install.Apply(root,stage,home,false);
   Check(Install.Names.All(s=>File.ReadAllText(Path.Combine(root,s))=="v2"),"update");
   string other=Path.Combine(root,Install.Names.Last());File.WriteAllText(other,"changed");
   try{Install.Apply(root,stage,home,true);throw new Exception("conflict");}catch(IOException){}
   Check(File.ReadAllText(other)=="changed"&&Install.Names.All(s=>File.Exists(Path.Combine(root,s))),"keep");
   File.WriteAllText(other,"v2");
   Install.Apply(root,stage,home,true);
   Check(Install.Names.All(s=>!File.Exists(Path.Combine(root,s)))&&Profile.Hash(card)==original,"remove");
   Profile.Backup(card,stage);Profile.Backup(card,stage);
   Check(Directory.GetFiles(stage,"*.ps2").Length==1,"backup");
   var old=new[]{"[UI]","Other = true","ConfirmShutdown = true","[Hotkeys]","X = Y","[EmuCore]","SaveStateOnShutdown = false"};
   var opt=Profile.Adjust(old);
   Check(Profile.Adjust(opt).SequenceEqual(opt)&&opt.Contains("Other = true")&&opt.Contains("ConfirmShutdown = false")&&opt.Contains("SaveStateOnShutdown = true")&&opt.Contains("X = Y"),"opts");
   File.WriteAllText(Path.Combine(root,"portable.ini"),"");
   var p=new Profile(Path.Combine(root,"vodka.exe"),Path.Combine(root,"pcsx2-qt.exe"),Path.Combine(root,"Shadow de teste (EU).chd"));
   var state=Path.Combine(root,"saves 1.p2s");
   Check(p.Portable&&p.Args(state).Contains("-statefile \""+state+"\"")&&p.Args(null).EndsWith("-- \""+p.Disc+"\""),"args");
   var addr=new System.Collections.Generic.HashSet<int>();
   for(int y=0;y<512;y++)for(int x=0;x<512;x++)addr.Add(Textures.Address(x,y));
   Check(addr.Count==262144&&addr.Max()==4194288,"D64K");
   foreach(var area in new[]{new Rectangle(-1920,0,1920,1080),new Rectangle(0,0,2560,1600),new Rectangle(0,0,3840,2160),new Rectangle(0,0,1366,768),new Rectangle(-3440,0,3440,1440)}){
     foreach(var view in Detector.Views(area)){
       var strip=Cover.At(view,126,444,627,5);
       Check(area.Contains(strip),"view");
       for(int i=0;i<4;i++)using(var b=new Bitmap(strip.Width,strip.Height)){
          using(var g=Graphics.FromImage(b)){g.Clear(Color.FromArgb(33,22,18));if(i>0)g.FillRectangle(Brushes.Gainsboro,(i-1)*b.Width/3,1,b.Width/3,1);}
          Check(Detector.Highlight(b)==i,"selection");
       }
     }
   }
   using(var setup=new Setup(null)){Check(setup.Controls.Count>10,"wizard");}
   Console.WriteLine("PASS "+n);return 0;
  }catch(Exception e){Console.WriteLine(e.Message);return 2;}
 }
}
