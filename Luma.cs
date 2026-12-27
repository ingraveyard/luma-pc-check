using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Reflection;
using System.Diagnostics;
using System.Runtime.InteropServices;
[assembly:AssemblyVersion("1.2.0.0")]
[assembly:AssemblyProduct("Luma PC Check 1.2.0 Beta")]
class Luma : Form {
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("winmm.dll")] static extern uint waveOutGetNumDevs();
 string[] names={"Экран","Клавиатура","Батарея","Стереозвук","Камера","Микрофон","О системе","Драйверы"};
 string[] hints={"Заливки, градиент и сетка","Подсветка нажатых клавиш","Заряд и питание","Левый и правый каналы","Локальный предпросмотр","Индикатор уровня","CPU, GPU, память и диски"};
 string[] states={"Не проверено","В норме","Проблема","Нет / недоступно"};
 string[] codes={"untested","ok","issue","unavailable"};
 string[] ids={"display","keyboard","battery","stereo","camera","microphone"};
 int[] results=new int[6];
 int page=-1,pattern=-1;
 Rectangle saved;
 HashSet<Keys> seen=new HashSet<Keys>(), held=new HashSet<Keys>();
 string last="—",note="";
 Dictionary<string,string> specs=new Dictionary<string,string>();
 List<KeyValuePair<Rectangle,Action>> buttons=new List<KeyValuePair<Rectangle,Action>>();
 string purple="#B8A0FF", muted="#ADA8BE";
 readonly Bitmap mascot;
 protected override void Dispose(bool disposing){
  if(disposing && mascot!=null)mascot.Dispose();
  base.Dispose(disposing);
 }
 Luma(){
  using(var file=Assembly.GetExecutingAssembly().GetManifestResourceStream("mascot.png"))
  using(var image=Image.FromStream(file))mascot=new Bitmap(image);
  Text="Luma PC Check   /   1.2.0 Beta"; ClientSize=new Size(880,580);
  StartPosition=FormStartPosition.CenterScreen; FormBorderStyle=FormBorderStyle.FixedSingle;
  MaximizeBox=false; ShowIcon=false; DoubleBuffered=true; BackColor=Color.FromArgb(21,20,28);
  Deactivate+=delegate{if(pattern>=0)Full(false);held.Clear();Invalidate();};
 }
 [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In,Out] byte[] info);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool EnumDisplayDevices(string name,uint index,[In,Out]byte[] device,uint flags);
 static string Safe(Func<string> get){
  try{string s=get();if(!string.IsNullOrWhiteSpace(s))return s.Trim();}catch{}
  return "—";
 }
 static string GiB(ulong bytes){return Math.Round(bytes/1073741824.0,1)+" GiB";}
 void Scan(){
  specs["CPU"]=Safe(()=>Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0","ProcessorNameString",null) as string);
  specs["GPU"]=Safe(delegate{
   // DISPLAY_DEVICEW: cb, DeviceName[32], DeviceString[128], StateFlags...
   var names=new List<string>();
   byte[] d=new byte[840];
   for(uint i=0;i<64;i++){
    BitConverter.GetBytes(d.Length).CopyTo(d,0);
    if(!EnumDisplayDevices(null,i,d,0))break;
    string name=System.Text.Encoding.Unicode.GetString(d,68,256).Split('\0')[0];
    if(!names.Contains(name))names.Add(name);
   }
   return string.Join(" / ",names);
  });
  specs["RAM"]=Safe(delegate{
   byte[] info=new byte[64];info[0]=64;
   return GlobalMemoryStatusEx(info)?GiB(BitConverter.ToUInt64(info,8)):null;
  });
  specs["Volumes"]=Safe(delegate{
   var sizes=new List<string>();
   foreach(var drive in DriveInfo.GetDrives())try{
    if(drive.DriveType==DriveType.Fixed&&drive.IsReady)sizes.Add(GiB((ulong)drive.TotalSize));
   }catch{}
   return string.Join(" / ",sizes);
  });
  specs["Battery"]=Battery();
 }
 static string Battery(){
  var p=SystemInformation.PowerStatus;
  var c=p.BatteryChargeStatus;
  if(c==BatteryChargeStatus.Unknown)return "Нет данных";
  if((c&BatteryChargeStatus.NoSystemBattery)!=0)return "Батарея не обнаружена";
  float b=p.BatteryLifePercent;
  return (b>=0&&b<=1?Math.Round(b*100)+" %":"—")+"    /    "+(p.PowerLineStatus==PowerLineStatus.Online?"От сети":p.PowerLineStatus==PowerLineStatus.Offline?"Автономно":"Питание неизвестно");
 }
 Dictionary<string,string> ManualResults(){
  var checks=new Dictionary<string,string>();
  for(int i=0;i<6;i++)checks[ids[i]]=codes[results[i]];
  return checks;
 }
 void Export(string path){
  Scan();DiagnosticsReport.Write(path,DiagnosticsReport.Collect(new Dictionary<string,string>(specs),ManualResults()));
 }
 bool exporting;
 void Save(){
  if(exporting)return;
  using(var d=new SaveFileDialog{Filter="HTML / печать в PDF (*.html)|*.html|JSON (*.json)|*.json",DefaultExt="html",FileName="Luma-report",RestoreDirectory=true,AddExtension=true}){
   if(d.ShowDialog(this)!=DialogResult.OK)return;
   string path=d.FileName;
   if(!string.Equals(Path.GetExtension(path),".html",StringComparison.OrdinalIgnoreCase)&&!string.Equals(Path.GetExtension(path),".json",StringComparison.OrdinalIgnoreCase)){
    note="Выберите расширение .html или .json";Invalidate();return;
   }
   Scan();var hardware=new Dictionary<string,string>(specs);var manual=ManualResults();
   exporting=true;note="Сбор отчёта, подождите…";Invalidate();
   System.Threading.Tasks.Task.Factory.StartNew(delegate{
    string status;
    try{
     DiagnosticsReport.Write(path,DiagnosticsReport.Collect(hardware,manual));
     status=Path.GetExtension(path).Equals(".html",StringComparison.OrdinalIgnoreCase)?"Отчёт сохранён. HTML → браузер → Ctrl+P для PDF.":"JSON сохранён.";
    }catch{status="Ошибка сохранения отчёта";}
    try{BeginInvoke((Action)delegate{exporting=false;note=status;Invalidate();});}catch(InvalidOperationException){}
   });
  }
 }
 static byte[] Tone(int side){
  using(var m=new MemoryStream())using(var w=new BinaryWriter(m)){
   w.Write("RIFF".ToCharArray());w.Write(36+48000);w.Write("WAVEfmt ".ToCharArray());
   w.Write(16);w.Write((short)1);w.Write((short)2);w.Write(24000);w.Write(96000);
   w.Write((short)4);w.Write((short)16);w.Write("data".ToCharArray());w.Write(48000);
   for(int i=0;i<12000;i++){
    short v=(short)(900*Math.Sin(i*Math.PI*880/24000)*Math.Min(1,Math.Min(i,11999-i)/600.0));
    w.Write((short)(side==0?v:0));w.Write((short)(side==1?v:0));
   }
   return m.ToArray();
  }
 }
 void Play(int side){
  try{
   if(waveOutGetNumDevs()==0)throw new Exception();
   using(var s=new System.Media.SoundPlayer(new MemoryStream(Tone(side))))s.PlaySync();
   note=side==0?"L  •  Слева":"R  •  Справа";
  }catch{note="Вывод звука недоступен";}
 }
 void Media(){
  try{
   string file=Path.Combine(Path.GetTempPath(),"Luma-"+Guid.NewGuid().ToString("N")+".html");
   using(var f=new FileStream(file,FileMode.CreateNew))
   using(var r=Assembly.GetExecutingAssembly().GetManifestResourceStream("media.html"))r.CopyTo(f);
   Process.Start(new ProcessStartInfo(file){UseShellExecute=true});
   note="После проверки закройте вкладку";
  }catch{note="Не удалось открыть страницу";}
 }
 Graphics g;
 Color C(string s){return ColorTranslator.FromHtml(s);}
 void T(string t,int x,int y,int size=15,string color="#F6F4FF",bool bold=false,int width=780,int height=36){
  using(var font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var brush=new SolidBrush(C(color)))
  using(var fmt=new StringFormat{Trimming=StringTrimming.EllipsisCharacter})
   g.DrawString(t,font,brush,new RectangleF(x,y,width,height),fmt);
 }
 void Box(Rectangle r,string a,string b){
  using(var p=new GraphicsPath()){
   int d=20;
   p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);
   p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();
   using(var brush=new LinearGradientBrush(r,C(a),C(b),25))g.FillPath(brush,p);
   using(var pen=new Pen(Color.FromArgb(36,235,215,255)))g.DrawPath(pen,p);
  }
 }

 void Links(){Links(null);}
 void Links(string capture){
  using(var dialog=new Form())
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("profile.png"))
  using(var image=Image.FromStream(stream)){
   dialog.Text="Ссылки Luma";
   dialog.StartPosition=FormStartPosition.CenterParent;
   dialog.FormBorderStyle=FormBorderStyle.FixedDialog;
   dialog.MaximizeBox=false;
   dialog.ClientSize=new Size(360,370);
   dialog.BackColor=Color.FromArgb(33,22,56);
   dialog.ForeColor=Color.White;
   dialog.Controls.Add(new PictureBox{Image=image,Bounds=new Rectangle(77,12,205,205)});
   dialog.Controls.Add(new Label{Text="TikTok",TextAlign=ContentAlignment.MiddleCenter,Bounds=new Rectangle(0,220,360,32)});
   int y=256;
   foreach(string address in new[]{"https://github.com/ingraveyard","https://boosty.to/ingraveyard"}){
    string url=address;
    var button=new Button{Text=url.Substring(8),Bounds=new Rectangle(30,y,300,44),BackColor=Color.FromArgb(99,55,176),FlatStyle=FlatStyle.Flat};
    button.Click+=delegate{
     try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
     catch(Exception){MessageBox.Show(dialog,url,"Откройте в браузере");}
    };
    dialog.Controls.Add(button);
    y+=52;
   }
   dialog.KeyPreview=true;
   dialog.KeyDown+=(sender,e)=>{if(e.KeyCode==Keys.Escape)dialog.Close();};
   if(capture!=null){
    dialog.ShowInTaskbar=false;dialog.StartPosition=FormStartPosition.Manual;dialog.Location=new Point(-10000,-10000);dialog.Show();Application.DoEvents();

    using(var bitmap=new Bitmap(dialog.Width,dialog.Height)){
     dialog.DrawToBitmap(bitmap,new Rectangle(Point.Empty,dialog.Size));bitmap.Save(capture,System.Drawing.Imaging.ImageFormat.Png);
    }
   }else dialog.ShowDialog(this);
  }
 }
 void Btn(string label,int x,int y,int w,Action action,bool active=false,int h=46){
  var r=new Rectangle(x,y,w,h);
  buttons.Add(new KeyValuePair<Rectangle,Action>(r,action));
  Box(r,active?"#8257E4":"#38324D",active?"#5934AB":"#282439");
  T(label,x+14,y+(h-23)/2,15,"#FFFFFF",true,w-18);
 }
 void Go(int i){
  page=i;note="";held.Clear();seen.Clear();last="—";
  if(i==6)Scan();if(i==7){help=false;drivers=Drivers.Scan();groupIndex=offset=0;}Invalidate();
 }
 void Full(bool on){
  if(on){saved=Bounds;var s=Screen.FromControl(this);FormBorderStyle=FormBorderStyle.None;Bounds=s.Bounds;TopMost=Visible;pattern=0;if(Visible)Cursor.Hide();}
  else{TopMost=false;pattern=-1;FormBorderStyle=FormBorderStyle.FixedSingle;Bounds=saved;if(Visible)Cursor.Show();}
  Invalidate();
 }
 void Display(){
  if(pattern<5)g.Clear(new[]{Color.White,Color.Black,Color.Red,Color.Lime,Color.Blue}[pattern]);
  else if(pattern==5){using(var b=new LinearGradientBrush(ClientRectangle,Color.Black,Color.White,0f))g.FillRectangle(b,ClientRectangle);}
  else{g.Clear(Color.Black);for(int x=0;x<Width;x+=40)g.DrawLine(Pens.White,x,0,x,Height);
   for(int y=0;y<Height;y+=40)g.DrawLine(Pens.White,0,y,Width,y);}
 }
 protected override void OnMouseDown(MouseEventArgs e){
  if(pattern>=0){if(e.Button==MouseButtons.Right)Full(false);else pattern=(pattern+1)%7;}
  else foreach(var b in buttons)if(b.Key.Contains(e.Location)){b.Value();break;}
  Invalidate();
 }
 protected override bool ProcessCmdKey(ref Message m,Keys data){
  Keys k=data&Keys.KeyCode;
  if(data==(Keys.Alt|Keys.F4))return base.ProcessCmdKey(ref m,data);
  if(pattern>=0){if(k==Keys.Escape)Full(false);else pattern=(pattern+(k==Keys.Left?6:1))%7;}
  else if(page==1){seen.Add(k);held.Add(k);last=k.ToString();}
  else if(k==Keys.Escape)Go(-1);else return base.ProcessCmdKey(ref m,data);
  Invalidate();return true;
 }
 protected override void OnKeyUp(KeyEventArgs e){held.Remove(e.KeyCode);Invalidate();}
 Drivers.Report drivers;
 int groupIndex,offset;
 bool demo,help;
 void Visit(int dest){
  try{
   if(!System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable()){note="Нет сети";return;}
   Process.Start(new ProcessStartInfo(Drivers.Links[dest]){UseShellExecute=true});
  }catch{note="Не удалось открыть браузер";}
 }
 void HelpPanel(Drivers.Entry d){
  int dest=Drivers.Destination(Drivers.Maker,d.hardwareId,d.provider);
  bool online=false;
  try{online=System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable();}catch{}
  T(d.name,36,155,19,purple,true,800,54);
  T("Модель ПК     "+Drivers.Maker+"   "+Drivers.Model,36,211);
  T("Hardware ID     "+(d.hardwareId==""?"Недоступен":d.hardwareId),36,255,15,muted,false,800,54);
  T(Drivers.Hint(dest,d.problem,online),36,315,16,purple);
  T("Откроется официальный сайт. Выберите модель вручную. ID не передаётся.",36,356);
  if(dest!=9)Btn(Drivers.Brands[dest]+"   ↗",36,407,190,delegate{Visit(dest);},true);
  Btn("Windows Update   ↗",246,407,215,delegate{Visit(9);},dest==9);
  Btn("←   К устройству",630,407,210,delegate{help=false;note="";});
  T(note,36,485,16,purple);
 }
 void DriverPanel(){
  var items=drivers.devices.FindAll(d=>d.category==Drivers.Groups[groupIndex]);
  if(help&&items.Count>0){HelpPanel(items[offset]);return;}
  for(int i=0;i<8;i++){
   int j=i;
   int count=drivers.devices.FindAll(d=>d.category==Drivers.Groups[j]).Count;
   bool issue=drivers.devices.Exists(d=>d.category==Drivers.Groups[j]&&(d.problem>0||d.basicDriver));
   Btn(Drivers.Groups[j]+"   "+count+(issue?" !":""),36+i%4*205,149+i/4*48,194,delegate{groupIndex=j;offset=0;},i==groupIndex,40);
  }
  if(items.Count==0)T(drivers.complete?"Не обнаружено в этой группе. Проверьте также «Прочие ошибки».":"Список недоступен или неполон.",36,292,17,purple);
  else{
   var d=items[offset];
   T(d.name,36,255,19,"#FFFFFF",true,800,54);
   T("Поставщик     "+d.provider,36,314,16);
   T("Версия            "+d.version,36,345,16);
   T("Состояние      "+d.status,36,376,16,d.problem>0?"#FFADA8":purple,true);
   Btn("←   Назад",36,426,152,delegate{offset=(offset+items.Count-1)%items.Count;});
   T((offset+1)+"   /   "+items.Count,215,439,16,purple);
   Btn("Далее   →",345,426,153,delegate{offset=(offset+1)%items.Count;});
  }
  if(items.Count>0)Btn("Где найти?",510,426,166,delegate{help=true;note="";},true);
  Btn("Обновить",691,426,152,delegate{drivers=Drivers.Scan();offset=0;});
  T(demo?"Демонстрационные данные":drivers.complete?"Только чтение   /   Актуальность версий не проверяется":"Получены неполные данные",36,496,15,purple);
  T("!   Ошибка или базовый видеодрайвер. Код 28 — нет драйвера. Ноль — не обнаружено.",36,527,15,muted);
 }
 protected override void OnPaint(PaintEventArgs e){
  g=e.Graphics;buttons.Clear();if(pattern>=0){Display();return;}
  g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var b=new LinearGradientBrush(ClientRectangle,C("#131318"),C("#281F3E"),215f))g.FillRectangle(b,ClientRectangle);
  Box(new Rectangle(36,26,44,44),"#BB95FF","#6733E1");T("L",49,29,25,"#FFFFFF",true);
  T("Luma PC Check",93,30,24,"#FFFFFF",true);T("1.2.0   BETA",287,40,12,purple,true);
  if(page<0){
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.DrawImage(mascot,748,83,96,96);
   int done=Array.FindAll(results,x=>x!=0).Length;
   T("ОФЛАЙН     /     "+done+" ИЗ 6 ОТМЕЧЕНО",615,39,13,purple,true);
   T("Проверка устройства",34,98,30,"#FFFFFF",true,600,50);
   T("Выберите тест и отметьте результат вручную.",36,148,16,muted);
   for(int i=0;i<6;i++){
    int j=i,x=36+i%3*274,y=197+i/3*130;
    Btn("",x,y,260,delegate{Go(j);},false,116);
    T("0"+(i+1),x+16,y+13,13,purple,true);
    T(states[results[i]],x+116,y+12,13,new[]{muted,"#89F3CC","#FFABAE",purple}[results[i]]);
    T(names[i],x+15,y+39,22,"#FFFFFF",true);T(hints[i],x+16,y+77,14,muted);
   }
   Btn("О системе   →",36,482,190,delegate{Go(6);});
   Btn("Драйверы   →",244,482,180,delegate{Go(7);});
   Btn("Ссылки Luma",440,482,162,Links);
   Btn("Сохранить отчёт   ↓",618,482,226,Save,true);
   T(note,36,535,14,purple,false,810);return;
  }
  Btn("←   К тестам",692,26,152,delegate{Go(-1);});
  T(names[page],34,97,30,"#FFFFFF",true,680,50);
  if(page==7){DriverPanel();return;}
  if(page==6){
   int y=165;foreach(var pair in specs){T(pair.Key,36,y,17,purple,true);T(pair.Value,157,y,16,"#FFFFFF",false,680,60);y+=65;}
   Btn("Обновить",36,500,164,Scan);return;
  }
  if(page==0){
   T("Проверьте равномерность и пиксели глазами. Переместите окно на нужный монитор.",36,161);
   T("Клик или → далее   /   ← назад   /   Esc или правая кнопка для выхода",36,199,16,purple);
   Btn("На весь экран   ↗",36,270,240,delegate{Full(true);},true);
  }
  if(page==1){
   T("Нажмите клавиши. Зелёный — удержание, фиолетовый — уже нажата. Выход мышью.",36,149);
   string[] rows={"D1 D2 D3 D4 D5 D6 D7 D8 D9 D0","Q W E R T Y U I O P","A S D F G H J K L","Z X C V B N M","Tab Space Return Back Left Up Down Right"};
   for(int i=0;i<5;i++){
    int x=38;foreach(string symbol in rows[i].Split(' ')){
     Keys k=(Keys)Enum.Parse(typeof(Keys),symbol);
     string c=held.Contains(k)?"#247966":seen.Contains(k)?"#7143CC":"#353044";
     Box(new Rectangle(x,190+i*41,74,35),c,c);T(i==0?symbol.Substring(1):symbol,x+11,196+i*41);x+=81;
    }
   }
   T("Последняя клавиша   "+last+"     /     Разных клавиш   "+seen.Count,36,405,16,purple,true);
  }
  if(page==2){
   T(Battery(),36,180,25,purple,true);
   T("Сравните показания с питанием и без него. Износ и ёмкость не измеряются.",36,238);
   Btn("Обновить",36,293,182,delegate{Invalidate();});
  }
  if(page==3){
   T("Сначала убавьте громкость. Проверьте каждый канал отдельно.",36,170,17);
   Btn("L    Левый",36,240,230,delegate{Play(0);},true);
   Btn("R    Правый",285,240,230,delegate{Play(1);},true);
  }
  if(page>=4){
   T("Проверка в браузере. На локальной странице разрешите только нужное устройство.",36,169);
   T("Без записи. При отсутствии доступа отметьте «Нет / недоступно».",36,210,16,purple);
   Btn("Открыть в браузере   ↗",36,280,265,Media,true);
  }
  T(note,36,360,16,purple);
  T("ВАША ОЦЕНКА",36,454,12,muted,true);
  for(int i=0;i<4;i++){int j=i;Btn(states[i],36+i*205,482,192,delegate{results[page]=j;Go(-1);},results[page]==i);}
 }
 static void Check(bool v){if(!v)throw new Exception();}
 void Shot(string file){
  using(var b=new Bitmap(Width,Height)){DrawToBitmap(b,new Rectangle(Point.Empty,Size));b.Save(file,System.Drawing.Imaging.ImageFormat.Png);}
 }
 void Test(){
  var h=Handle;Shot("dashboard.png");
  OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,340,220,0));Check(page==1);
  Message m=new Message();
  foreach(Keys k in new[]{Keys.A,Keys.F,Keys.Space,Keys.Q}){ProcessCmdKey(ref m,k);OnKeyUp(new KeyEventArgs(k));}
  ProcessCmdKey(ref m,Keys.J);Check(seen.Count==5&&held.Count==1);Shot("keyboard.png");
  OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,270,510,0));Check(results[1]==1);
  Go(0);Full(true);
  using(var b=new Bitmap(120,80)){
   using(g=Graphics.FromImage(b)){
    for(int i=0;i<7;i++){Check(pattern==i);Display();if(i==2)Check(b.GetPixel(10,10).R==255&&b.GetPixel(10,10).G==0);ProcessCmdKey(ref m,Keys.Right);}
   }
  }
  Full(false);
  for(int i=0;i<2;i++){
   byte[] wav=Tone(i);int peak=0;
   for(int j=44;j<wav.Length;j+=4){
    Check(BitConverter.ToInt16(wav,j+2*(1-i))==0);
    peak=Math.Max(peak,(int)Math.Abs(BitConverter.ToInt16(wav,j+2*i)));
   }Check(peak>850&&peak<=900);
  }
  Drivers.Test();Go(7);Check(drivers.complete&&drivers.devices.Count>0);
  demo=true;drivers.devices.Clear();
  foreach(string group in new[]{Drivers.Groups[0]})drivers.devices.Add(new Drivers.Entry{basicDriver=true,category=group,name="Microsoft Basic Display Adapter",provider="Microsoft",version="10.0.00000.0",status="Базовый драйвер Microsoft"});
  Shot("drivers.png");
  DiagnosticsReport.Test();
  Export("test.json");
  Export("test.html");
  Links("links.png");
 }
 [STAThread] static int Main(string[] args){
  try{
   SetProcessDPIAware();Application.EnableVisualStyles();
   using(var app=new Luma()){
    if(args.Length==1&&args[0]=="--self-test"){if(Array.Exists(new[]{"drivers.png","dashboard.png","keyboard.png","test.json","test.html","sample-report.html","sample-report.json","links.png"},File.Exists))return 2;app.Test();}else Application.Run(app);
   }return 0;
  }catch(Exception e){if(args.Length==1&&args[0]=="--self-test")File.WriteAllText("self-test-error.txt",e.ToString());return 1;}
 }
}
