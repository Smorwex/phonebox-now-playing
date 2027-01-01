using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Windows.Forms;
class CropTest {
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);}
 static object Field(object obj,string name){return obj.GetType().GetField(name,Flags).GetValue(obj);}
 static object Call(object obj,string name,params object[] args){return obj.GetType().GetMethod(name,Flags).Invoke(obj,args);}
 static Bitmap Decode(string url){using(var ms=new MemoryStream(Convert.FromBase64String(url.Substring(url.IndexOf(',')+1))))using(var image=Image.FromStream(ms))return new Bitmap(image);}
 static void ShowOffScreen(Form form,string path){
  form.StartPosition=FormStartPosition.Manual;form.Location=new Point(-32000,-32000);form.Show();
  Application.DoEvents();
  using(var b=new Bitmap(form.ClientSize.Width,form.ClientSize.Height)){form.DrawToBitmap(b,new Rectangle(Point.Empty,form.ClientSize));b.Save(path,ImageFormat.Png);}
  form.Hide();
 }
 [STAThread] public static void Main(){
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  Film.FileName=Path.GetFullPath("dist/test-data/film-crop-"+Guid.NewGuid()+".json");
  using(var image=new Bitmap(900,600)){
   using(var g=Graphics.FromImage(image)){g.FillRectangle(Brushes.Red,0,0,300,600);g.FillRectangle(Brushes.Green,300,0,300,600);g.FillRectangle(Brushes.Blue,600,0,300,600);}
   Check(CropState.Center(image.Size)==new RectangleF(150,0,600,600),"landscape default centered square");
   Check(CropState.Center(new Size(400,800))==new RectangleF(0,200,400,400),"portrait default centered square");
   using(var dialog=new CropEditor(image,CropState.Center(image.Size))){
    var canvas=(CropCanvas)Field(dialog,"canvas");
    var zoom=(TrackBar)Field(dialog,"zoom");zoom.Value=200;
    Check(canvas.Selection.Width==300,"zoom reduces crop to selected square");
    // Drag from the centre of the fitted image to the blue side.
    var bounds=(RectangleF)Call(canvas,"ImageBounds");var cx=(int)(bounds.X+bounds.Width/2);
    var cy=(int)(bounds.Y+bounds.Height/2);var dx=(int)Math.Ceiling(bounds.Width/3);
    Call(canvas,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,cx,cy,0));
    Call(canvas,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,0,cx+dx,cy,0));
    Call(canvas,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,cx+dx,cy,0));
    Check(Math.Abs(canvas.Selection.X-600)<2 && canvas.Selection.Right<=900,"drag positions crop against image edge");
    ShowOffScreen(dialog,"dist/test-data/crop-preview.png");
    using(var editor=new Editor()){
     Check(!((Button)Field(editor,"cropButton")).Enabled,"crop button disabled without photo");
     Call(editor,"SetImage",image);
     Check(((Button)Field(editor,"cropButton")).Enabled,"crop button enabled for uploaded photo");
     Call(editor,"ApplyCrop",dialog.Selection);
     var cover=(Image)Field(editor,"preview");
     Check(cover.Width==cover.Height && ((Bitmap)cover).GetPixel(cover.Width/2,cover.Height/2).B>200,"preview displays selected blue section");
     ((TextBox)Field(editor,"input")).Text="Test crop";
     ShowOffScreen(editor,"dist/test-data/editor-crop-preview.png");
     Call(editor,"Commit");
     var saved=Film.Load();
     Check(saved.title=="Test crop" && saved.original!=null && saved.crop!=null,"save persisting title, original and crop geometry");
     using(var actual=Decode(saved.src)){Check(actual.Width==actual.Height && actual.GetPixel(actual.Width/2,actual.Height/2).B>200,"saved cover is cropped and square");}
     using(var storedOriginal=Decode(saved.original)){Check(storedOriginal.Width==900 && storedOriginal.Height==600 && storedOriginal.GetPixel(10,300).R>200,"original still contains area outside crop");}
     using(var reopened=new Editor()){
      var savedFrame=(RectangleF)Field(reopened,"crop");
      Check(Math.Abs(savedFrame.X-600)<2 && Math.Abs(savedFrame.Width-300)<2,"reopened editor restores manual crop");
      var full=(Image)Field(reopened,"source");
      Check(full.Width==900 && full.Height==600,"reopened editor can reframe unclipped original");
      Call(reopened,"ApplyCrop",new RectangleF(0,0,300,300));
      var newCover=(Bitmap)Field(reopened,"preview");
      Check(newCover.GetPixel(newCover.Width/2,newCover.Height/2).R>200,"re-cropping can recover original left side");
     }
    }
   }
  }
  Console.WriteLine("PASS new crop workflow");
 }
}
