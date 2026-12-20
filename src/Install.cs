using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;

static class Install {
 public static readonly string[] Names=new[]{@"plugins\ConsolePS2.asi",@"plugins\vise-textures.asi"}.Concat(Textures.IDs.Select(x=>@"mods\textures\"+Textures.FileFor(x))).ToArray();
 static void Offline(){
    if(Process.GetProcessesByName("vodka").Length!=0||Process.GetProcessesByName("pcsx2-qt").Length!=0)throw new IOException("Feche o GTA e o PCSX2 antes de instalar ou remover.");
 }
 static void LocalOnly(string path){
    var d=new DirectoryInfo(path);
    while(d!=null){if(d.Exists&&(d.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("A pasta contém um link de sistema. Selecione a pasta real.");d=d.Parent;}
 }
 static string[] Prior(string home,string root){
    string manifest=Path.Combine(home,"installed.txt");
    if(!File.Exists(manifest))return new string[Names.Length];
    var data=File.ReadAllLines(manifest);
    if(data.Length!=Names.Length+1||!String.Equals(data[0],root,StringComparison.OrdinalIgnoreCase))throw new IOException("Remova a instalação anterior antes de trocar a pasta do GTA.");
    return data.Skip(1).ToArray();
 }
 public static void Apply(string root,string stage,string home,bool removing){
    LocalOnly(root);LocalOnly(home);Directory.CreateDirectory(home);
    string[] before=Prior(home,root);
    string[] files=Names.Select(x=>Path.Combine(root,x)).ToArray();
    string[] next=Names.Select(x=>Path.Combine(stage,Path.GetFileName(x))).ToArray();
    string[] old=new string[Names.Length];
    string[] hashes=new string[Names.Length];string id=Guid.NewGuid().ToString("N");
    for(int i=0;i<files.Length;i++){
       var f=files[i];LocalOnly(Path.GetDirectoryName(f));
       if(File.Exists(f)&&((File.GetAttributes(f)&FileAttributes.ReparsePoint)!=0||before[i]==null||Profile.Hash(f)!=before[i]))throw new IOException("Arquivo de outra instalação ou modificado. Preservado "+Names[i]);
       if(!removing){if(!File.Exists(next[i]))throw new IOException("Pacote incompleto.");hashes[i]=Profile.Hash(next[i]);}
    }
    int done=0;
    try{
       for(int i=0;i<files.Length;i++){
          string target=files[i];old[i]=target+"."+id+".old";
          Directory.CreateDirectory(Path.GetDirectoryName(target));
          if(File.Exists(target))File.Move(target,old[i]);
          done=i+1;
          if(!removing){
             File.Copy(next[i],target,false);
             if(Profile.Hash(target)!=hashes[i])throw new IOException("Erro de verificação.");
          }
       }
       if(!removing)Profile.Write(Path.Combine(home,"installed.txt"),new[]{root}.Concat(hashes));
       else if(File.Exists(Path.Combine(home,"installed.txt")))File.Delete(Path.Combine(home,"installed.txt"));
    }catch{
       for(int i=done-1;i>=0;i--){
          if(!removing&&File.Exists(files[i])&&Profile.Hash(files[i])==hashes[i])File.Delete(files[i]);
          if(File.Exists(old[i])&&!File.Exists(files[i]))File.Move(old[i],files[i]);
       }
       throw;
    }
    foreach(string f in old)if(File.Exists(f))File.Delete(f);
 }
 public static void Run(Profile p,string art,string logo){
    Offline();p.Check();
    var root=Path.GetDirectoryName(p.Game);var pool=Path.Combine(Directory.GetParent(root).FullName,Textures.Pool);
    if(!File.Exists(pool))throw new IOException("A pasta do VODKA deve estar na raiz da instalação que contém data e pack.");
    if(File.Exists(Path.Combine(root,"plugins","texswap.asi")))throw new IOException("Texswap é incompatível com vise-textures.");
    var stage=Path.Combine(Profile.Home,"build-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
    try{
       Textures.Build(pool,stage,art,logo);
       foreach(var name in Names.Take(2).Select(Path.GetFileName))File.Copy(Path.Combine(Profile.Root,"components",name),Path.Combine(stage,name));
       Detector.Reference(stage,art,logo);
       Offline();
       Apply(root,stage,Profile.Home,false);
       File.Copy(Path.Combine(stage,"shadow.rgb"),Path.Combine(Profile.Home,"shadow.rgb"),true);
       File.Copy(Path.Combine(stage,"painel.rgb"),Path.Combine(Profile.Home,"painel.rgb"),true);
       p.Save();
    }finally{
       foreach(string n in Names.Select(Path.GetFileName).Concat(new[]{"shadow.rgb","painel.rgb"})){
          var f=Path.Combine(stage,n);if(File.Exists(f))File.Delete(f);
       }
       if(!Directory.EnumerateFileSystemEntries(stage).Any())Directory.Delete(stage);
    }
 }
 public static void Remove(Profile p){
    Offline();
    if(p==null||!File.Exists(Path.Combine(Profile.Home,"installed.txt")))throw new IOException("Este usuário não instalou o pacote pelo assistente.");
    Apply(Path.GetDirectoryName(p.Game),Profile.Home,Profile.Home,true);
    Profile.RestoreIni();
 }
}
