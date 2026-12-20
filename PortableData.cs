using System;
using System.IO;

namespace BacklauncherApp {
public static class PortableData {
 public static void Initialize(){
  Directory.CreateDirectory(Store.Root);
  string probe=Path.Combine(Store.Root,Guid.NewGuid().ToString("N")+".tmp");
  try{using(File.Create(probe)){} }finally{if(File.Exists(probe))File.Delete(probe);}
  if(!File.Exists(Store.FileName))Store.Save(new Library());
 }
 public static int Test(string root){
  Directory.CreateDirectory(root);string original=Store.Root;int count=0;
  Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);count++;};
  try{
   Store.Root=Path.Combine(root,"portable");Initialize();
   check(Store.Load().Entries.Count==0&&File.Exists(Store.FileName),"fresh portable library starts empty");
   check(Directory.GetFiles(Store.Root,"*.tmp").Length==0,"writability probe is removed");
   string cover=CoverFiles.SaveImage(Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///ywAAAAAAQABAAACAUwAOw=="));
   var library=new Library();library.Entries.Add(new Entry{Title="Book",Media="Book",Cover=Store.ImportCover(cover),Score=8.5});Store.Save(library);
   OptionsStore.Save(new ViewSettings{Sort="Score",ShowLastOpened=false});Initialize();
   check(Store.Load().Entries[0].Title=="Book"&&OptionsStore.Load().ShowLastOpened==false,"initialization preserves current library and preferences");
   string source=Store.Root;Store.Root=Path.Combine(root,"moved");Directory.CreateDirectory(Store.Root);
   foreach(string file in Directory.GetFiles(source))File.Copy(file,Path.Combine(Store.Root,Path.GetFileName(file)));
   Directory.CreateDirectory(Store.CoversRoot);foreach(string file in Directory.GetFiles(Path.Combine(source,"covers")))File.Copy(file,Path.Combine(Store.CoversRoot,Path.GetFileName(file)));
   check(UI.Bitmap(Store.Load().Entries[0].Cover)!=null&&OptionsStore.Load().Sort=="Score","library covers and preferences survive folder relocation");
   File.WriteAllText(Store.FileName,"broken library");Initialize();
   check(File.ReadAllText(Store.FileName)=="broken library","initialization never replaces an existing unreadable library");
   File.WriteAllText(Path.Combine(root,"portable-test-results.txt"),"PASS: "+count+" portable checks");return 0;
  }catch(Exception ex){File.WriteAllText(Path.Combine(root,"portable-test-results.txt"),ex.ToString());return 1;}
  finally{Store.Root=original;}
 }
}
}
