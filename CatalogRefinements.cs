using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace BacklauncherApp {
// Store search calls DLCs "app" too. Inspect metadata instead of guessing from names.
public static class SteamResultFilter {
 sealed class CachedType {public string Type;public DateTime Expires,Added;}
 static readonly Dictionary<string,CachedType> cache=new Dictionary<string,CachedType>();
 static readonly SemaphoreSlim requests=new SemaphoreSlim(3);
 internal static string ParseType(string id,string json){var root=new JavaScriptSerializer().DeserializeObject(json);return object.Equals(CoverCatalog.Get(root,id,"success"),true)?Convert.ToString(CoverCatalog.Get(root,id,"data","type")).ToLowerInvariant():null;}
 static async Task<string> ReadType(string id,CancellationToken token){var bytes=await CoverNet.GetBytes("https://store.steampowered.com/api/appdetails?appids="+id+"&filters=basic&l=english&cc=US",null,1024*1024,token).ConfigureAwait(false);return ParseType(id,Encoding.UTF8.GetString(bytes));}
 internal static void ClearCache(){lock(cache)cache.Clear();}
 static async Task<string> Type(string id,CancellationToken token,Func<string,CancellationToken,Task<string>> read){
  token.ThrowIfCancellationRequested();lock(cache){CachedType hit;if(cache.TryGetValue(id,out hit)&&hit.Expires>DateTime.UtcNow)return hit.Type;}await requests.WaitAsync(token).ConfigureAwait(false);
  try{
   lock(cache){CachedType found;if(cache.TryGetValue(id,out found)&&found.Expires>DateTime.UtcNow)return found.Type;}
   string type=null;try{type=await read(id,token).ConfigureAwait(false);}catch(OperationCanceledException){throw;}catch{}
   token.ThrowIfCancellationRequested();
   lock(cache){if(cache.Count>=512&&!cache.ContainsKey(id))cache.Remove(cache.OrderBy(p=>p.Value.Added).First().Key);cache[id]=new CachedType{Type=type,Added=DateTime.UtcNow,Expires=DateTime.UtcNow.AddMinutes(string.IsNullOrWhiteSpace(type)?1:1440)};}
   return type;
  }finally{requests.Release();}
 }
 public static async Task<CatalogResults> Filter(IEnumerable<CoverResult> items,CancellationToken cancel,Func<string,CancellationToken,Task<string>> read=null,int timeoutMs=6000){
  if(read==null)read=ReadType;var candidates=items.Where(item=>SteamIds.ValidId(item.AppId)).GroupBy(item=>item.AppId).Select(g=>g.First()).Take(12).ToArray();
  using(var budget=CancellationTokenSource.CreateLinkedTokenSource(cancel)){
   budget.CancelAfter(timeoutMs);int unverified=0;
   var tasks=candidates.Select(async item=>{string type=null;try{type=await Type(item.AppId,budget.Token,read).ConfigureAwait(false);}catch(OperationCanceledException){cancel.ThrowIfCancellationRequested();}if(string.IsNullOrWhiteSpace(type))Interlocked.Increment(ref unverified);return type=="dlc"?null:item;}).ToArray();
   var checkedItems=await Task.WhenAll(tasks).ConfigureAwait(false);cancel.ThrowIfCancellationRequested();var result=new CatalogResults{Notice=unverified>0?"Some Steam results could not be checked for DLC. ":""};result.AddRange(checkedItems.Where(item=>item!=null));return result;
  }
 }
}
}
