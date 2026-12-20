using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace BacklauncherApp {
public class GameResults:CatalogResults{}
public class ThumbnailIndex{public DateTime Updated{get;set;}public List<string> PendingPlatforms{get;set;}[ScriptIgnore]public string Notice{get;set;}public Dictionary<string,List<string>> Platforms{get;set;}public ThumbnailIndex(){Platforms=new Dictionary<string,List<string>>();}}
public static class GameCovers {
 public static int LiveTest(string folder){try{Store.Root=Path.Combine(folder,"isolated-cache");var results=Search("The King of Fighters 98",CancellationToken.None,null).GetAwaiter().GetResult();if(!results.Any(x=>x.Source=="Steam")||!results.Any(x=>x.Source.StartsWith("Libretro")))throw new IOException("Both sources were not available in this execution environment.");var image=results.First(x=>x.Source.StartsWith("Libretro"));var bytes=CoverFiles.Download(image.Url,CancellationToken.None).GetAwaiter().GetResult();if(CoverFiles.Image(bytes,260).PixelHeight<1)throw new IOException("Invalid image.");File.WriteAllText(Path.Combine(folder,"live-game-test-results.txt"),"PASS: native Steam request, cached Libretro search, combined results and live Libretro cover download/decode.");return 0;}catch(Exception ex){File.WriteAllText(Path.Combine(folder,"live-game-test-results.txt"),ex.ToString());return 1;}}
 public static int Test(string folder){try{var index=new ThumbnailIndex();index.Platforms["Nintendo - Super Nintendo Entertainment System"]=Names(File.ReadAllText(Path.Combine(folder,"snes.html")),false).ToList();index.Platforms["SNK - Neo Geo"]=Names(File.ReadAllText(Path.Combine(folder,"neogeo.html")),false).ToList();int checks=0;Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);checks++;};check(Names(File.ReadAllText(Path.Combine(folder,"root.html")),true).Contains("SNK - Neo Geo"),"platform index parsing");var mario=Match(index,"Super Mario World");check(mario.Any(x=>x.Title.StartsWith("Super Mario World (")&&x.Source.Contains("Super Nintendo")),"Super Mario World has selectable SNES covers");var retro=Match(index,"The King of Fighters 98");check(retro.Count>0&&retro.Any(x=>x.Source.Contains("Neo Geo")),"King of Fighters 98 punctuation and word order matching");var steam=CoverCatalog.Parse("Steam",File.ReadAllText(Path.Combine(folder,"steam-kof.json")));check(steam.Count>0&&steam.All(x=>x.Source=="Steam"),"live Steam search results parsed");var combined=Merge(steam,retro);check(combined.Any(x=>x.Source=="Steam")&&combined.Any(x=>x.Source.StartsWith("Libretro")),"both sources appear in one result list");check(Merge(new List<CoverResult>(),mario).Count==mario.Count,"Libretro results survive empty Steam search");check(Merge(steam,new List<CoverResult>()).Count==steam.Count,"Steam results survive missing Libretro");check(!Names("<a href=\"../\">bad</a><a href=\"https://evil.test/\">bad</a><a href=\"Good%20Game.png\">ok</a>",false).Any(x=>x.Contains("..")||x.Contains(":")),"unsafe directory links ignored");check(mario.All(x=>x.Url.StartsWith(Host)&&x.Thumbnail==x.Url),"cover links target public Libretro server");check(CoverCatalog.Provider("Game")==CoverCatalog.Providers[3]&&CoverCatalog.Providers[3].Contains("Steam + Libretro"),"game search independent of launcher target");Store.Root=Path.Combine(folder,"isolated-cache");Directory.CreateDirectory(Store.Root);index.Updated=DateTime.UtcNow;Save(index);var loaded=Load();check(Match(loaded,"Super Mario World").Count==mario.Count,"compressed index roundtrip");long size=new FileInfo(IndexFile).Length;Save(index);check(Directory.GetFiles(Store.Root).Length==1&&new FileInfo(IndexFile).Length==size,"index replaced without accumulating backups");File.WriteAllText(Path.Combine(folder,"game-catalog-test-results.txt"),"PASS: "+checks+" game cover checks\r\nMario Libretro results: "+mario.Count+"\r\nKOF98 Steam results: "+steam.Count+"\r\nKOF98 Libretro results: "+retro.Count+"\r\nTwo-platform compressed index: "+size+" bytes");return 0;}catch(Exception ex){File.WriteAllText(Path.Combine(folder,"game-catalog-test-results.txt"),ex.ToString());return 1;}}
 internal const string Host="https://thumbnails.libretro.com/";
 static readonly SemaphoreSlim indexLock=new SemaphoreSlim(1);static WeakReference cachedIndex;static string memoryRoot;
 static string IndexFile{get{return Path.Combine(Store.Root,"libretro-index.json.gz");}}
 public static IEnumerable<string> Names(string html,bool folders){foreach(Match match in Regex.Matches(html,"href\\s*=\\s*(?:\"([^\"]+)\"|'([^']+)')",RegexOptions.IgnoreCase)){string name;try{name=Uri.UnescapeDataString(WebUtility.HtmlDecode((match.Groups[1].Success?match.Groups[1].Value:match.Groups[2].Value)));}catch{continue;}if(folders){if(!name.EndsWith("/"))continue;name=name.TrimEnd('/');}if(name.Length==0||name==".."||name.IndexOfAny(new[]{'/','\\',':','?','#','\r','\n'})>=0)continue;if(folders||name.EndsWith(".png",StringComparison.OrdinalIgnoreCase))yield return name;}}
 static readonly Regex annotations=new Regex(@"\([^)]*\)|\[[^]]*\]");
 public static string Normalize(string value){
  var text=new StringBuilder();bool separator=false;
  foreach(char c in (value??"").Normalize(NormalizationForm.FormD)){
   if(CharUnicodeInfo.GetUnicodeCategory(c)==UnicodeCategory.NonSpacingMark)continue;
   if(char.IsLetterOrDigit(c)){if(separator&&text.Length>0)text.Append(' ');text.Append(char.ToLowerInvariant(c));separator=false;}
   else separator=true;
  }
  return text.ToString();
 }
 sealed class Candidate {public int Score;public string Title,Platform,File;}
 static int Compare(Candidate a,Candidate b){int result=b.Score.CompareTo(a.Score);if(result==0)result=a.Title.Length.CompareTo(b.Title.Length);return result==0?StringComparer.CurrentCulture.Compare(a.Title,b.Title):result;}
 public static List<CoverResult> Match(ThumbnailIndex index,string term,CancellationToken cancel=default(CancellationToken)){
  string normalized=Normalize(term);var words=normalized.Split(' ').Where(w=>w.Length>0&&w!="the"&&w!="of"&&w!="a"&&w!="and").ToArray();
  var result=new List<CoverResult>();if(words.Length==0)return result;
  // Keep only the best 24 candidates. URLs and result objects are built once,
  // after ranking, rather than for every matching file in a large catalog.
  var best=new List<Candidate>(24);int scanned=0;
  foreach(var platform in index.Platforms)foreach(string file in platform.Value){
   if((scanned++&255)==0)cancel.ThrowIfCancellationRequested();
   string title=Path.GetFileNameWithoutExtension(file),name=Normalize(title);
   if(!words.All(w=>name.Contains(w)))continue;
   string canonical=Normalize(annotations.Replace(title,""));
   var item=new Candidate{Title=title,Platform=platform.Key,File=file,Score=(canonical==normalized?100:canonical.StartsWith(normalized)?60:0)+(title.Contains("(USA)")?5:0)};
   int position=0;while(position<best.Count&&Compare(best[position],item)<=0)position++;
   if(position>=24||best.Any(x=>x.Platform==item.Platform&&x.File==item.File))continue;
   best.Insert(position,item);if(best.Count>24)best.RemoveAt(24);
  }
  cancel.ThrowIfCancellationRequested();
  foreach(var item in best){string url=Host+Uri.EscapeDataString(item.Platform)+"/Named_Boxarts/"+Uri.EscapeDataString(item.File);result.Add(new CoverResult{Title=item.Title,Source="Libretro · "+item.Platform,Url=url,Thumbnail=url,PageUrl=url});}
  return result;
 }
 static ThumbnailIndex Load(){try{if(File.Exists(IndexFile)&&new FileInfo(IndexFile).Length<16*1024*1024)using(var file=File.OpenRead(IndexFile))using(var gzip=new GZipStream(file,CompressionMode.Decompress))using(var bytes=new MemoryStream()){var buffer=new byte[16384];int read;while((read=gzip.Read(buffer,0,buffer.Length))>0){if(bytes.Length+read>64*1024*1024)throw new IOException("Index too large.");bytes.Write(buffer,0,read);}var value=new JavaScriptSerializer{MaxJsonLength=64*1024*1024}.Deserialize<ThumbnailIndex>(Encoding.UTF8.GetString(bytes.GetBuffer(),0,(int)bytes.Length));if(value!=null&&value.Platforms!=null)return value;}}catch{}return new ThumbnailIndex();}
 static void Save(ThumbnailIndex index){Directory.CreateDirectory(Store.Root);string temp=IndexFile+"."+Guid.NewGuid().ToString("N")+".tmp";try{using(var file=File.Create(temp))using(var gzip=new GZipStream(file,CompressionMode.Compress)){byte[] bytes=Encoding.UTF8.GetBytes(new JavaScriptSerializer{MaxJsonLength=64*1024*1024}.Serialize(index));gzip.Write(bytes,0,bytes.Length);}if(File.Exists(IndexFile))File.Replace(temp,IndexFile,null);else File.Move(temp,IndexFile);}finally{if(File.Exists(temp))File.Delete(temp);}}
 static void PersistIndex(ThumbnailIndex index,IProgress<string> progress){try{Save(index);index.Notice=null;}catch{index.Notice="Libretro results are available, but the catalog could not be saved. Check write access to "+Store.Root+"; another download may be needed after restarting. ";if(progress!=null)progress.Report(index.Notice);}}
 static Task<ThumbnailIndex> EnsureIndex(CancellationToken cancel,IProgress<string> progress){return EnsureIndexCore(cancel,progress,(url,limit,token)=>CoverNet.GetBytes(url,null,limit,token));}
 internal static async Task<ThumbnailIndex> EnsureIndexCore(CancellationToken cancel,IProgress<string> progress,Func<string,int,CancellationToken,Task<byte[]>> fetch){
  await indexLock.WaitAsync(cancel);
  try{
   var memory=memoryRoot==Store.Root&&cachedIndex!=null?cachedIndex.Target as ThumbnailIndex:null;
   if(memory==null){memory=Load();memoryRoot=Store.Root;cachedIndex=new WeakReference(memory);}
   // A usable saved catalog never expires. Old catalogs have no pending list.
   if(memory.Platforms.Count>0&&(memory.PendingPlatforms==null||memory.PendingPlatforms.Count==0)){if(memory.Notice!=null)PersistIndex(memory,progress);return memory;}
   bool resuming=memory.PendingPlatforms!=null&&memory.PendingPlatforms.Count>0;
   string hint=resuming?"Resuming the saved catalog; completed platforms will not be downloaded again.":"The first load takes longer; later searches reuse the saved index.";
   if(progress!=null)progress.Report("Preparing the Libretro title index. "+hint);
   var platforms=resuming?memory.PendingPlatforms.ToList():Names(Encoding.UTF8.GetString(await fetch(Host,2*1024*1024,cancel)),true).Distinct().ToList();
   cancel.ThrowIfCancellationRequested();if(platforms.Count==0)throw new IOException("Libretro returned no platforms. Try again later.");
   // Build a separate snapshot: other searches may still be matching the previous one.
   var next=new ThumbnailIndex{Updated=DateTime.UtcNow,Platforms=new Dictionary<string,List<string>>(memory.Platforms),PendingPlatforms=platforms.ToList()};
   PersistIndex(next,progress);
   var gate=new SemaphoreSlim(4);int done=0,saved=0;
   var tasks=platforms.Select(async platform=>{
    await gate.WaitAsync(cancel);
    try{
     var bytes=await fetch(Host+Uri.EscapeDataString(platform)+"/Named_Boxarts/",12*1024*1024,cancel);cancel.ThrowIfCancellationRequested();
     var names=Names(Encoding.UTF8.GetString(bytes),false).Distinct().ToList();
     lock(next.Platforms){next.Platforms[platform]=names;next.PendingPlatforms.Remove(platform);if(++saved%8==0)PersistIndex(next,progress);}
    }catch(OperationCanceledException){cancel.ThrowIfCancellationRequested();}catch{/* Keep this platform pending; retain all completed platforms. */}
    finally{gate.Release();int completed=Interlocked.Increment(ref done);if(progress!=null)progress.Report("Preparing Libretro index: "+completed+" / "+platforms.Count+" platforms. "+hint);}
   }).ToArray();
   try{await Task.WhenAll(tasks);}
   finally{gate.Dispose();next.Updated=DateTime.UtcNow;PersistIndex(next,progress);cachedIndex=new WeakReference(next);}
   cancel.ThrowIfCancellationRequested();
   if(next.Platforms.Count==0)throw new IOException("Libretro did not respond. Saved preparation will resume next time.");
   if(next.PendingPlatforms.Count>0)next.Notice=(next.Notice??"")+"Libretro catalog is incomplete. The next search will retry only the remaining platforms. ";
   return next;
  }finally{indexLock.Release();}
 }
 static async Task<GameResults> Steam(string term,CancellationToken cancel){var result=new GameResults();try{var found=await CoverCatalog.SearchSteam(term,cancel);result.AddRange(found);var checkedSteam=found as CatalogResults;if(checkedSteam!=null)result.Notice+=checkedSteam.Notice;}catch(OperationCanceledException){if(cancel.IsCancellationRequested)throw;result.Notice="Steam timed out. ";}catch{result.Notice="Steam is unavailable. ";}return result;}
 static async Task<GameResults> Libretro(string term,CancellationToken cancel,IProgress<string> progress){var result=new GameResults();try{var index=await EnsureIndex(cancel,progress);result.AddRange(Match(index,term,cancel));result.Notice=index.Notice??"";}catch(OperationCanceledException){if(cancel.IsCancellationRequested)throw;result.Notice="Libretro timed out. Try again later. ";}catch{result.Notice="Libretro is unavailable. Try again later. ";}return result;}
 public static List<CoverResult> Merge(IEnumerable<CoverResult> steam,IEnumerable<CoverResult> libretro){return CoverCatalog.MergeResults(steam,libretro);}
 public static Task<List<CoverResult>> Search(string term,CancellationToken cancel,IProgress<string> progress){return Task.Run<List<CoverResult>>(async()=>{var steam=Steam(term,cancel);var libretro=Libretro(term,cancel,progress);await Task.WhenAll(steam,libretro);var result=new GameResults{Notice=steam.Result.Notice+libretro.Result.Notice};result.AddRange(Merge(steam.Result,libretro.Result));return result;},cancel);}
}
}
