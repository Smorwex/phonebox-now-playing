using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Web.Script.Serialization;
class TestCovers {
 static void Check(bool ok){if(!ok)throw new Exception("Test failed");}
 public static void Main(){
  Film.FileName=Path.GetFullPath("dist/test-data/cover-test.json");
  byte[] png;
  using(var b=new Bitmap(336,188))
  using(var ms=new MemoryStream()){
   b.Save(ms,ImageFormat.Png);png=ms.ToArray();
   new Film{title="Test Stremio",src=Film.Encode(b),enabled=true}.Save();
  }
  var d=new Dictionary<string,object>{{"app","Firefox"},{"title","Film"},{"artId",0},{"artist","Channel"}};
  var c=new Player.Covers();
  var js=new JavaScriptSerializer();
  int calls=0;
  Func<string,byte[]> download=id=>{calls++;return png;};
  Func<string,Dictionary<string,string>> parse=s=>js.Deserialize<Dictionary<string,string>>(s);
  Check(parse(c.Update(d,download,js))["src"]=="" && calls==0);
  d["artId"]=1;
  var pic=parse(c.Update(d,download,js))["src"];
  Check(pic.Length>100 && calls==1);
  d["artId"]=0;
  Check(parse(c.Update(d,download,js))["src"]==pic && calls==1);
  d["artId"]=9;
  Check(parse(c.Update(d,id=>{throw new IOException();},js))["src"]=="");
  d["artId"]=0;
  Check(parse(c.Update(d,download,js))["src"]=="");
  d["title"]="Video 2";
  Check(parse(c.Update(d,download,js))["src"]=="");
  d["artId"]=2;
  Check(parse(c.Update(d,id=>{throw new IOException();},js))["src"]=="");
  for(int i=0;i<70;i++){c.refresh=DateTime.MinValue;c.Update(d,id=>{throw new IOException();},js);}
  c.refresh=DateTime.MinValue;
  Check(parse(c.Update(d,download,js))["src"]==pic);
  d["app"]="stremio-shell-ng";d["artId"]=0;
  var film=parse(c.Update(d,download,js));
  Check(film["custom"]=="Test Stremio" && film["src"].Length>100);
  File.WriteAllText(Film.FileName,"{ invalid JSON");
  c.Reset();
  d["artId"]=3;
  var fallback=parse(c.Update(d,download,js));
  Check(fallback["custom"]=="" && fallback["src"]==pic);
  d["artId"]=0;
  foreach(var app in new[]{"Spotify","Firefox","VLC"}){
   d["app"]=app;
   var other=parse(c.Update(d,download,js));Check(other["custom"]=="" && other["src"]=="");
  }
  Console.WriteLine("PASS no artwork, delayed cover, cache, 70 failures, recovery, Stremio isolation");
 }
}
