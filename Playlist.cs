using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BacklauncherApp {
public static class PlaylistLaunch {
 internal const string Extensions="*.mkv;*.mp4;*.avi;*.mov;*.wmv;*.webm;*.m4v;*.mpg;*.mpeg;*.ts;*.m2ts;*.ogv;*.mp3;*.flac;*.wav;*.m4a;*.aac;*.ogg;*.opus;*.wma";
 internal static bool IsMedia(string path){return Extensions.Split(';').Any(e=>string.Equals(e.Substring(1),Path.GetExtension(path),StringComparison.OrdinalIgnoreCase));}
 // Compare digit runs without converting to integers (long episode numbers are valid).
 internal static int CompareNames(string left,string right){
  string a=Path.GetFileName(left),b=Path.GetFileName(right);int i=0,j=0;
  while(i<a.Length&&j<b.Length){
   if(a[i]>='0'&&a[i]<='9'&&b[j]>='0'&&b[j]<='9'){
    int x=i,y=j;while(i<a.Length&&a[i]>='0'&&a[i]<='9')i++;while(j<b.Length&&b[j]>='0'&&b[j]<='9')j++;
    while(x<i-1&&a[x]=='0')x++;while(y<j-1&&b[y]=='0')y++;
    int result=(i-x).CompareTo(j-y);if(result!=0)return result;
    result=string.Compare(a,x,b,y,i-x,StringComparison.OrdinalIgnoreCase);if(result!=0)return result;
   }else{int result=char.ToUpperInvariant(a[i]).CompareTo(char.ToUpperInvariant(b[j]));if(result!=0)return result;i++;j++;}
  }
  int tail=(a.Length-i).CompareTo(b.Length-j);return tail!=0?tail:StringComparer.OrdinalIgnoreCase.Compare(left,right);
 }
 static string MediaPath(string path){
  if(string.IsNullOrWhiteSpace(path)||path.IndexOfAny(new[]{'\r','\n','"'})>=0||!Path.IsPathRooted(path)||!IsMedia(path))throw new InvalidOperationException("The playlist contains an invalid media path. Edit the entry and select the files again.");
  string full=Path.GetFullPath(path);
  if(!File.Exists(full))throw new InvalidOperationException("Playlist file not found:\n"+full+"\n\nReconnect the drive or update the playlist before opening it.");
  return full;
 }
 public static ProcessStartInfo Create(Entry entry){
  if(entry.PlaylistFiles==null||entry.PlaylistFiles.Count==0)throw new InvalidOperationException("This playlist is empty. Edit the entry and choose Add files.");
  // Validate every item before producing a playlist or starting a player.
  var files=entry.PlaylistFiles.Select(MediaPath).ToArray();
  string player=Environment.ExpandEnvironmentVariables((entry.PlaylistPlayer??"").Trim().Trim('"'));
  if(player.Length>0&&(!Path.IsPathRooted(player)||!File.Exists(player)||!string.Equals(Path.GetExtension(player),".exe",StringComparison.OrdinalIgnoreCase)))throw new InvalidOperationException("Select the full path to an installed media player (.exe), or leave Player empty to use the Windows default.");
  string key;using(var hash=SHA256.Create())key=BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(entry.Id??""))).Replace("-","");
  string folder=Path.Combine(Store.Root,"playlists");Directory.CreateDirectory(folder);
  string path=Path.GetFullPath(Path.Combine(folder,key+".m3u8")),temp=path+".tmp";
  try{File.WriteAllLines(temp,new[]{"#EXTM3U"}.Concat(files),new UTF8Encoding(false));if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);}
  finally{if(File.Exists(temp))File.Delete(temp);}
  return player.Length==0?new ProcessStartInfo(path){UseShellExecute=true,WorkingDirectory=folder}:new ProcessStartInfo(player,Logic.QuotePath(path)){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(player)};
 }
}

