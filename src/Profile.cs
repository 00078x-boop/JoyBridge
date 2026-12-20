using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography;

sealed class Profile {
 public static readonly string Root=AppDomain.CurrentDomain.BaseDirectory;
 public static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PDA_3D","JoyBridge");
 public static readonly string Config=Path.Combine(Home,"paths.txt");
 public readonly string Game,Emulator,Disc,Dir,Ini;
 public readonly bool Portable;
 public Profile(string game,string emu,string disc){
    Game=Local(game);Emulator=Local(emu);Disc=Local(disc);
    string folder=Path.GetDirectoryName(Emulator);
    Portable=File.Exists(Path.Combine(folder,"portable.ini"))||File.Exists(Path.Combine(folder,"portable.txt"));
    Dir=Portable?folder:Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"PCSX2");
    Ini=Path.Combine(Dir,"inis","PCSX2.ini");
 }
 public static string Local(string src){
    string s=src.Trim().Trim('"');
    if(s.Length<3||s[1]!=':'||s[2]!='\\'||s.IndexOf('"')>=0||s.IndexOfAny(new[]{'\n','\r'})>=0||s.Substring(2).Contains(":"))throw new IOException("Selecione um caminho local.");
    return Path.GetFullPath(s);
 }
 public static Profile Load(){
    if(!File.Exists(Config))return null;
    var lines=File.ReadAllLines(Config);if(lines.Length!=3)return null;
    return new Profile(lines[0],lines[1],lines[2]);
 }
 public void Save(){
    Directory.CreateDirectory(Home);Write(Config,new[]{Game,Emulator,Disc});
 }
 public string Get(string section,string name,string fallback){
    bool active=false;if(!File.Exists(Ini))return fallback;
    foreach(var raw in File.ReadLines(Ini)){
       string l=raw.Trim();if(l.StartsWith("[")){active=l=="["+section+"]";continue;}
       int i=l.IndexOf('=');if(active&&i>0&&l.Substring(0,i).Trim()==name)return l.Substring(i+1).Trim();
    }
    return fallback;
 }
 public string Folder(string name,string fallback){
    var p=Get("Folders",name,fallback);
    return Local(Path.Combine(Dir,String.IsNullOrWhiteSpace(p)?fallback:p));
 }
 public string States{get{return Folder("Savestates","sstates");}}
 public string Card{get{
    string name=Get("MemoryCards","Slot1_Filename","Mcd001.ps2");
    if(name!=Path.GetFileName(name)||name=="."||name=="..")throw new IOException("Cartão inválido.");
    return Path.Combine(Folder("MemoryCards","memcards"),name);
 }}
 public static string Hash(string path){
    using(var s=File.OpenRead(path))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(s)).Replace("-","");
 }
 public static void Backup(string src,string dir){
    if(!File.Exists(src))return;
    Directory.CreateDirectory(dir);
    string h=Hash(src);string path=Path.Combine(dir,h+"-"+Path.GetFileName(src));
    if(!File.Exists(path))File.Copy(src,path,false);
    if(Hash(path)!=h)throw new IOException("Falha na conferência do backup.");
 }
 public void Check(){
    foreach(string file in new[]{Game,Emulator,Disc,Ini})if(!File.Exists(file))throw new IOException("Arquivo ausente. Confira "+Path.GetFileName(file));
    if(!String.Equals(Path.GetFileName(Game),"vodka.exe",StringComparison.OrdinalIgnoreCase)||!String.Equals(Path.GetFileName(Emulator),"pcsx2-qt.exe",StringComparison.OrdinalIgnoreCase))throw new IOException("Selecione vodka.exe e pcsx2-qt.exe.");
    if(!new[]{".cso",".chd",".iso",".bin",".zso",".iso.gz",".cue",".mdf"}.Any(s=>Disc.EndsWith(s,StringComparison.OrdinalIgnoreCase)))throw new IOException("Selecione o disco local do Shadow.");
    if(!File.Exists(Path.Combine(Path.GetDirectoryName(Game),"vise_core.dll")))throw new IOException("Instale o VISE compatível antes de continuar.");
    if(!String.Equals(Get("MemoryCards","Slot1_Enable","true"),"true",StringComparison.OrdinalIgnoreCase))throw new IOException("Ative o cartão 1 no PCSX2.");
    string bios=Get("Filenames","BIOS","");var folder=Folder("Bios","bios");
    if(bios==""||!File.Exists(Local(Path.Combine(folder,bios))))throw new IOException("Configure sua BIOS no PCSX2 e feche o emulador.");
 }
 public static void Write(string file,IEnumerable<string> lines){
    var tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
    File.WriteAllLines(tmp,lines,new UTF8Encoding(false));
    if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
 }
 public static string[] Adjust(string[] lines){
    var result=new List<string>(lines);
    foreach(var setting in new[]{new[]{"UI","ConfirmShutdown","false"},new[]{"EmuCore","SaveStateOnShutdown","true"}}){
       int i=result.FindIndex(x=>x.Trim()=="["+setting[0]+"]");
       if(i<0){i=result.Count;result.Add("["+setting[0]+"]");}
       int k=i+1;while(k<result.Count&&!result[k].Trim().StartsWith("[")){
         if(result[k].Split('=')[0].Trim()==setting[1]){result.RemoveAt(k);continue;}k++;
       }
       result.Insert(i+1,setting[1]+" = "+setting[2]);
    }
    return result.ToArray();
 }
 public void SaveOptions(bool enable){
    if(Process.GetProcessesByName("pcsx2-qt").Length!=0)throw new IOException("Feche o PCSX2 antes de configurar.");
    string back=Path.Combine(Home,"backups");
    Backup(Card,back);
    if(!enable)return;
    var prior=File.ReadAllLines(Ini);var next=Adjust(prior);
    if(prior.SequenceEqual(next))return;
    Backup(Ini,back);
    var original=Path.Combine(Home,"ini-original.txt");
    if(!File.Exists(original))Write(original,new[]{Ini,Hash(Ini)});
    Write(Ini,next);
    Write(Path.Combine(Home,"ini-alterado.txt"),new[]{Hash(Ini)});
 }
 public static void RestoreIni(){
    string record=Path.Combine(Home,"ini-original.txt"), stamp=Path.Combine(Home,"ini-alterado.txt");
    if(!File.Exists(record)||!File.Exists(stamp))return;
    var a=File.ReadAllLines(record);var ini=Local(a[0]);
    string orig=Path.Combine(Home,"backups",a[1]+"-PCSX2.ini");
    if(Path.GetFileName(ini)=="PCSX2.ini"&&File.Exists(ini)&&Hash(ini)==File.ReadAllText(stamp).Trim()&&File.Exists(orig)&&Hash(orig)==a[1]){
       Backup(ini,Path.Combine(Home,"backups"));File.Copy(orig,ini,true);
    }
 }
 public string StateIndex {get{return Path.Combine(Home,"ultimo-estado.txt");}}
 public void Remember(DateTime since){
    if(!Directory.Exists(States))return;
    var files=new DirectoryInfo(States).GetFiles("*.resume.p2s").Where(f=>f.Length>1024&&f.LastWriteTimeUtc>=since.AddSeconds(-1)).OrderByDescending(f=>f.LastWriteTimeUtc);
    var newest=files.FirstOrDefault();
    if(newest!=null)Write(StateIndex,new[]{Disc,Emulator,newest.Name});
 }
 public string Resume(){
    if(!File.Exists(StateIndex))return null;
    var s=File.ReadAllLines(StateIndex);
    if(s.Length!=3||s[0]!=Disc||s[1]!=Emulator||Path.GetFileName(s[2])!=s[2]||!s[2].EndsWith(".resume.p2s"))return null;
    string f=Local(Path.Combine(States,s[2]));return File.Exists(f)&&new FileInfo(f).Length>1024?f:null;
 }
 public string Args(string state){
    return (Portable?"-portable ":"")+"-batch -nogui -fullscreen "+(state==null?"":"-statefile \""+Local(state)+"\" ")+"-- \""+Disc+"\"";
 }
}
