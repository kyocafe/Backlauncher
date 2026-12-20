using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BacklauncherApp {
public static class CoverFiles {
 public const int MaxBytes=20*1024*1024;
 public static BitmapImage Image(byte[] bytes,int width,bool limitLongestEdge=false) {
  if(bytes==null || bytes.Length==0 || bytes.Length>MaxBytes)throw new InvalidOperationException("The image is empty or exceeds 20 MB.");
  using(var memory=new MemoryStream(bytes)) {
   var decoder=BitmapDecoder.Create(memory,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);var frame=decoder.Frames[0];
   if(frame.PixelWidth<1 || frame.PixelHeight<1 || (long)frame.PixelWidth*frame.PixelHeight>80000000)throw new InvalidOperationException("The image resolution is too large.");
   int originalWidth=frame.PixelWidth,originalHeight=frame.PixelHeight;memory.Position=0;var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=memory;if(limitLongestEdge&&originalHeight>originalWidth&&originalHeight>width)image.DecodePixelHeight=width;else if(originalWidth>width)image.DecodePixelWidth=width;image.EndInit();image.Freeze();return image;
  }
 }
 public static string SaveImage(byte[] bytes) {
  var image=Image(bytes,1400);string folder=Store.CoversRoot;Directory.CreateDirectory(folder);string file=Path.Combine(folder,Guid.NewGuid().ToString("N")+".png");
  WritePng(file,image);
  return file;
 }
 internal static void WritePng(string file,BitmapSource image){
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
  string temporary=file+".tmp";
  bool created=false;
  try{
   using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    created=true;png.Save(stream);stream.Flush(true);
   }
   File.Move(temporary,file);
   created=false;
  }finally{
   if(created)try{File.Delete(temporary);}catch(IOException){}catch(UnauthorizedAccessException){}
  }
 }
 public static byte[] DecodeData(string value) {
  int comma=value.IndexOf(',');if(comma<0 || !value.Substring(0,comma).StartsWith("data:image/",StringComparison.OrdinalIgnoreCase) || !value.Substring(0,comma).EndsWith(";base64",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("This is not a valid encoded image.");
  if(value.Length>MaxBytes*1.4)throw new InvalidOperationException("The image exceeds 20 MB.");return Convert.FromBase64String(value.Substring(comma+1));
 }
 public static async Task<byte[]> Download(string url,CancellationToken cancellation) {
  if(url.StartsWith("data:",StringComparison.OrdinalIgnoreCase))return DecodeData(url);return await CoverNet.GetBytes(url,null,MaxBytes,cancellation);
 }
}
public static class CoverNet {
 static readonly HttpClient client=CreateClient();
 static HttpClient CreateClient() {ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;var c=new HttpClient(new HttpClientHandler{AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate});c.Timeout=TimeSpan.FromSeconds(25);c.DefaultRequestHeaders.UserAgent.ParseAdd("Backlauncher/1.0 (PersonalDesktopCoverSearch)");return c;}
 public static bool IsWeb(string url) {Uri uri;return Uri.TryCreate(url,UriKind.Absolute,out uri)&&(uri.Scheme=="http"||uri.Scheme=="https");}
 public static async Task<byte[]> GetBytes(string url,string json,int limit,CancellationToken cancellation) {
  if(!IsWeb(url))throw new InvalidOperationException("Use an http:// or https:// URL.");
  using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancellation)) {
   timeout.CancelAfter(TimeSpan.FromSeconds(25));using(var request=new HttpRequestMessage(json==null?HttpMethod.Get:HttpMethod.Post,url)) {
    if(json!=null)request.Content=new StringContent(json,Encoding.UTF8,"application/json");
    using(var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,timeout.Token)) {
     if((int)response.StatusCode==429)throw new InvalidOperationException("The catalog requires a short wait before another search.");response.EnsureSuccessStatusCode();
     if(response.Content.Headers.ContentLength>limit)throw new InvalidOperationException("The download exceeds the size limit.");
     using(var stream=await response.Content.ReadAsStreamAsync())using(var memory=new MemoryStream()) {byte[] buffer=new byte[16384];int read;while((read=await stream.ReadAsync(buffer,0,buffer.Length,timeout.Token))>0){if(memory.Length+read>limit)throw new InvalidOperationException("The download exceeds the size limit.");memory.Write(buffer,0,read);}return memory.ToArray();}
    }
   }
  }
 }
 public static async Task<string> Json(string url,string body,CancellationToken cancellation) {return Encoding.UTF8.GetString(await GetBytes(url,body,3*1024*1024,cancellation));}
}
public class CoverResult {public string Title,Source,Url,Thumbnail,FallbackUrl,PageUrl,AppId;public int Episodes,Chapters,Volumes;public bool SteamIntegrated{get{return Source=="Steam"&&SteamIds.ValidId(AppId);}}}
public class CatalogResults:List<CoverResult>{public string Notice="";public bool Available=true;}
public static class CoverCatalog {
 internal static string NovelQuery(string term){return new JavaScriptSerializer().Serialize(new{query="query($search:String){Page(perPage:16){media(search:$search,type:MANGA,format:NOVEL,sort:SEARCH_MATCH){title{romaji english} episodes chapters volumes coverImage{large extraLarge} siteUrl}}}",variables=new{search=term.Trim()}});}
 static async Task<CatalogResults> BookSource(string name,Func<Task<List<CoverResult>>> search,CancellationToken cancel){
  try{var found=await search();var result=new CatalogResults();result.AddRange(found);var catalog=found as CatalogResults;if(catalog!=null){result.Notice=catalog.Notice;result.Available=catalog.Available;}return result;}
  catch(OperationCanceledException){cancel.ThrowIfCancellationRequested();return new CatalogResults{Available=false,Notice=name+" timed out. "};}
  catch{return new CatalogResults{Available=false,Notice=name+" is unavailable. "};}
 }
 internal static async Task<CatalogResults> CombineBooks(Func<Task<List<CoverResult>>> anilist,Func<Task<List<CoverResult>>> library,CancellationToken cancel){
  var a=BookSource("AniList",anilist,cancel);var b=BookSource("Open Library",library,cancel);await Task.WhenAll(a,b);cancel.ThrowIfCancellationRequested();
  if(!a.Result.Available&&!b.Result.Available)throw new IOException("Neither book catalog responded. Try again later.");
  var result=new CatalogResults{Notice=a.Result.Notice+b.Result.Notice};result.AddRange(MergeResults(a.Result,b.Result));return result;
 }
 public static List<CoverResult> MergeResults(IEnumerable<CoverResult> first,IEnumerable<CoverResult> second){var a=first.ToList();var b=second.ToList();var result=new List<CoverResult>();for(int i=0;i<Math.Max(a.Count,b.Count);i++){if(i<a.Count)result.Add(a[i]);if(i<b.Count)result.Add(b[i]);}return result.GroupBy(x=>string.IsNullOrWhiteSpace(x.Url)?x.Title+"|"+x.PageUrl:x.Url).Select(x=>x.First()).Take(36).ToList();}
 public static List<CoverResult> PrioritizeSteam(IEnumerable<CoverResult> results){return results.OrderByDescending(r=>r.SteamIntegrated).GroupBy(r=>r.SteamIntegrated?"Steam:"+r.AppId:!string.IsNullOrWhiteSpace(r.Url)?r.Url:r.Source+"|"+r.Title+"|"+r.PageUrl,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).Take(60).ToList();}
 internal static async Task<CatalogResults> CombinePreferred(string firstName,Func<Task<List<CoverResult>>> first,string secondName,Func<Task<List<CoverResult>>> second,CancellationToken cancel){var a=BookSource(firstName,first,cancel);var b=BookSource(secondName,second,cancel);await Task.WhenAll(a,b);cancel.ThrowIfCancellationRequested();if(!a.Result.Available&&!b.Result.Available)throw new IOException("No catalogs responded. Try again later.");var result=new CatalogResults{Notice=a.Result.Notice+b.Result.Notice};result.AddRange(PrioritizeSteam(a.Result.Concat(b.Result)));return result;}
 static async Task<List<CoverResult>> SearchVisualNovels(string term,CancellationToken cancel,bool includeWithoutCover){string body=new JavaScriptSerializer().Serialize(new{filters=new[]{"search","=",term.Trim()},fields="title,image.url,image.thumbnail",sort="searchrank",results=16});return Parse("VNDB",await CoverNet.Json("https://api.vndb.org/kana/vn",body,cancel),includeWithoutCover);}
 public static async Task<List<CoverResult>> SearchSteam(string term,CancellationToken cancel){var results=Parse("Steam",await CoverNet.Json("https://store.steampowered.com/api/storesearch/?term="+Uri.EscapeDataString(term.Trim())+"&l=english&cc=US",null,cancel));return await SteamResultFilter.Filter(results,cancel);}
 public static readonly string[] Providers={"Automatic","Anime · AniList","Manga · AniList","Game · Steam + Libretro + Wikipedia","Books · AniList + Open Library","TV series · TVmaze","Visual novel · Steam + VNDB","General · Wikipedia"};
 public static string Provider(string media) {switch(media){case "Anime":return Providers[1];case "Manga":return Providers[2];case "Game":return Providers[3];case "Book":return Providers[4];case "TV series":return Providers[5];case "Visual novel":return Providers[6];default:return Providers[7];}}
 public static object Get(object value,params string[] keys) {foreach(string key in keys){var dict=value as Dictionary<string,object>;if(dict==null||!dict.TryGetValue(key,out value))return null;}return value;}
 static int Count(object value){int number;return int.TryParse(S(value),out number)&&number>0?number:0;}
 static string S(object value){return value==null?"":Convert.ToString(value);}
 static IEnumerable<object> Items(object value){return value as object[]??new object[0];}
 public static List<CoverResult> Parse(string provider,string content,bool includeWithoutCover=false) {
  object root=new JavaScriptSerializer{MaxJsonLength=4*1024*1024}.DeserializeObject(content);var list=new List<CoverResult>();
  if(provider.Contains("AniList")&&!provider.Contains("Open Library")) {
   foreach(var item in Items(Get(root,"data","Page","media"))){string title=S(Get(item,"title","english"));if(title.Length==0)title=S(Get(item,"title","romaji"));list.Add(new CoverResult{Title=title,Source="AniList",Episodes=Count(Get(item,"episodes")),Chapters=Count(Get(item,"chapters")),Volumes=Count(Get(item,"volumes")),Url=S(Get(item,"coverImage","extraLarge")),Thumbnail=S(Get(item,"coverImage","large")),PageUrl=S(Get(item,"siteUrl"))});}
  } else if(provider.Contains("Steam")&&!provider.Contains("VNDB")) {
   foreach(var item in Items(Get(root,"items")).Take(12)){string id=S(Get(item,"id"));if(S(Get(item,"type"))!="app"||!SteamIds.ValidId(id))continue;string image="https://cdn.akamai.steamstatic.com/steam/apps/"+id+"/library_600x900.jpg";list.Add(new CoverResult{AppId=id,Title=S(Get(item,"name")),Source="Steam",Url=image,Thumbnail=image,FallbackUrl=S(Get(item,"tiny_image")),PageUrl="https://store.steampowered.com/app/"+id+"/"});}  } else if(provider.Contains("Open Library")) {
   foreach(var item in Items(Get(root,"docs"))){string id=S(Get(item,"cover_i"));if(id.Length==0&&!includeWithoutCover)continue;string prefix="https://covers.openlibrary.org/b/id/"+id;list.Add(new CoverResult{Title=S(Get(item,"title")),Source="Open Library",Url=id.Length==0?"":prefix+"-L.jpg?default=false",Thumbnail=id.Length==0?"":prefix+"-M.jpg?default=false",PageUrl="https://openlibrary.org"+S(Get(item,"key"))});}
  } else if(provider.Contains("TVmaze")) {
   foreach(var item in Items(root)){var show=Get(item,"show");list.Add(new CoverResult{Title=S(Get(show,"name")),Source="TVmaze",Url=S(Get(show,"image","original")),Thumbnail=S(Get(show,"image","medium")),PageUrl=S(Get(show,"url"))});}
  } else if(provider.Contains("VNDB")) {
   foreach(var item in Items(Get(root,"results")))list.Add(new CoverResult{Title=S(Get(item,"title")),Source="VNDB",Url=S(Get(item,"image","url")),Thumbnail=S(Get(item,"image","thumbnail")),PageUrl="https://vndb.org/"+S(Get(item,"id"))});
  } else {
   foreach(var item in Items(Get(root,"query","pages")).OrderBy(i=>Get(i,"index")==null?999:Convert.ToInt32(Get(i,"index")))){string url=S(Get(item,"original","source")),thumbnail=S(Get(item,"thumbnail","source"));if(url.IndexOf(".svg",StringComparison.OrdinalIgnoreCase)>=0)url=thumbnail;list.Add(new CoverResult{Title=S(Get(item,"title")),Source="Wikipedia",Url=url,Thumbnail=thumbnail,PageUrl="https://en.wikipedia.org/?curid="+S(Get(item,"pageid"))});}
  }
  foreach(var item in list){if(!CoverNet.IsWeb(item.Url))item.Url=item.Thumbnail;if(!CoverNet.IsWeb(item.Thumbnail))item.Thumbnail=item.Url;}
  return list.Where(i=>!string.IsNullOrWhiteSpace(i.Title)&&(includeWithoutCover||CoverNet.IsWeb(i.Url))).GroupBy(i=>CoverNet.IsWeb(i.Url)?i.Url:i.Title+"|"+i.PageUrl).Select(g=>g.First()).Take(24).ToList();
 }
 public static async Task<List<CoverResult>> Search(string term,string provider,string media,CancellationToken cancellation,IProgress<string> progress=null,bool includeWithoutCover=false) {
  if(provider==Providers[0])provider=Provider(media);string query=Uri.EscapeDataString(term.Trim()),url,body=null;
  if(provider==Providers[4])return await CombineBooks(async()=>Parse("AniList",await CoverNet.Json("https://graphql.anilist.co",NovelQuery(term),cancellation),includeWithoutCover),async()=>Parse("Open Library",await CoverNet.Json("https://openlibrary.org/search.json?title="+query+"&fields=key,title,cover_i&limit=16",null,cancellation),includeWithoutCover),cancellation);
  if(provider==Providers[3])return await CombinePreferred("Game catalogs",()=>GameCovers.Search(term,cancellation,progress),"Wikipedia",()=>Search(term+" video game",Providers[7],"Game",cancellation,null,includeWithoutCover),cancellation);
  if(provider==Providers[6])return await CombinePreferred("Steam",()=>SearchSteam(term,cancellation),"VNDB",()=>SearchVisualNovels(term,cancellation,includeWithoutCover),cancellation);
  if(provider.Contains("AniList")){url="https://graphql.anilist.co";body=new JavaScriptSerializer().Serialize(new{query="query($search:String,$type:MediaType){Page(perPage:16){media(search:$search,type:$type,sort:SEARCH_MATCH){title{romaji english} episodes chapters volumes coverImage{large extraLarge} siteUrl}}}",variables=new{search=term.Trim(),type=provider.StartsWith("Anime")?"ANIME":"MANGA"}});}
  else if(provider.Contains("Open Library"))url="https://openlibrary.org/search.json?title="+query+"&fields=key,title,cover_i&limit=16";
  else if(provider.Contains("TVmaze"))url="https://api.tvmaze.com/search/shows?q="+query;
  else if(provider.Contains("VNDB")){url="https://api.vndb.org/kana/vn";body=new JavaScriptSerializer().Serialize(new{filters=new[]{"search","=",term.Trim()},fields="title,image.url,image.thumbnail",sort="searchrank",results=16});}
  else url="https://en.wikipedia.org/w/api.php?action=query&format=json&formatversion=2&generator=search&gsrsearch="+query+"&gsrlimit=20&prop=pageimages&piprop=thumbnail%7Coriginal&pithumbsize=250&pilicense=any";
  return Parse(provider,await CoverNet.Json(url,body,cancellation),includeWithoutCover);
 }
}
public class CoverPicker : Window {
 readonly TextBox query,url;readonly ComboBox provider;readonly TextBlock status,selectedTitle;readonly Image selected;readonly Button use,search;readonly WrapPanel tiles;readonly string media;
 readonly List<string> candidates=new List<string>();readonly CancellationTokenSource cancellation=new CancellationTokenSource();readonly Dictionary<string,List<CoverResult>> cache=new Dictionary<string,List<CoverResult>>();
 readonly bool entryMode;CoverResult selectedResult;public Entry SelectedEntry{get;private set;}
 bool closed,busy;string candidate;Border selectedTile;CancellationTokenSource thumbnails;
 internal Task PendingThumbnails{get;private set;}
 public string SelectedPath{get;private set;}public bool IsDownloaded{get;private set;}internal bool HasCandidate{get{return candidate!=null;}}internal string CandidatePath{get{return candidate;}}
 public CoverPicker(string title,string medium,bool autoSearch=true,bool newEntry=false) {
  entryMode=newEntry;media=medium;UI.ConfigureWindow(this);Title=entryMode?"Backlauncher · New entry":"Backlauncher · Search covers";Width=1120;Height=880;MinWidth=820;MinHeight=550;if(!entryMode)UI.FitContentHeight(this);else Loaded+=(s,e)=>WindowBounds.KeepDialogVisible(this);WindowStartupLocation=WindowStartupLocation.CenterOwner;
  var root=new DockPanel{Margin=new Thickness(24)};Content=root;
  var tools=new DockPanel{Margin=new Thickness(0,0,0,12)};var local=UI.Button(entryMode?"Add manually…":"Local file…",()=>{if(entryMode)AddManually();else PickLocal();});DockPanel.SetDock(local,Dock.Right);tools.Children.Add(local);search=UI.Button(entryMode?"Search":"Search covers",()=>Search(),true);DockPanel.SetDock(search,Dock.Right);tools.Children.Add(search);provider=UI.Combo(entryMode?EntrySearchCatalog.Types:CoverCatalog.Providers,entryMode?null:CoverCatalog.Providers[0]);if(entryMode)provider.SelectedIndex=-1;provider.ToolTip=entryMode?"Choose a media type":"Choose a catalog";System.Windows.Automation.AutomationProperties.SetName(provider,entryMode?"Search media":"Cover catalog");provider.Width=235;DockPanel.SetDock(provider,Dock.Right);if(entryMode){var mediaField=new StackPanel();var mediaLabel=UI.Label("Media",12,UI.Muted);mediaLabel.Margin=new Thickness(0,0,0,6);mediaField.Children.Add(mediaLabel);mediaField.Children.Add(provider);DockPanel.SetDock(mediaField,Dock.Right);tools.Children.Add(mediaField);local.VerticalAlignment=search.VerticalAlignment=VerticalAlignment.Bottom;}else tools.Children.Add(provider);query=new TextBox{Text=(title??"").Trim(),Margin=new Thickness(0,0,12,0)};query.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){Search();e.Handled=true;}};if(entryMode){var titleField=new StackPanel();var titleLabel=UI.Label("Title",12,UI.Muted);titleLabel.Margin=new Thickness(0,0,0,6);titleField.Children.Add(titleLabel);titleField.Children.Add(query);System.Windows.Automation.AutomationProperties.SetName(query,"Search title");tools.Children.Add(titleField);}else tools.Children.Add(query);DockPanel.SetDock(tools,Dock.Top);root.Children.Add(tools);
  if(!entryMode){var help=UI.Label("Search for a title and choose a cover. You can change the catalog using the selector next to the search field.",12,UI.Muted);help.Margin=new Thickness(0,0,0,16);DockPanel.SetDock(help,Dock.Top);root.Children.Add(help);}status=UI.Label(entryMode?"":"Search for a cover or choose an image from your PC.",12,UI.Muted);if(entryMode)status.Visibility=Visibility.Collapsed;status.Margin=new Thickness(0,12,0,0);DockPanel.SetDock(status,Dock.Bottom);root.Children.Add(status);
  var side=new StackPanel{Width=220,Margin=new Thickness(20,0,0,0)};var sideScroll=new ScrollViewer{Content=side,Width=260,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};DockPanel.SetDock(sideScroll,Dock.Right);root.Children.Add(sideScroll);side.Children.Add(UI.Label(entryMode?"NEW ENTRY":"YOUR SELECTION",10,UI.Muted));selected=new Image{Height=265,Stretch=Stretch.Uniform,Margin=new Thickness(8)};side.Children.Add(new Border{Child=selected,Background=UI.Paper,BorderBrush=UI.Line,BorderThickness=new Thickness(1),Margin=new Thickness(0,12,0,10)});selectedTitle=UI.Label(entryMode?"Choose a result to continue.":"No cover selected",13,UI.Text);side.Children.Add(selectedTitle);use=UI.Button(entryMode?"Continue without cover":"Use this cover",Accept,true);use.IsEnabled=false;use.Margin=new Thickness(0,12,0,8);side.Children.Add(use);
  var urlLabel=UI.Label("Or paste a direct image URL:",12,UI.Muted);urlLabel.Visibility=entryMode?Visibility.Collapsed:Visibility.Visible;side.Children.Add(urlLabel);url=new TextBox{Height=60,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8)};url.Visibility=entryMode?Visibility.Collapsed:Visibility.Visible;side.Children.Add(url);var get=UI.Button("Download URL",()=>SelectUrl(url.Text));get.Margin=new Thickness(0);get.Visibility=entryMode?Visibility.Collapsed:Visibility.Visible;side.Children.Add(get);
  if(entryMode){((FrameworkElement)selected.Parent).Visibility=Visibility.Collapsed;sideScroll.SetBinding(UIElement.VisibilityProperty,new System.Windows.Data.Binding("IsEnabled"){Source=use,Converter=new BooleanToVisibilityConverter()});search.IsEnabled=false;local.IsEnabled=false;provider.SelectionChanged+=(s,e)=>{CancelThumbnails();tiles.Children.Clear();selectedResult=null;candidate=null;selected.Source=null;use.IsEnabled=false;selectedTitle.Text="Choose a result to continue.";search.IsEnabled=provider.SelectedIndex>=0&&!busy;local.IsEnabled=provider.SelectedIndex>=0&&!busy;SetStatus("");status.Visibility=Visibility.Collapsed;};}
  tiles=new WrapPanel();root.Children.Add(new ScrollViewer{Content=tiles,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});if(autoSearch)Loaded+=(s,e)=>{if(!string.IsNullOrWhiteSpace(query.Text))Search();};Closed+=(s,e)=>{closed=true;cancellation.Cancel();selected.Source=null;selectedTile=null;tiles.Children.Clear();cache.Clear();foreach(string path in candidates)if(path!=SelectedPath)TryDelete(path);cancellation.Dispose();};KeyDown+=(s,e)=>{if(e.Key==Key.Escape)Close();};
 }
 internal void SetStatus(string message){status.Text=message;status.Visibility=string.IsNullOrEmpty(message)?Visibility.Collapsed:Visibility.Visible;}
 internal async void Search(){await SearchAsync();}
 internal async Task SearchAsync(){if(busy||closed)return;if(entryMode&&provider.SelectedIndex<0){SetStatus("Choose a media type before searching.");provider.Focus();return;}if(string.IsNullOrWhiteSpace(query.Text)){SetStatus("Enter a title to search.");return;}busy=true;search.IsEnabled=false;if(entryMode){provider.IsEnabled=false;selectedResult=null;candidate=null;selected.Source=null;selectedTitle.Text="Choose a result to continue.";use.IsEnabled=false;}SetStatus(entryMode?"Searching for entries…":"Searching for covers…");CancelThumbnails();tiles.Children.Clear();try{
   string source=(string)provider.SelectedItem,key=source+"\n"+query.Text.Trim(),notice="";List<CoverResult> found;
   if(entryMode){if(!cache.TryGetValue(key,out found)){found=await EntrySearchCatalog.Search(query.Text,source,cancellation.Token,new Progress<string>(message=>{if(!closed&&busy)SetStatus(message);}));cache[key]=found;}}else if(!cache.TryGetValue(key,out found)){try{found=await CoverCatalog.Search(query.Text,source,media,cancellation.Token,new Progress<string>(message=>{if(!closed&&busy)SetStatus(message);}));}catch(Exception ex){if(source!=CoverCatalog.Providers[0])throw;found=null;notice="The suggested catalog did not respond. "+ex.Message+". ";}if((found==null||found.Count==0)&&source==CoverCatalog.Providers[0]&&CoverCatalog.Provider(media)!=CoverCatalog.Providers[7]){found=await CoverCatalog.Search(query.Text,CoverCatalog.Providers[7],media,cancellation.Token);notice+="General results. ";}if(found==null)throw new InvalidOperationException("The catalog did not respond. Try another source.");cache[key]=found;}
   var games=found as CatalogResults;if(games!=null)notice+=games.Notice;if(closed)return;await Populate(found,true);if(!closed)SetStatus(entryMode?notice+(found.Count==0?"No entries found.":""):notice+(found.Count==0?"No covers found. Try the original title or another catalog.":found.Count+" results. Choose one to download the full cover."));
  }catch(OperationCanceledException){if(!closed)SetStatus("The search timed out. Try again or use another catalog.");}catch(Exception ex){if(!closed)SetStatus(entryMode?"Search failed. Try again, choose another media type or add manually.":"Search failed: "+ex.Message+" You can choose a local file.");}finally{busy=false;if(!closed){search.IsEnabled=!entryMode||provider.SelectedIndex>=0;provider.IsEnabled=true;}}}
 internal Task Populate(List<CoverResult> found,bool load){CancelThumbnails();tiles.Children.Clear();var pending=new List<Task>();var limit=load?new SemaphoreSlim(3):null;var batch=load?CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token):null;thumbnails=batch;var displayed=entryMode&&((string)provider.SelectedItem=="Game"||(string)provider.SelectedItem=="Visual novel")?CoverCatalog.PrioritizeSteam(found):found;foreach(var item in displayed){var result=item;var tile=new Border{Width=158,Margin=new Thickness(0,0,12,16),Background=UI.Paper,BorderBrush=UI.Line,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(4)};var stack=new StackPanel();var preview=new Grid{Height=210,Background=UI.Brush("#293A49")};var fallback=UI.Serif(result.Title,16);fallback.TextAlignment=TextAlignment.Center;fallback.Margin=new Thickness(12);fallback.VerticalAlignment=VerticalAlignment.Center;preview.Children.Add(fallback);var image=new Image{Stretch=Stretch.Uniform};preview.Children.Add(image);stack.Children.Add(preview);var title=UI.Label(result.Title,12,UI.Text);title.Margin=new Thickness(9,9,9,4);title.Height=34;title.TextTrimming=TextTrimming.CharacterEllipsis;title.ToolTip=result.Title;stack.Children.Add(title);var metadata=new StackPanel{Height=40,Margin=new Thickness(9,0,9,8)};var label=UI.Label(entryMode?(string)provider.SelectedItem:result.Source,10,UI.Muted);label.ToolTip=entryMode?null:result.Source;metadata.Children.Add(label);if(result.SteamIntegrated){var integrated=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,5,0,0)};var check=UI.Icon("M 1,5 L 4,8 10,1",11,false,UI.Accent);check.Margin=new Thickness(0,0,5,0);integrated.Children.Add(check);integrated.Children.Add(UI.Label("Steam integrated",11,UI.Accent));System.Windows.Automation.AutomationProperties.SetName(integrated,"Steam integrated");metadata.Children.Add(integrated);}stack.Children.Add(metadata);var button=UI.Button("Choose",()=>SelectResult(result,tile));button.Padding=new Thickness(8,6,8,6);button.Margin=new Thickness(8,0,8,8);stack.Children.Add(button);tile.Child=stack;tiles.Children.Add(tile);if(load)pending.Add(LoadThumbnail(result,image,fallback,limit,batch.Token));else if(File.Exists(result.Thumbnail))try{image.Source=UI.Bitmap(result.Thumbnail);fallback.Visibility=Visibility.Collapsed;}catch{}}if(load)PendingThumbnails=FinishThumbnails(pending,limit,batch);return Task.FromResult(0);}
 void CancelThumbnails(){if(thumbnails!=null)thumbnails.Cancel();}
 async Task FinishThumbnails(List<Task> pending,SemaphoreSlim limit,CancellationTokenSource batch){
  try{await Task.WhenAll(pending);}catch(OperationCanceledException){}finally{if(ReferenceEquals(thumbnails,batch))thumbnails=null;batch.Dispose();limit.Dispose();}
 }
 async Task LoadThumbnail(CoverResult result,Image image,TextBlock fallback,SemaphoreSlim limit,CancellationToken token){
  bool entered=false;
  try{
   await limit.WaitAsync(token);entered=true;byte[] bytes=null;
   try{bytes=await CoverFiles.Download(string.IsNullOrWhiteSpace(result.Thumbnail)?result.Url:result.Thumbnail,token);}catch(OperationCanceledException){throw;}catch{}
   token.ThrowIfCancellationRequested();
   if(bytes==null&&!string.IsNullOrWhiteSpace(result.FallbackUrl))bytes=await CoverFiles.Download(result.FallbackUrl,token);
   if(bytes!=null){var bitmap=await Task.Run(()=>CoverFiles.Image(bytes,260));if(!closed&&!token.IsCancellationRequested){image.Source=bitmap;fallback.Visibility=Visibility.Collapsed;}}
  }catch(OperationCanceledException){}catch{}finally{if(entered)limit.Release();}
 }
 async void SelectResult(CoverResult result,Border tile){if(busy||closed)return;if(entryMode){selectedResult=result;if(string.IsNullOrWhiteSpace(result.Url)){Accept();return;}}if(!await SelectUrlAsync(result.Url,result.FallbackUrl)||closed){if(entryMode&&!closed){selectedTitle.Text=result.Title;use.IsEnabled=true;SetStatus("The cover could not be downloaded. Try again or continue without a cover.");}return;}selectedTitle.Text=entryMode?result.Title:result.Title+" · "+result.Source;if(selectedTile!=null)selectedTile.BorderBrush=UI.Line;selectedTile=tile;tile.BorderBrush=UI.Accent;if(entryMode)Accept();}
 internal async void SelectUrl(string address){await SelectUrlAsync(address,null);}
 internal async Task<bool> SelectUrlAsync(string address,string fallback=null){if(busy||closed)return false;busy=true;use.IsEnabled=false;search.IsEnabled=false;if(entryMode)provider.IsEnabled=false;SetStatus("Downloading and validating the cover…");bool success=false;try{byte[] bytes=null;try{bytes=await CoverFiles.Download(address.Trim(),cancellation.Token);}catch{if(string.IsNullOrWhiteSpace(fallback))throw;}if(bytes==null)bytes=await CoverFiles.Download(fallback,cancellation.Token);if(!closed){var prepared=await Task.Run(()=>{string path=CoverFiles.SaveImage(bytes);try{return Tuple.Create(path,(BitmapSource)UI.Bitmap(path));}catch{TryDelete(path);throw;}});if(closed){TryDelete(prepared.Item1);return false;}LoadPreparedCandidate(prepared.Item1,prepared.Item2);success=true;selectedTitle.Text="Downloaded cover";}}catch(Exception ex){if(!closed)SetStatus("Could not download the image: "+ex.Message);}finally{busy=false;if(!closed){use.IsEnabled=candidate!=null;search.IsEnabled=true;provider.IsEnabled=true;}}if(!success&&candidate!=null)status.Text+=" Your previous selection has been kept.";return success;}
 internal void LoadCandidate(byte[] bytes){string path=CoverFiles.SaveImage(bytes);LoadPreparedCandidate(path,UI.Bitmap(path));}
 void LoadPreparedCandidate(string path,BitmapSource bitmap){if(selectedTile!=null){selectedTile.BorderBrush=UI.Line;selectedTile=null;}candidates.Add(path);candidate=path;selected.Source=bitmap;use.IsEnabled=true;SetStatus(entryMode?"":"Cover ready. Click Use this cover, then save the entry.");}
 internal void Accept(){if(entryMode){if(busy)return;if(selectedResult==null)return;SelectedEntry=EntrySearchCatalog.Create(selectedResult,(string)provider.SelectedItem,candidate);if(candidate!=null){SelectedPath=candidate;IsDownloaded=true;}DialogResult=true;return;}if(candidate==null)return;SelectedPath=candidate;IsDownloaded=true;DialogResult=true;}
 internal void SetSearchMedia(string type){provider.SelectedItem=type;}
 internal bool SearchMediaIsBlank{get{return provider.SelectedIndex<0;}}
 internal void AcceptEntry(CoverResult result){selectedResult=result;Accept();}
 void AddManually(){if(busy||closed||provider.SelectedIndex<0)return;SelectedEntry=new Entry{Title=query.Text.Trim(),Media=EntrySearchCatalog.Media((string)provider.SelectedItem)};DialogResult=true;}
 void PickLocal(){var dialog=new Microsoft.Win32.OpenFileDialog{Title="Choose a local cover",Filter="Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp|All files|*.*"};if(dialog.ShowDialog(this)==true)try{if(UI.Bitmap(dialog.FileName)==null)throw new Exception("Empty image.");SelectedPath=dialog.FileName;IsDownloaded=false;DialogResult=true;}catch(Exception ex){UI.Error(this,"Could not read the image. Try PNG or JPG.\n\n"+ex.Message);}}
 static void TryDelete(string path){try{File.Delete(path);}catch{}}
}
public static class CoverTests {
 static int count;static void Check(bool condition,string name){if(!condition)throw new Exception("FAIL: "+name);count++;}
 static byte[] Fixture(){var image=BitmapSource.Create(2,3,96,96,PixelFormats.Bgra32,null,new byte[]{180,150,100,255,180,150,100,255,180,150,100,255,180,150,100,255,180,150,100,255,180,150,100,255},8);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));using(var memory=new MemoryStream()){png.Save(memory);return memory.ToArray();}}
 public static int RunCatalog(string folder){try{foreach(var pair in new[]{new[]{"anilist",CoverCatalog.Providers[1]},new[]{"books",CoverCatalog.Providers[4]},new[]{"tvmaze",CoverCatalog.Providers[5]},new[]{"vndb",CoverCatalog.Providers[6]},new[]{"wikipedia",CoverCatalog.Providers[7]}}){var results=CoverCatalog.Parse(pair[1],File.ReadAllText(Path.Combine(folder,pair[0]+".json")));Check(results.Count>0,pair[0]+" real API data parsed");Check(results.All(i=>CoverNet.IsWeb(i.Url)),pair[0]+" image URLs");}Check(CoverCatalog.Parse(CoverCatalog.Providers[1],"{\"data\":{\"Page\":{\"media\":[]}}}").Count==0,"empty search response");Check(CoverFiles.Image(File.ReadAllBytes(Path.Combine(folder,"steam-cover.jpg")),1400).PixelHeight>0,"real Steam cover decoded");Check(CoverFiles.Image(File.ReadAllBytes(Path.Combine(folder,"anime-cover.jpg")),1400).PixelHeight>0,"real AniList cover decoded");File.WriteAllText(Path.Combine(folder,"catalog-test-results.txt"),"PASS: "+count+" checks with live catalog responses and real cover images.");return 0;}catch(Exception ex){File.WriteAllText(Path.Combine(folder,"catalog-test-results.txt"),ex.ToString());return 1;}}
 public static int Run(string root){Directory.CreateDirectory(root);Store.Root=root;Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;int exit=1;var picker=new CoverPicker("Frieren","Anime",false){ShowInTaskbar=false,Opacity=0};picker.Loaded+=async(s,e)=>{System.Net.Sockets.TcpListener listener=null;try{var png=Fixture();string data="data:image/png;base64,"+Convert.ToBase64String(png);Check(CoverFiles.DecodeData(data).SequenceEqual(png),"data URI");bool rejected=false;try{CoverFiles.SaveImage(Encoding.UTF8.GetBytes("not an image"));}catch{rejected=true;}Check(rejected,"reject invalid payload");rejected=false;try{CoverFiles.SaveImage(new byte[CoverFiles.MaxBytes+1]);}catch{rejected=true;}Check(rejected,"reject oversized image");listener=new System.Net.Sockets.TcpListener(IPAddress.Loopback,0);listener.Start();var server=listener;var thread=new Thread(()=>{try{while(true){var incoming=server.AcceptTcpClient();ThreadPool.QueueUserWorkItem(o=>{try{using(var client=incoming)using(var stream=client.GetStream()){client.ReceiveTimeout=3000;new StreamReader(stream).ReadLine();byte[] header=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: image/png\r\nContent-Length: "+png.Length+"\r\nConnection: close\r\n\r\n");stream.Write(header,0,header.Length);stream.Write(png,0,png.Length);stream.Flush();}}catch{}});}}catch{}});thread.IsBackground=true;thread.Start();string address="http://127.0.0.1:"+((IPEndPoint)listener.LocalEndpoint).Port+"/cover.png";Check((await CoverFiles.Download(address,CancellationToken.None)).SequenceEqual(png),"HTTP download");await picker.SelectUrlAsync(address);Check(picker.HasCandidate,"selection download");string previous=picker.CandidatePath;await picker.SelectUrlAsync(data);Check(previous!=picker.CandidatePath,"selection replaced");using(var file=File.OpenRead(picker.CandidatePath)){var frame=BitmapDecoder.Create(file,BitmapCreateOptions.None,BitmapCacheOption.OnLoad).Frames[0];Check(frame.PixelWidth==2&&frame.PixelHeight==3,"PNG dimensions");}picker.Accept();Check(!File.Exists(previous),"unused selection cleaned");Check(File.Exists(picker.SelectedPath),"confirmed selection retained");var cancel=new CoverPicker("Test","Anime",false){ShowInTaskbar=false,Opacity=0};cancel.Show();cancel.LoadCandidate(png);string canceled=cancel.CandidatePath;cancel.Close();Check(!File.Exists(canceled),"cancel cleanup");var lib=new Library();lib.Entries.Add(new Entry{Title="Cover",Cover=picker.SelectedPath});Store.Save(lib);Check(Store.Load().Entries[0].Cover==picker.SelectedPath,"saved cover persisted");File.WriteAllText(Path.Combine(root,"cover-test-results.txt"),"PASS: "+count+" cover checks. HTTP download, validation, confirmation, cancel cleanup, persistence.");exit=0;}catch(Exception ex){File.WriteAllText(Path.Combine(root,"cover-test-results.txt"),ex.ToString());if(picker.IsVisible)picker.Close();}finally{if(listener!=null)listener.Stop();}};picker.ShowDialog();return exit;}
}
}