public partial class Editor {
 DockPanel targetRow;
 StackPanel playlistFields;
 TextBox playlistPlayer;
 ListBox playlistList;
 TextBlock playlistCount;
 Button playlistUp,playlistDown,playlistRemove;
 readonly List<string> playlistFiles=new List<string>();
 void BuildPlaylistFields(Panel parent){
  if(original.PlaylistFiles!=null)playlistFiles.AddRange(original.PlaylistFiles);
  playlistFields=new StackPanel();parent.Children.Add(playlistFields);
  var help=UI.Label("Play these files in order with a media player that supports playlists. Tested with VLC and Windows Media Player. Turn off shuffle and repeat-one in your player.",12,UI.Muted);help.Margin=new Thickness(0,8,0,8);playlistFields.Children.Add(help);
  var controls=new WrapPanel();controls.Children.Add(UI.Button("Add files…",PickPlaylistFiles));controls.Children.Add(UI.Button("Sort by name",()=>{playlistFiles.Sort(PlaylistLaunch.CompareNames);RefreshPlaylist();}));playlistFields.Children.Add(controls);
  playlistCount=UI.Label("",12,UI.Muted);playlistCount.Margin=new Thickness(0,8,0,6);playlistFields.Children.Add(playlistCount);
  playlistList=new ListBox{Height=180,Background=UI.Paper,Foreground=UI.Text,BorderBrush=UI.Line,BorderThickness=new Thickness(1),HorizontalContentAlignment=HorizontalAlignment.Stretch};
  ScrollViewer.SetHorizontalScrollBarVisibility(playlistList,ScrollBarVisibility.Disabled);
  System.Windows.Automation.AutomationProperties.SetName(playlistList,"Playlist files in playback order");
  var itemStyle=new Style(typeof(ListBoxItem));itemStyle.Setters.Add(new Setter(Control.ForegroundProperty,UI.Text));itemStyle.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(8,5,8,5)));
  var selected=new Trigger{Property=ListBoxItem.IsSelectedProperty,Value=true};selected.Setters.Add(new Setter(Control.BackgroundProperty,UI.Brush("#31536A")));selected.Setters.Add(new Setter(Control.ForegroundProperty,Brushes.White));itemStyle.Triggers.Add(selected);playlistList.ItemContainerStyle=itemStyle;
  playlistFields.Children.Add(playlistList);
  var actions=new WrapPanel{Margin=new Thickness(0,8,0,0)};
  playlistUp=UI.Button("Move up",()=>MovePlaylist(-1));playlistDown=UI.Button("Move down",()=>MovePlaylist(1));playlistRemove=UI.Button("Remove",()=>{int index=playlistList.SelectedIndex;if(index<0)return;playlistFiles.RemoveAt(index);RefreshPlaylist(Math.Min(index,playlistFiles.Count-1));});
  actions.Children.Add(playlistUp);actions.Children.Add(playlistDown);actions.Children.Add(playlistRemove);playlistFields.Children.Add(actions);
  playlistList.SelectionChanged+=(s,e)=>UpdatePlaylistButtons();
  playlistPlayer=Field(playlistFields,"Player (optional .exe)",original.PlaylistPlayer);
  InlineBrowse(playlistFields,playlistPlayer,UI.Button("Select player…",()=>{var dialog=new Microsoft.Win32.OpenFileDialog{Title="Select media player",Filter="Windows programs|*.exe"};if(dialog.ShowDialog(DialogHost)==true)playlistPlayer.Text=dialog.FileName;}));
  var hint=UI.Label("Leave Player empty to use the Windows default for .m3u8 playlists. Opening starts at the first file; watched progress is not updated automatically.",12,UI.Muted);hint.Margin=new Thickness(0,6,0,0);playlistFields.Children.Add(hint);
  RefreshPlaylist();
 }
 void UpdatePlaylistVisibility(){bool playlist=(string)type.SelectedItem=="Playlist";playlistFields.Visibility=playlist?Visibility.Visible:Visibility.Collapsed;targetLabel.Visibility=playlist?Visibility.Collapsed:Visibility.Visible;targetRow.Visibility=playlist?Visibility.Collapsed:Visibility.Visible;}
 void PickPlaylistFiles(){var dialog=new Microsoft.Win32.OpenFileDialog{Title="Add episodes or media files",Multiselect=true,Filter="Video and audio files|"+PlaylistLaunch.Extensions};if(dialog.ShowDialog(DialogHost)==true)AddPlaylistFiles(dialog.FileNames);}
 internal void AddPlaylistFiles(IEnumerable<string> paths){
  var additions=paths.Where(p=>!playlistFiles.Contains(p,StringComparer.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();additions.Sort(PlaylistLaunch.CompareNames);playlistFiles.AddRange(additions);RefreshPlaylist();
 }
 internal void MovePlaylist(int direction){int index=playlistList.SelectedIndex,next=index+direction;if(index<0||next<0||next>=playlistFiles.Count)return;string path=playlistFiles[index];playlistFiles.RemoveAt(index);playlistFiles.Insert(next,path);RefreshPlaylist(next);}
 void RefreshPlaylist(int selected=-1){if(form!=null&&form.IsLoaded)dirty=true;
  playlistList.Items.Clear();for(int i=0;i<playlistFiles.Count;i++)playlistList.Items.Add(new TextBlock{Text=(i+1)+". "+Path.GetFileName(playlistFiles[i]),ToolTip=playlistFiles[i],TextTrimming=TextTrimming.CharacterEllipsis});
  playlistCount.Text=playlistFiles.Count==0?"No files yet. Add the chapters you want to play.":playlistFiles.Count+" files · playback order";
  playlistList.SelectedIndex=selected;UpdatePlaylistButtons();if(selected>=0)playlistList.ScrollIntoView(playlistList.SelectedItem);
 }
 void UpdatePlaylistButtons(){int index=playlistList.SelectedIndex;playlistUp.IsEnabled=index>0;playlistDown.IsEnabled=index>=0&&index<playlistFiles.Count-1;playlistRemove.IsEnabled=index>=0;}
 internal void SetPlaylist(IEnumerable<string> paths,string player){type.SelectedItem="Playlist";playlistFiles.Clear();AddPlaylistFiles(paths);playlistPlayer.Text=player??"";}
 internal void SelectPlaylistItem(int index){playlistList.SelectedIndex=index;}
 internal bool PlaylistVisible{get{return playlistFields.Visibility==Visibility.Visible&&targetRow.Visibility==Visibility.Collapsed;}}
}
}
