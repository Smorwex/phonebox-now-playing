using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Text;
public class Film {
 public string title {get;set;}
 public string src {get;set;}
 public bool enabled {get;set;}
 public string original {get;set;}
 public CropState crop {get;set;}
 public static string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PhoneBox-Stremio","film.json");
 public static Film Load(){
  try{
   using(var file=new FileStream(FileName,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
   using(var reader=new StreamReader(file,Encoding.UTF8)){
    return new JavaScriptSerializer().Deserialize<Film>(reader.ReadToEnd())??new Film{enabled=true};
   }
  }catch(FileNotFoundException){return new Film{enabled=true};}
   catch(DirectoryNotFoundException){return new Film{enabled=true};}
 }
 public void Save(){
  Directory.CreateDirectory(Path.GetDirectoryName(FileName));
  string temp=FileName+"."+Guid.NewGuid().ToString("N")+".tmp";
  File.WriteAllText(temp,new JavaScriptSerializer().Serialize(this),new UTF8Encoding(false));
  if(File.Exists(FileName))File.Replace(temp,FileName,null);else File.Move(temp,FileName);
 }
 public static string Encode(Image img){return Encode(img,new RectangleF(0,0,img.Width,img.Height));}
 public static string Encode(Image img,RectangleF crop){return EncodeRegion(img,crop,360,144,36,44400);}
 public static string EncodeOriginal(Image img){
  return EncodeRegion(img,new RectangleF(0,0,img.Width,img.Height),1440,360,180,450000);
 }
 static string EncodeRegion(Image img,RectangleF crop,int max,int min,int step,int byteLimit){
  for(int size=max;size>=min;size-=step){
   double scale=Math.Min(1.0,size/(double)Math.Max(crop.Width,crop.Height));
   using(var b=new Bitmap(Math.Max(1,(int)Math.Round(crop.Width*scale)),Math.Max(1,(int)Math.Round(crop.Height*scale))))
   using(var g=Graphics.FromImage(b))
   using(var ms=new MemoryStream()){
    g.Clear(Color.FromArgb(22,21,30));g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
    g.DrawImage(img,new RectangleF(0,0,b.Width,b.Height),crop,GraphicsUnit.Pixel);
    b.Save(ms,ImageFormat.Jpeg);
    if(ms.Length<byteLimit)return "data:image/jpeg;base64,"+Convert.ToBase64String(ms.ToArray());
   }
  }
  throw new Exception("Choose a smaller image.");
 }
}
public class CropState {
 public double centerX {get;set;}
 public double centerY {get;set;}
 public double size {get;set;}
 internal static RectangleF Center(Size image){return Limit(image,image.Width/2f,image.Height/2f,Math.Min(image.Width,image.Height));}
 internal static RectangleF Limit(Size image,float x,float y,float side){
  side=Math.Max(1,Math.Min(side,Math.Min(image.Width,image.Height)));
  return new RectangleF(Math.Max(0,Math.Min(x-side/2,image.Width-side)),Math.Max(0,Math.Min(y-side/2,image.Height-side)),side,side);
 }
 internal static CropState From(RectangleF frame,Size image){
  return new CropState{centerX=(frame.X+frame.Width/2)/image.Width,centerY=(frame.Y+frame.Height/2)/image.Height,size=frame.Width/Math.Min(image.Width,image.Height)};
 }
 internal RectangleF Restore(Size image){
  if(!(size>0 && size<=1 && centerX>=0 && centerX<=1 && centerY>=0 && centerY<=1))return Center(image);
  return Limit(image,(float)(centerX*image.Width),(float)(centerY*image.Height),(float)(size*Math.Min(image.Width,image.Height)));
 }
}
class Editor:Form {
 TextBox input=new TextBox();
 Panel cover=new Panel();
 Image preview;
 Image source;
 RectangleF crop;
 string original="";
 Button cropButton;
 CheckBox enabled=new CheckBox();
 Label msg=new Label();
 string jpg="";
 Color violet=Color.FromArgb(129,82,232),muted=Color.FromArgb(185,184,207);
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 [STAThread] public static void Main(string[] args){
  if(args.Length==1 && args[0]=="--watch"){Player.Main(new string[0]);return;}
  if(args.Length>0){Player.Main(args);return;}
  SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  Application.Run(new Editor());
 }
 void Add(Control c,int x,int y,int w,int h){c.SetBounds(x,y,w,h);Controls.Add(c);}
 void TextAt(string s,int x,int y,int w,int size,Color color){
  Label l=new Label{Text=s,AutoSize=false,ForeColor=color,Font=new Font("Segoe UI",size,FontStyle.Bold,GraphicsUnit.Pixel)};
  Add(l,x,y,w,size+13);
 }
 Button Btn(string s,int x,int y,int w,EventHandler action,bool primary){
  Button b=new Button{Text=s,BackColor=primary?violet:Color.FromArgb(47,45,65),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
  b.FlatAppearance.BorderSize=0;b.Click+=action;Add(b,x,y,w,38);return b;
 }
 public Editor(){
  Font=new Font("Segoe UI",14,GraphicsUnit.Pixel);Text="Stremio  ·  PhoneBox";
  BackColor=Color.FromArgb(21,20,30);ForeColor=Color.White;StartPosition=FormStartPosition.CenterScreen;
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;MinimizeBox=false;ClientSize=new Size(504,300);
  ShowInTaskbar=false;
  TextAt("STREMIO",22,17,100,14,Color.FromArgb(183,153,255));TextAt("Title and cover",22,40,430,23,Color.White);
  cover.BackColor=Color.FromArgb(36,33,51);
  Add(cover,22,83,125,125);
  cover.Paint+=PaintCover;
  cover.Resize+=(s,e)=>cover.Invalidate();
  cover.Click+=(s,e)=>EditCrop();
  cover.Cursor=Cursors.Hand;
  cropButton=Btn("Crop",22,211,125,(s,e)=>EditCrop(),false);
  cropButton.Height=25;cropButton.Enabled=false;
  input.BackColor=Color.FromArgb(43,41,57);input.ForeColor=Color.White;input.BorderStyle=BorderStyle.FixedSingle;input.MaxLength=150;input.Font=new Font("Segoe UI",18,GraphicsUnit.Pixel);
  TextAt("Movie or episode title",165,78,317,13,muted);
  input.AccessibleName="Movie or episode title";
  Add(input,165,102,317,33);input.TextChanged+=(s,e)=>msg.Text="";
  Btn("Paste image  Ctrl+V",165,143,178,(s,e)=>PasteImage(true),false);
  Btn("Choose file",352,143,130,(s,e)=>Choose(),false);
  enabled.Text="Use custom details in Stremio";enabled.Checked=true;enabled.ForeColor=muted;Add(enabled,165,184,314,31);
  msg.ForeColor=muted;msg.Text="Enter the title and paste an image.";Add(msg,22,238,320,52);
  AcceptButton=Btn("Save",350,237,132,(s,e)=>Commit(),true);
  try{
   var f=Film.Load();input.Text=f.title??"";enabled.Checked=f.enabled;
   if(!string.IsNullOrEmpty(f.src)){
    SetPic(f.src);
    try{
     original=String.IsNullOrEmpty(f.original)?f.src:f.original;
     source=Decode(original);
     crop=f.crop==null?CoverCrop(source.Size):f.crop.Restore(source.Size);
    }catch{
     original=f.src;source=new Bitmap(preview);crop=CoverCrop(source.Size);
    }
    cropButton.Enabled=true;msg.Text="Loaded the last saved details.";
   }
  }catch{msg.Text="Could not load saved details.";}
  Shown+=(s,e)=>{input.Focus();input.SelectAll();};
  if(DeviceDpi>96) Scale(new SizeF(DeviceDpi/96f,DeviceDpi/96f));
 }
 static RectangleF CoverCrop(Size size){
  return CropState.Center(size);
 }
 void PaintCover(object sender,PaintEventArgs e){
  if(preview==null){
   TextRenderer.DrawText(e.Graphics,"Ctrl + V",Font,cover.ClientRectangle,muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
   return;
  }
  e.Graphics.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
  e.Graphics.DrawImage(preview,cover.ClientRectangle,CoverCrop(preview.Size),GraphicsUnit.Pixel);
 }
 protected override void Dispose(bool disposing){
  if(disposing && preview!=null){preview.Dispose();preview=null;}
  if(disposing && source!=null){source.Dispose();source=null;}
  base.Dispose(disposing);
 }
 static Bitmap Decode(string url){
  using(var ms=new MemoryStream(Convert.FromBase64String(url.Substring(url.IndexOf(',')+1))))
  using(var image=Image.FromStream(ms))return new Bitmap(image);
 }
 void SetPic(string url){
  var image=Decode(url);
  var old=preview;
  preview=image;
  if(old!=null)old.Dispose();
  cover.Invalidate();
  jpg=url;msg.Text="Cover ready. Click Save.";
 }
 void SetImage(Image image){
  Bitmap replacement=new Bitmap(image);
  try{
   var frame=CoverCrop(replacement.Size);
   string backup=Film.EncodeOriginal(replacement);
   string cropped=Film.Encode(replacement,frame);
   SetPic(cropped);
   if(source!=null)source.Dispose();
   source=replacement;replacement=null;
   crop=frame;original=backup;cropButton.Enabled=true;
   msg.Text="Cover ready. You can crop it.";
  }finally{if(replacement!=null)replacement.Dispose();}
 }
 void EditCrop(){
  if(source==null)return;
  using(var editor=new CropEditor(source,crop)){
   if(editor.ShowDialog(this)!=DialogResult.OK)return;
   try{
    ApplyCrop(editor.Selection);
   }catch(Exception e){msg.Text=e.Message;}
  }
 }
 void ApplyCrop(RectangleF frame){
  SetPic(Film.Encode(source,frame));crop=frame;
  msg.Text="Crop ready. Click Save.";
 }
 void ReadImage(string file){using(var img=Image.FromFile(file))SetImage(img);}
 void Choose(){
  using(var d=new OpenFileDialog{Filter="Grafika|*.jpg;*.jpeg;*.png;*.bmp;*.gif"}){
   if(d.ShowDialog()!=DialogResult.OK)return;
   try{ReadImage(d.FileName);}catch{msg.Text="Could not open the image.";}
  }
 }
 bool PasteImage(bool fromButton){
  try{
   if(Clipboard.ContainsImage()){using(var img=Clipboard.GetImage()){if(img!=null){SetImage(img);return true;}}}
   if(Clipboard.ContainsFileDropList()){var list=Clipboard.GetFileDropList();if(list.Count!=0){ReadImage(list[0]);return true;}}
   if(fromButton)msg.Text="Copy an image or a PNG/JPG file.";
  }catch{msg.Text="Could not paste. Try choosing a file.";return true;}
  return false;
 }
 protected override bool ProcessCmdKey(ref Message m,Keys keys){
  if(keys==(Keys.Control|Keys.V)&&PasteImage(false))return true;
  if(keys==(Keys.Control|Keys.S)){Commit();return true;}
  if(keys==Keys.Escape){Close();return true;}
  return base.ProcessCmdKey(ref m,keys);
 }
 protected override CreateParams CreateParams {
  get {
   const int toolWindow = 0x00000080;
   const int appWindow = 0x00040000;
   var parameters = base.CreateParams;
   parameters.ExStyle = (parameters.ExStyle | toolWindow) & ~appWindow;
   return parameters;
  }
 }
 void Commit(){
  var title = input.Text.Trim();
  if(enabled.Checked && (title.Length == 0 || jpg.Length == 0)){
   msg.Text="Enter a title and paste an image.";
   return;
  }
  try{
   new Film{title=title,src=jpg,enabled=enabled.Checked,original=original,crop=source==null?null:CropState.From(crop,source.Size)}.Save();
  }catch(Exception e){
   msg.Text=e.Message;
   return;
  }
  Close();
 }
}

sealed class CropEditor:Form {
 readonly CropCanvas canvas;
 readonly TrackBar zoom;
 readonly Label zoomValue;
 readonly Color violet=Color.FromArgb(129,82,232),muted=Color.FromArgb(185,184,207);
 internal RectangleF Selection {get{return canvas.Selection;}}

 internal CropEditor(Image source,RectangleF selection){
  Text="Stremio  ·  Crop";
  Font=new Font("Segoe UI",14,GraphicsUnit.Pixel);
  BackColor=Color.FromArgb(21,20,30);ForeColor=Color.White;
  FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;ShowInTaskbar=false;
  StartPosition=FormStartPosition.CenterParent;ClientSize=new Size(620,528);
  Add(new Label{Text="Crop cover",Font=new Font("Segoe UI",23,FontStyle.Bold,GraphicsUnit.Pixel),ForeColor=Color.White},18,14,584,31);
  Add(new Label{Text="Drag the frame and resize it with the slider or mouse wheel.",ForeColor=muted},18,46,584,25);
  canvas=new CropCanvas(source,selection,violet);
  Add(canvas,18,72,584,350);
  Add(new Label{Text="Zoom",ForeColor=muted},18,437,104,24);
  zoom=new TrackBar{Minimum=100,Maximum=500,TickStyle=TickStyle.None,SmallChange=10,LargeChange=25,BackColor=BackColor,AccessibleName="Zoom kadru"};
  zoom.Value=Math.Max(zoom.Minimum,Math.Min(zoom.Maximum,(int)Math.Round(100*Math.Min(source.Width,source.Height)/selection.Width)));
  Add(zoom,120,429,407,39);
  zoomValue=new Label{Text=zoom.Value+"%",TextAlign=ContentAlignment.MiddleRight,ForeColor=Color.White};
  Add(zoomValue,537,432,65,28);
  zoom.ValueChanged+=(s,e)=>{canvas.Zoom(zoom.Value/100f);zoomValue.Text=zoom.Value+"%";};
  canvas.MouseWheel+=(s,e)=>zoom.Value=Math.Max(zoom.Minimum,Math.Min(zoom.Maximum,zoom.Value+20*Math.Sign(e.Delta)));
  Button reset=ButtonAt("Center",18,478,130,false);
  reset.Click+=(s,e)=>{canvas.ResetFrame();zoom.Value=100;};
  var cancel=ButtonAt("Cancel",348,478,110,false);cancel.DialogResult=DialogResult.Cancel;
  var apply=ButtonAt("Apply",468,478,134,true);apply.DialogResult=DialogResult.OK;
  CancelButton=cancel;AcceptButton=apply;
  Shown+=(s,e)=>canvas.Focus();
  if(DeviceDpi>96)Scale(new SizeF(DeviceDpi/96f,DeviceDpi/96f));
 }
 void Add(Control control,int x,int y,int w,int h){control.SetBounds(x,y,w,h);Controls.Add(control);}
 Button ButtonAt(string text,int x,int y,int w,bool primary){
  var button=new Button{Text=text,BackColor=primary?violet:Color.FromArgb(47,45,65),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
  button.FlatAppearance.BorderSize=0;Add(button,x,y,w,37);return button;
 }
}

sealed class CropCanvas:Control {
 readonly Image source;
 readonly Color accent;
 RectangleF selection;
 Point last;
 bool dragging;
 internal RectangleF Selection {get{return selection;}}

 internal CropCanvas(Image image,RectangleF frame,Color accent){
  source=image;selection=frame;this.accent=accent;
  BackColor=Color.FromArgb(35,32,49);Cursor=Cursors.SizeAll;TabStop=true;
  AccessibleName="Image preview and movable square crop";
  SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
 }
 RectangleF ImageBounds(){
  float scale=Math.Min(Math.Max(1,ClientSize.Width-16)/(float)source.Width,Math.Max(1,ClientSize.Height-16)/(float)source.Height);
  float w=source.Width*scale,h=source.Height*scale;
  return new RectangleF((ClientSize.Width-w)/2,(ClientSize.Height-h)/2,w,h);
 }
 RectangleF FrameBounds(RectangleF image){
  float scale=image.Width/source.Width;
  return new RectangleF(image.X+selection.X*scale,image.Y+selection.Y*scale,selection.Width*scale,selection.Height*scale);
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);
  var graphics=e.Graphics;
  graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
  var image=ImageBounds();var frame=FrameBounds(image);
  graphics.DrawImage(source,image);
  using(var outside=new Region(image))
  using(var dim=new SolidBrush(Color.FromArgb(152,14,12,22))){outside.Exclude(frame);graphics.FillRegion(dim,outside);}
  using(var pen=new Pen(Color.FromArgb(130,255,255,255),1)){
   for(int i=1;i<=2;i++){
    float x=frame.X+frame.Width*i/3,y=frame.Y+frame.Height*i/3;
    graphics.DrawLine(pen,x,frame.Top,x,frame.Bottom);
    graphics.DrawLine(pen,frame.Left,y,frame.Right,y);
   }
  }
  using(var pen=new Pen(accent,2))graphics.DrawRectangle(pen,frame.X,frame.Y,frame.Width,frame.Height);
 }
 internal void Zoom(float value){
  float side=Math.Min(source.Width,source.Height)/Math.Max(1,value);
  MoveCenter(selection.X+selection.Width/2,selection.Y+selection.Height/2,side);
 }
 internal void ResetFrame(){selection=CropState.Center(source.Size);Invalidate();}
 void MoveCenter(float x,float y,float side){selection=CropState.Limit(source.Size,x,y,side);Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){
  base.OnMouseDown(e);
  if(e.Button!=MouseButtons.Left)return;
  var image=ImageBounds();if(!image.Contains(e.Location))return;
  Focus();
  if(!FrameBounds(image).Contains(e.Location)){
   float scale=image.Width/source.Width;
   MoveCenter((e.X-image.X)/scale,(e.Y-image.Y)/scale,selection.Width);
  }
  last=e.Location;dragging=true;Capture=true;
 }
 protected override void OnMouseMove(MouseEventArgs e){
  base.OnMouseMove(e);
  if(!dragging)return;
  float scale=ImageBounds().Width/source.Width;
  MoveCenter(selection.X+selection.Width/2+(e.X-last.X)/scale,selection.Y+selection.Height/2+(e.Y-last.Y)/scale,selection.Width);
  last=e.Location;
 }
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button==MouseButtons.Left){dragging=false;Capture=false;}}
 protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture)dragging=false;}
 protected override bool IsInputKey(Keys keyData){
  Keys key=keyData&Keys.KeyCode;
  return key==Keys.Left||key==Keys.Right||key==Keys.Up||key==Keys.Down||base.IsInputKey(keyData);
 }
 protected override void OnKeyDown(KeyEventArgs e){
  base.OnKeyDown(e);
  float distance=Math.Max(1,selection.Width/(e.Shift?5:30));
  float x=selection.X+selection.Width/2,y=selection.Y+selection.Height/2;
  switch(e.KeyCode){
   case Keys.Left:x-=distance;break;
   case Keys.Right:x+=distance;break;
   case Keys.Up:y-=distance;break;
   case Keys.Down:y+=distance;break;
   default:return;
  }
  MoveCenter(x,y,selection.Width);e.Handled=true;
 }
}
