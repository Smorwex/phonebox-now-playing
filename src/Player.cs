using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Drawing;
using System.Drawing.Imaging;
using System.Web.Script.Serialization;
using System.Collections.Generic;
class Player {
 static readonly string Api=ResolveApi();
 static string ResolveApi() {
  int port=8765;
  var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"agent-port.txt");
  if(File.Exists(path)) {
   int configured;
   if(Int32.TryParse(File.ReadAllText(path).Trim(),out configured) && configured>=1 && configured<=65535)
    port=configured;
  }
  return "http://127.0.0.1:"+port+"/api/";
 }
 class LocalClient : WebClient {
  protected override WebRequest GetWebRequest(Uri uri){
   var r=base.GetWebRequest(uri);r.Timeout=5000;
   var h=r as HttpWebRequest;
   if(h!=null){h.ReadWriteTimeout=5000;h.AllowAutoRedirect=false;}
   return r;
  }
 }
 static WebClient Client() { return new LocalClient {Proxy=null,Encoding=Encoding.UTF8}; }
 static string Get(Dictionary<string,object> d,string key) {return d.ContainsKey(key)?Convert.ToString(d[key]):"";}
 internal sealed class Covers {
  string previous="",lastArt="",lastArtId="",lastKey="";
  public DateTime refresh=DateTime.MinValue;
  DateTime republish=DateTime.MinValue;
  public void Reset(){refresh=republish=DateTime.MinValue;lastKey="";}
  public static bool IsStremio(string app){
   return System.Text.RegularExpressions.Regex.IsMatch(app,@"(?i)(^|[^a-z0-9])stremio($|[^a-z0-9])");
  }
  public string Update(Dictionary<string,object> m,Func<string,byte[]> download,JavaScriptSerializer serializer){
   if(m==null)m=new Dictionary<string,object>();
   string app=Get(m,"app"),id=Get(m,"artId"),track=Get(m,"title"),artist=Get(m,"artist"),album=Get(m,"album");
   bool stream=IsStremio(app);
   string identity=serializer.Serialize(new[]{app,track,artist,album});
   if(identity!=previous){lastArt="";lastArtId="";previous=identity;}
   long modified=stream?File.GetLastWriteTimeUtc(Film.FileName).Ticks:0;
   string key=identity+"|"+id+"|"+modified;
   if(key==lastKey && DateTime.UtcNow<refresh)return null;
   string art="",title="";
   if(stream && File.Exists(Film.FileName)){
    Film film=null;
    try { film=Film.Load(); }
    catch (IOException) { }
    catch (UnauthorizedAccessException) { }
    catch (ArgumentException) { }
    catch (InvalidOperationException) { }
    if(film!=null && film.enabled && !String.IsNullOrWhiteSpace(film.title) && film.src!=null && film.src.StartsWith("data:image/jpeg;base64,")){
     art=film.src;title=film.title;
    }
   }
   int number;
   bool hasId=Int32.TryParse(id,out number)&&number>0;
   // A new nonzero ID can arrive with the same title (e.g. generic browser
   // metadata). Retain the old image only through a gap for the same ID.
   if(hasId && id!=lastArtId){lastArt="";lastArtId=id;}
   bool retry=false;
   if(art.Length==0 && hasId){
    try {
     using(var input=new MemoryStream(download(id)))
     using(var img=Image.FromStream(input))art=Film.Encode(img);
     if(track.Length!=0)lastArt=art;
    }catch(Exception){retry=true;}
   }
   if(art.Length==0 && track.Length!=0)art=lastArt;
   bool alreadyMissing=retry && key==lastKey && DateTime.UtcNow<republish;
   lastKey=key;
   refresh=DateTime.UtcNow.AddSeconds(retry?3:60);
   if(alreadyMissing)return null;
   republish=DateTime.UtcNow.AddSeconds(60);
   return serializer.Serialize(new {id=id,src=art,app=app,custom=title,track=track,artist=artist,album=album});
  }
 }
 public static void Main(string[] args) {
  try {
   if(args.Length>0) {
    string action=args[0];
    if(action=="seek"&&args.Length==2) {
     int ms;
     if(!Int32.TryParse(args[1],out ms)||ms<0||ms>86400000)return;
     action+="?ms="+ms;
    }else if(action!="prev"&&action!="next"&&action!="playpause")return;
    using(var w=Client())w.UploadData(Api+"media/"+action,"POST",new byte[0]);
    return;
   }
   bool first;
   using(var gate=new Mutex(true,@"Local\PhoneBoxNowPlaying",out first)) {
    if(!first)return;
    var covers=new Covers();
    var serializer=new JavaScriptSerializer();
    int errors=0;
    while(true) {
     try {
      using(var w=Client()){
       var resp=serializer.Deserialize<Dictionary<string,object>>(w.DownloadString(Api+"media"));
       var m=resp["media"] as Dictionary<string,object>;
       var payload=covers.Update(m,id=>w.DownloadData(Api+"art?id="+id),serializer);
       if(payload!=null) {
        w.Headers[HttpRequestHeader.ContentType]="application/json; charset=utf-8";
        w.UploadString(Api+"push/pbcover?ttl=240","POST",payload);
       }
       errors=0;
      }
     } catch(Exception){errors=Math.Min(5,errors+1);covers.Reset();}
     Thread.Sleep(errors>0?errors*2000:900);
    }
   }
  } catch(Exception) {Environment.ExitCode=1;}
 }
}
