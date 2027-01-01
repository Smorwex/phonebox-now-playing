using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
class Test {
 [STAThread] public static void Main(){
  Film.FileName=Path.GetFullPath("dist/test-data/film.json");
  using(var b=new Bitmap(240,320)){
   var f=new Film{title="Żółć",enabled=true,src=Film.Encode(b)};
   f.Save();f.Save();
   var old=Film.Load();
   if(old.title!=f.title||old.src!=f.src||!old.enabled)throw new Exception("Test failed");
   using(var window=new Editor()){
    if(window.ShowInTaskbar)throw new Exception("Editor appears on the taskbar");
    var windowStyles=(CreateParams)typeof(Editor).GetProperty("CreateParams",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(window,null);
    if((windowStyles.ExStyle&0x80)==0 || (windowStyles.ExStyle&0x40000)!=0)throw new Exception("Editor taskbar flags");
    var panel=(Panel)typeof(Editor).GetField("cover",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(window);
    if(panel.Width!=panel.Height)throw new Exception("Preview must be square");
    var crop=typeof(Editor).GetMethod("CoverCrop",BindingFlags.Static|BindingFlags.NonPublic);
    if((RectangleF)crop.Invoke(null,new object[]{new Size(336,188)})!=new RectangleF(74,0,188,188))throw new Exception("Landscape crop");
    if((RectangleF)crop.Invoke(null,new object[]{new Size(240,320)})!=new RectangleF(0,40,240,240))throw new Exception("Portrait crop");
    var input=(TextBox)typeof(Editor).GetField("input",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(window);
    var commit=typeof(Editor).GetMethod("Commit",BindingFlags.Instance|BindingFlags.NonPublic);
    input.Text="";
    commit.Invoke(window,null);
    if(window.IsDisposed)throw new Exception("Invalid save closed the editor");
    input.Text="Nowy tytuł";
    commit.Invoke(window,null);
    if(!window.IsDisposed||Film.Load().title!="Nowy tytuł")throw new Exception("Editor did not save and close");
    Console.WriteLine("PASS editor taskbar, validation, save and close, square preview");
   }
  }
 }
}
