using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;

sealed class Setup:Form {
 readonly TextBox game,emu,disc,art;
 readonly CheckBox resume;
 readonly Label status;
 readonly Button install,play;
 readonly Profile prior;
 static readonly Color Ink=Color.FromArgb(232,239,235), Muted=Color.FromArgb(178,199,196), Mint=Color.FromArgb(157,226,196);
 Label Caption(string text,int x,int y,int w,int h,float sz,Color c){
    var l=new Label{Text=text,Location=new Point(x,y),Size=new Size(w,h),Font=new Font("Segoe UI",sz,FontStyle.Regular,GraphicsUnit.Pixel),ForeColor=c,TextAlign=ContentAlignment.MiddleLeft};
    Controls.Add(l);return l;
 }
 Button ActionButton(string label,int x,int y,int w,EventHandler click,bool primary=false){
    var b=new Button{Text=label,Location=new Point(x,y),Size=new Size(w,35),FlatStyle=FlatStyle.Flat,BackColor=primary?Mint:Color.FromArgb(38,59,64),ForeColor=primary?BackColor:Ink,Cursor=Cursors.Hand};
    b.FlatAppearance.BorderSize=0;b.Click+=click;Controls.Add(b);return b;
 }
 TextBox Pick(string label,int top,string file,string filter){
    Caption(label,26,top,626,23,14,Muted);
    var input=new TextBox{Text=file,Location=new Point(28,top+29),Width=521,BackColor=Color.FromArgb(20,33,40),ForeColor=Ink,BorderStyle=BorderStyle.FixedSingle,AccessibleName=label};
    Controls.Add(input);
    ActionButton("Escolher…",561,top+24,111,delegate{
       using(var d=new OpenFileDialog{Title=label,Filter=filter,CheckFileExists=true,Multiselect=false}){
          if(d.ShowDialog(this)==DialogResult.OK)input.Text=d.FileName;
       }
    });
    return input;
 }
 static string FindEmu(){
    var pcs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"PCSX2","pcsx2-qt.exe");
    return File.Exists(pcs)?pcs:"";
 }
 static string FindGame(){
    var here=Path.Combine(Profile.Root,"vodka.exe");if(File.Exists(here))return here;
    var proc=Process.GetProcessesByName("vodka").FirstOrDefault();
    try{return proc==null?"":proc.MainModule.FileName;}catch{return "";}
 }
 async void Download(object sender,EventArgs e){
    string winget=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Microsoft","WindowsApps","winget.exe");
    if(!File.Exists(winget)){Process.Start("https://pcsx2.net/downloads/");return;}
    if(MessageBox.Show(this,"Instalar PCSX2 pelo catálogo WinGet? O Windows pode pedir permissão. Nenhum jogo ou BIOS acompanha o emulador.","PCSX2",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
    try{
       Enabled=false;status.Text="Aguardando a instalação oficial do PCSX2…";
       int rc=await Task.Run(delegate{
          using(var proc=Process.Start(new ProcessStartInfo(winget,"install -e --id PCSX2Team.PCSX2 --source winget --interactive --no-upgrade"){UseShellExecute=false,CreateNoWindow=true})){proc.WaitForExit();return proc.ExitCode;}
       });
       emu.Text=FindEmu();status.Text=emu.Text!=""?"Abra o PCSX2, configure a BIOS e o controle e feche o emulador.":"Selecione o PCSX2 instalado ou use o site oficial.";
       if(rc!=0&&emu.Text=="")Process.Start("https://pcsx2.net/downloads/");
    }catch{Process.Start("https://pcsx2.net/downloads/");}finally{Enabled=true;}
 }
 async void Build(object sender,EventArgs e){
   try{
      var p=new Profile(game.Text,emu.Text,disc.Text);p.Check();
      string image=String.IsNullOrWhiteSpace(art.Text)?Path.Combine(Profile.Root,"assets","paisagem.png"):Profile.Local(art.Text);
      if(!File.Exists(image))throw new IOException("Selecione uma imagem existente ou deixe em branco.");
      string logo=Cover.Art(p.Disc);
      bool auto=resume.Checked;
      Enabled=false;status.Text="Preparando as três telas a partir dos seus arquivos locais…";
      await Task.Run(delegate{Install.Run(p,image,logo);p.SaveOptions(auto);});
      MessageBox.Show(this,"Instalado. Abra o GTA pelo VODKA, entre na casa do Jason e selecione o Shadow com X. Use F2 para sair.","JoyBridge");
      DialogResult=DialogResult.OK;
   }catch(Exception ex){status.Text=ex.Message;}finally{Enabled=true;}
 }
 public Setup(Profile saved){
    prior=saved;
    Text="JoyBridge   •   Console PS2";BackColor=Color.FromArgb(13,25,32);ForeColor=Ink;
    Font=new Font("Segoe UI",14,GraphicsUnit.Pixel);AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
    StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(700,641);MaximizeBox=false;AutoScroll=true;
    Caption("JoyBridge",24,13,390,45,33,Ink);Caption("GTA VI    /    PS2      •      Experimental",392,25,280,26,15,Mint);
    Caption("Primeira vez? Configure o PCSX2 com sua BIOS e feche os dois jogos antes de instalar.",26,66,654,32,14,Muted);
    game=Pick("GTA  •  Selecione vodka.exe com VISE instalado",106,saved==null?FindGame():saved.Game,"VODKA|vodka.exe");
    emu=Pick("Emulador  •  Selecione pcsx2-qt.exe",173,saved==null?FindEmu():saved.Emulator,"PCSX2|pcsx2-qt.exe");
    ActionButton("Instalar PCSX2",28,240,151,Download);
    ActionButton("Configurar PCSX2",189,240,175,delegate{
      try{string f=Profile.Local(emu.Text);if(!String.Equals(Path.GetFileName(f),"pcsx2-qt.exe",StringComparison.OrdinalIgnoreCase)||!File.Exists(f))throw new IOException("Selecione o PCSX2.");Process.Start(new ProcessStartInfo(f){WorkingDirectory=Path.GetDirectoryName(f),UseShellExecute=false});}
      catch(Exception ex){status.Text=ex.Message;}
    });
    disc=Pick("Seu disco de Shadow of the Colossus para PS2",289,saved==null?"":saved.Disc,"Discos PS2|*.cso;*.chd;*.iso;*.iso.gz;*.bin;*.mdf;*.cue;*.zso");
    art=Pick("Fundo personalizado opcional  •  Em branco para usar o panorama padrão",356,"","Imagem|*.jpg;*.jpeg;*.png");
    resume=new CheckBox{Location=new Point(27,427),Size=new Size(650,44),ForeColor=Ink,Text="Salvar ao sair e fechar sem confirmação em todo o perfil selecionado do PCSX2. Faz backup das opções antes da mudança.",Checked=false};
    Controls.Add(resume);
    status=Caption("O assistente não inclui BIOS, discos nem saves. Use um perfil do PCSX2 dedicado ao mod.",26,477,644,62,15,Mint);
    ActionButton("Remover mod",28,550,143,delegate{try{Install.Remove(prior);MessageBox.Show("Componentes removidos. Seus saves continuam no PCSX2.");DialogResult=DialogResult.Cancel;}catch(Exception ex){status.Text=ex.Message;}});
    play=ActionButton("Usar perfil salvo",188,550,164,delegate{DialogResult=DialogResult.OK;});play.Enabled=saved!=null;
    install=ActionButton(saved==null?"Instalar e iniciar":"Atualizar e iniciar",456,550,216,Build,true);
    Caption("PDA_3D    •    Windows x64    •    VODKA 0.8.1 + VISE 0.7.1",26,598,653,26,13,Muted);
    Shown+=delegate{var area=Screen.FromControl(this).WorkingArea;if(Height>area.Height){Height=area.Height;Top=area.Top;}};
 }
}
