using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace BacklauncherApp {
public static class PlaylistTests {
 static IEnumerable<T> Visuals<T>(DependencyObject root) where T:DependencyObject{var match=root as T;if(match!=null)yield return match;for(int i=0;i<System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);i++)foreach(var child in Visuals<T>(System.Windows.Media.VisualTreeHelper.GetChild(root,i)))yield return child;}
 public static int Run(string root){
  Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;
  int count=0;Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);count++;};
  Action<Action,string> rejects=(action,name)=>{bool rejected=false;try{action();}catch(InvalidOperationException){rejected=true;}check(rejected,name);};
  try{
   string one=Path.Combine(root,"Capítulo 1 # español.mp4"),two=Path.Combine(root,"Capítulo 2 # español.mp4"),ten=Path.Combine(root,"Capítulo 10 # español.mp4");
   foreach(string path in new[]{one,two,ten})File.WriteAllText(path,"isolated fixture; never played");
   var sorted=new[]{ten,two,one}.ToList();sorted.Sort(PlaylistLaunch.CompareNames);check(sorted.SequenceEqual(new[]{one,two,ten}),"natural order 1, 2, 10");
   check(PlaylistLaunch.CompareNames("ep 999999999999999999999.mp4","ep 1000000000000000000000.mp4")<0,"numeric comparison does not overflow");
   var entry=new Entry{Title="Playlist test",TargetType="Playlist",PlaylistFiles=sorted,Notes="Preserved",Progress=3};
   var clone=entry.Clone();clone.PlaylistFiles.RemoveAt(0);check(entry.PlaylistFiles.Count==3,"editing clone does not mutate original list");
   check(Logic.Validate(entry)==null,"playlist does not require old Target field");
   var info=Logic.LaunchInfo(entry);check(info.UseShellExecute&&info.Arguments==""&&info.FileName.EndsWith(".m3u8"),"default association launches one playlist");
   check(File.ReadAllLines(info.FileName).SequenceEqual(new[]{"#EXTM3U",one,two,ten}),"UTF-8 paths and order preserved");
   string playlistPath=info.FileName;entry.PlaylistFiles.Reverse();Logic.LaunchInfo(entry);check(File.ReadAllLines(playlistPath)[1]==ten&&!File.Exists(playlistPath+".tmp"),"relaunch updates same playlist atomically");
   entry.PlaylistPlayer=System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
   info=Logic.LaunchInfo(entry);check(info.FileName==entry.PlaylistPlayer&&info.Arguments==Logic.QuotePath(playlistPath),"explicit player receives one quoted playlist path");
   entry.PlaylistPlayer=Path.Combine(root,"missing.exe");rejects(()=>Logic.LaunchInfo(entry),"missing player rejected");entry.PlaylistPlayer="";
   string previous=File.ReadAllText(playlistPath);entry.PlaylistFiles.Add(Path.Combine(root,"missing.mp4"));rejects(()=>Logic.LaunchInfo(entry),"missing episode rejected before launch");check(File.ReadAllText(playlistPath)==previous,"invalid list does not replace playable list");entry.PlaylistFiles.RemoveAt(3);
   entry.PlaylistFiles.Add(one+"\n#EXTINF:injection");rejects(()=>Logic.LaunchInfo(entry),"playlist line injection rejected");entry.PlaylistFiles.RemoveAt(3);
   entry.PlaylistFiles.Add(System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName);rejects(()=>Logic.LaunchInfo(entry),"non-media executable rejected");entry.PlaylistFiles.RemoveAt(3);
   rejects(()=>Logic.LaunchInfo(new Entry{Title="Empty",TargetType="Playlist"}),"empty playlist rejected only on launch");
   check(Logic.Validate(new Entry{Title="Later",TargetType="Playlist"})==null,"empty playlist may be saved for later");
   var library=new Library{Entries=new List<Entry>{entry}};Store.Save(library);var restored=Store.Load().Entries[0];check(restored.PlaylistFiles.SequenceEqual(entry.PlaylistFiles),"playlist persists in library XML");
   string zip=Path.Combine(root,"playlist-library.zip");LibraryArchive.Export(zip,library);var imported=LibraryArchive.Import(zip,new Library(),true).Entries[0];check(imported.PlaylistFiles.SequenceEqual(entry.PlaylistFiles),"library export/import preserves playlist references");
   using(var file=File.OpenRead(zip))using(var archive=new System.IO.Compression.ZipArchive(file,System.IO.Compression.ZipArchiveMode.Read))check(archive.Entries.Count==1,"export excludes media and generated playlist files");
   string legacy=Path.Combine(root,"legacy.xml");File.WriteAllText(legacy,"<Library><Entries><Entry><Title>Old entry</Title><TargetType>Web link</TargetType><Target>https://example.com</Target></Entry></Entries></Library>");check(Logic.LaunchInfo(Store.Read(legacy).Entries[0]).FileName=="https://example.com","legacy library without playlist fields loads");
   var editor=new Editor(entry);editor.Show();editor.UpdateLayout();check(editor.PlaylistVisible,"playlist fields replace single target");editor.SetPlaylist(new[]{ten,one,two,two},"");editor.SelectPlaylistItem(2);editor.MovePlaylist(-1);editor.SelectPlaylistItem(0);
   var scroll=Visuals<ScrollViewer>(editor).First();scroll.ScrollToEnd();editor.UpdateLayout();Program.CaptureVisual(editor,Path.Combine(root,"playlist-editor.png"));editor.Close();check(entry.PlaylistFiles.SequenceEqual(new[]{ten,two,one}),"cancel leaves original list unchanged");
   var saving=new Editor(entry);saving.Loaded+=(s,e)=>{saving.SetPlaylist(new[]{ten,one,two,two},"");saving.SelectPlaylistItem(2);saving.MovePlaylist(-1);saving.Save();};check(saving.ShowDialog()==true,"playlist editor saves");
   check(saving.Result.PlaylistFiles.SequenceEqual(new[]{one,ten,two})&&saving.Result.Progress==3&&saving.Result.Notes=="Preserved","deduplication, manual ordering and entry metadata survive save");
   File.WriteAllText(Path.Combine(root,"playlist-results.txt"),"PASS: "+count+" playlist checks. No media player was started.");return 0;
  }catch(Exception ex){File.WriteAllText(Path.Combine(root,"playlist-results.txt"),ex.ToString());return 1;}
 }
}
}
