using System;
using System.IO;
using System.Collections.Generic;
using System.Management;
using System.Text;
using System.Net;
using System.Globalization;
using System.Diagnostics;
using System.Web.Script.Serialization;

static class DiagnosticsReport {
 public const string Missing="Недоступно / unavailable";
 const string Storage=@"root\Microsoft\Windows\Storage";
 public sealed class Disk {
  public string model,type,capacity,health,temperature,wear,powerOnHours,uncorrectedReadErrors,uncorrectedWriteErrors,source;
 }
 public sealed class Data {
  public string product="Luma PC Check",version="1.2.0 Beta",generatedUtc=DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture);
  public Dictionary<string,string> hardware,manual,temperatures=new Dictionary<string,string>();
  public List<Disk> storage=new List<Disk>();
  public List<string> volumes=new List<string>();
  public string storageStatus,volumeStatus;
  public Drivers.Report drivers;
 }
 static string Value(ManagementBaseObject o,string key) {
  try { var v=o[key]; return v==null?Missing:Convert.ToString(v,CultureInfo.InvariantCulture); }
  catch { return Missing; }
 }
 static string Unit(ManagementBaseObject o,string key,string unit) {
  string v=Value(o,key); return v==Missing?v:v+" "+unit;
 }
 static string Capacity(ManagementBaseObject o) {
  ulong bytes;return ulong.TryParse(Value(o,"Size"),out bytes)&&bytes>0?Math.Round(bytes/1073741824.0,1).ToString(CultureInfo.InvariantCulture)+" GiB":Missing;
 }
 static string MediaType(string v){return v=="3"?"HDD":v=="4"?"SSD":v=="5"?"SCM":Missing;}
 static string Health(string v){return v=="0"?"Healthy (Windows)":v=="1"?"Warning (Windows)":v=="2"?"Unhealthy (Windows)":Missing;}
 static EnumerationOptions Options() {return new EnumerationOptions{Timeout=TimeSpan.FromSeconds(4),ReturnImmediately=true};}
 static void Query(string ns,string query,Action<ManagementObject> read) {
  using(var s=new ManagementObjectSearcher(new ManagementScope(ns),new ObjectQuery(query),Options()))
  using(var rows=s.Get())foreach(ManagementObject row in rows)using(row)read(row);
 }
 static Disk BlankDisk(){return new Disk{model=Missing,type=Missing,capacity=Missing,health=Missing,temperature=Missing,wear=Missing,powerOnHours=Missing,uncorrectedReadErrors=Missing,uncorrectedWriteErrors=Missing,source=Missing};}
 static void StorageScan(Data data) {
  try{
   Query(Storage,"SELECT FriendlyName,MediaType,Size,HealthStatus FROM MSFT_PhysicalDisk",delegate(ManagementObject disk){
    var d=BlankDisk();
    d.model=Value(disk,"FriendlyName"); d.type=MediaType(Value(disk,"MediaType"));
    d.capacity=Capacity(disk); d.health=Health(Value(disk,"HealthStatus"));
    d.source="Windows Storage / MSFT_PhysicalDisk";
    try{
     using(var counters=disk.GetRelated("MSFT_StorageReliabilityCounter","MSFT_PhysicalDiskToStorageReliabilityCounter",null,null,null,null,false,Options()))
      foreach(ManagementObject c in counters)using(c){
       d.temperature=Unit(c,"Temperature","°C");d.wear=Unit(c,"Wear","%");
       d.powerOnHours=Unit(c,"PowerOnHours","h");d.uncorrectedReadErrors=Value(c,"ReadErrorsUncorrected");
       d.uncorrectedWriteErrors=Value(c,"WriteErrorsUncorrected");break;
      }
    }catch{}
    data.storage.Add(d);
   });
   data.storageStatus=data.storage.Count==0?Missing:"Windows Storage; счётчики доступны не для всех дисков / counters may be unavailable.";
  }catch{data.storageStatus="Данные Windows Storage неполные / incomplete.";}
  if(data.storage.Count==0)try{
   Query(@"root\cimv2","SELECT Model,Size FROM Win32_DiskDrive",delegate(ManagementObject disk){
    var d=BlankDisk();d.model=Value(disk,"Model");d.capacity=Capacity(disk);
    d.source="Win32_DiskDrive";data.storage.Add(d);
   });
   if(data.storage.Count>0)data.storageStatus="Резервный список дисков: тип и телеметрия недоступны / fallback inventory, no telemetry.";
  }catch{}
 }
 static void NvidiaTemperatures(Data data){
  // Optional installed NVIDIA utility: only current temperatures, no load or configuration.
  string utility=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"nvidia-smi.exe");
  if(!File.Exists(utility))utility=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"NVIDIA Corporation\NVSMI\nvidia-smi.exe");
  if(!File.Exists(utility))return;
  try{
   using(var p=Process.Start(new ProcessStartInfo(utility,"--query-gpu=temperature.gpu --format=csv,noheader,nounits"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true})){
    if(!p.WaitForExit(3500)){try{p.Kill();}catch{}return;}
    if(p.ExitCode!=0)return;
    int index=0,reported=0;
    foreach(var line in p.StandardOutput.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
     index++;double c;
     if(double.TryParse(line.Trim(),NumberStyles.Float,CultureInfo.InvariantCulture,out c)&&c>=-40&&c<=150){
      data.temperatures["NVIDIA GPU "+index+" (nvidia-smi)"]=Math.Round(c,1).ToString(CultureInfo.InvariantCulture)+" °C";reported++;
     }
    }
    if(reported>0)data.temperatures.Remove("GPU");
   }
  }catch{}
 }
 static void TemperatureScan(Data data) {
  data.temperatures["CPU"]=Missing;data.temperatures["GPU"]=Missing;
  // ACPI thermal zones do not identify the CPU/GPU package.
  int n=0;
  try{
   Query(@"root\wmi","SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature",delegate(ManagementObject zone){
    double t;
    if(double.TryParse(Value(zone,"CurrentTemperature"),NumberStyles.Float,CultureInfo.InvariantCulture,out t)){
     double c=t/10.0-273.15;
     if(c>=-40&&c<=150)data.temperatures["ACPI zone "+(++n)]=Math.Round(c,1).ToString(CultureInfo.InvariantCulture)+" °C";
    }
   });
  }catch{}
  if(n==0)data.temperatures["ACPI zones"]=Missing;
  NvidiaTemperatures(data);
 }
 public static Data Collect(Dictionary<string,string> hardware,Dictionary<string,string> manual) {
  var d=new Data{hardware=new Dictionary<string,string>(),manual=manual,drivers=Drivers.Scan(),volumeStatus=Missing};
  foreach(var pair in hardware)d.hardware[pair.Key]=string.IsNullOrWhiteSpace(pair.Value)||pair.Value=="-"||pair.Value=="—"?Missing:pair.Value;
  d.hardware["OS architecture"]=Environment.Is64BitOperatingSystem?"x64":"x86";
  try{
   const string versionKey=@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion";
   string build=Convert.ToString(Microsoft.Win32.Registry.GetValue(versionKey,"CurrentBuildNumber",null));
   string release=Convert.ToString(Microsoft.Win32.Registry.GetValue(versionKey,"DisplayVersion",null));
   d.hardware["Windows build"]=string.IsNullOrWhiteSpace(build)?Missing:build+(string.IsNullOrWhiteSpace(release)?"":" ("+release+")");
  }catch{d.hardware["Windows build"]=Missing;}
  try{
   int i=0;foreach(var v in DriveInfo.GetDrives())try{
    if(v.DriveType==DriveType.Fixed&&v.IsReady)d.volumes.Add("Volume "+(++i)+": "+Math.Round(v.TotalSize/1073741824.0,1)+" GiB total / "+Math.Round(v.TotalFreeSpace/1073741824.0,1)+" GiB free");
   }catch{}
   if(d.volumes.Count>0)d.volumeStatus="Только доступные фиксированные тома / accessible fixed volumes only.";
  }catch{}
  StorageScan(d);TemperatureScan(d);return d;
 }
 static string E(string v){return WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(v)||v=="-"||v=="—"?Missing:v);}
 static void Row(StringBuilder b,params string[] cells){
  b.Append("<tr>");foreach(var s in cells)b.Append("<td>"+E(s)+"</td>");b.Append("</tr>");
 }
 static void Table(StringBuilder b,string title,params string[] headings){
  b.Append("<h2>"+E(title)+"</h2><table><thead><tr>");
  foreach(var s in headings)b.Append("<th>"+E(s)+"</th>");
  b.Append("</tr></thead><tbody>");
 }
 static void End(StringBuilder b){b.Append("</tbody></table>");}
 static string ManualLabel(string status){
  switch(status){case "untested":return "Не проверено / untested";case "ok":return "В норме (оценка пользователя) / user marked OK";case "issue":return "Проблема (оценка пользователя) / user marked issue";case "unavailable":return Missing;default:return Missing;}
 }
 public static string Html(Data d) {
  var b=new StringBuilder("<!doctype html><html lang=\"ru\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><title>Luma PC Check — отчёт</title><style>body{margin:28px auto;padding:0 20px;max-width:980px;font:14px/1.5 'Segoe UI',sans-serif;color:#211b30}h1{color:#5d39a8;font-size:26px;margin:0}h2{font-size:19px;color:#5d39a8;margin:24px 0 8px}p{margin:8px 0}table{width:100%;border-collapse:collapse;table-layout:auto;word-break:break-word}th,td{border:1px solid #d8cde9;text-align:left;padding:7px;vertical-align:top}th{background:#eee7fc}tr:nth-child(even){background:#f8f6fb}.note{border-left:4px solid #8257e4;padding:8px 12px;background:#f7f3ff}@media print{body{margin:0;padding:0;font-size:11px}h2{break-after:avoid;page-break-after:avoid}tr{break-inside:avoid;page-break-inside:avoid}thead{display:table-header-group}@page{margin:12mm}}</style></head><body>");
  b.Append("<h1>Luma PC Check · "+E(d.version)+"</h1><p>Диагностический отчёт / Diagnostic report · UTC "+E(d.generatedUtc)+"</p>");
  b.Append("<p class=\"note\">Снимок доступных данных и ручных отметок; не заключение об исправности. Стресс-тесты не запускались. Проверьте перед передачей. / Read-only snapshot and manual marks; not a certification of device health. No stress tests were run. Review before sharing.</p>");
  Table(b,"Оборудование / Hardware","Параметр / Item","Значение / Value");
  foreach(var p in d.hardware)Row(b,p.Key,p.Value);End(b);
  Table(b,"Тома / Volumes","Ёмкость / Capacity");
  foreach(var v in d.volumes)Row(b,v);if(d.volumes.Count==0)Row(b,Missing);End(b);
  b.Append("<p>"+E(d.volumeStatus)+"</p>");
  b.Append("<h2>Физические диски и SSD / Physical disks &amp; SSDs</h2><p>"+E(d.storageStatus)+"</p>");
  if(d.storage.Count==0)b.Append("<p>"+Missing+"</p>");
  foreach(var x in d.storage){
   Table(b,x.model,"Параметр / Item","Значение / Value");
   Row(b,"Type / Тип",x.type);Row(b,"Capacity / Ёмкость",x.capacity);Row(b,"Health / Состояние",x.health);
   Row(b,"Temperature / Температура",x.temperature);Row(b,"Wear / Износ",x.wear);Row(b,"Power-on hours / Наработка",x.powerOnHours);
   Row(b,"Uncorrected read errors / Ошибки чтения",x.uncorrectedReadErrors);Row(b,"Uncorrected write errors / Ошибки записи",x.uncorrectedWriteErrors);
   Row(b,"Source / Источник",x.source);End(b);
  }
  b.Append("<p>Показания переданы провайдером Windows, ноль не гарантирует исправность. Недоступные счётчики не заменяются нулём. / Values reported by Windows; zero does not establish health.</p>");
  Table(b,"Температуры / Temperatures","Датчик / Sensor","Значение / Value");
  foreach(var p in d.temperatures)Row(b,p.Key,p.Value);End(b);
  b.Append("<p>ACPI — термозоны, не температура CPU/GPU. Данные SSD приведены отдельно; NVIDIA GPU опрашивается через установленную nvidia-smi при наличии. CPU и неподдерживаемые GPU недоступны. / ACPI zones are not CPU/GPU package temperatures. Drive sensors are above; NVIDIA GPU via an already-installed nvidia-smi when available; CPU and unsupported GPU sensors are unavailable.</p>");
  Table(b,"Ручные тесты / Manual tests","Тест / Test","Отметка / Result");
  var keys=new[]{"display","keyboard","battery","stereo","camera","microphone"};
  var labels=new[]{"Экран / Display","Клавиатура / Keyboard","Батарея / Battery","Стерео / Stereo","Камера / Camera","Микрофон / Microphone"};
  for(int i=0;i<keys.Length;i++){string s;Row(b,labels[i],ManualLabel(d.manual.TryGetValue(keys[i],out s)?s:null));}End(b);
  b.Append("<h2>Драйверы / Drivers</h2><p>"+(d.drivers.complete?"Перебор завершён / Enumeration completed.":"Неполные данные / Partial data.")+" Установленные версии, не проверка обновлений / Installed versions, not an update check.</p>");
  Table(b,"Устройства / Devices","Группа / Group","Устройство / Device","Поставщик / Provider","Версия / Version","Состояние / State","Код / Code");
  foreach(var x in d.drivers.devices)Row(b,x.category,x.name,x.provider,x.version,x.status,x.problem.HasValue?x.problem.Value.ToString(CultureInfo.InvariantCulture):Missing);
  if(d.drivers.devices.Count==0)Row(b,Missing,"","","","","");End(b);
  b.Append("<p>© LUMA · Печать / Print: Ctrl+P → Save as PDF (browser).</p></body></html>");return b.ToString();
 }
 public static void Write(string path,Data data) {
  string tmp=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)),".luma-"+Guid.NewGuid().ToString("N")+".tmp");
  try{
   var json=string.Equals(Path.GetExtension(path),".json",StringComparison.OrdinalIgnoreCase);
   var serializer=new JavaScriptSerializer{MaxJsonLength=16*1024*1024};
   File.WriteAllText(tmp,json?serializer.Serialize(data):Html(data),new UTF8Encoding(false));
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public static void Test() {
  if(MediaType("4")!="SSD"||MediaType("0")!=Missing||Health("2").IndexOf("Unhealthy",StringComparison.Ordinal)<0)throw new Exception("Storage type/health");
  var d=new Data{hardware=new Dictionary<string,string>{{"CPU","Demo <script> & test"}},manual=new Dictionary<string,string>{{"display","issue"},{"keyboard","ok"},{"battery","untested"}},drivers=new Drivers.Report{complete=false},storageStatus=Missing,volumeStatus=Missing};
  var disk=BlankDisk();disk.model="Demo SSD";d.storage.Add(disk);d.temperatures["CPU"]=Missing;
  d.drivers.devices.Add(new Drivers.Entry{name="Demo <device>",hardwareId="DO_NOT_EXPORT",problem=28});
  string html=Html(d);
  if(!html.Contains("&lt;script&gt; &amp; test")||html.Contains("<script>")||!html.Contains("Demo &lt;device&gt;")||html.Contains("DO_NOT_EXPORT")||!html.Contains("Demo SSD")||!html.Contains("Issue")&& !html.Contains("user marked issue")||!html.Contains("untested")||!html.Contains(Missing))throw new Exception("Report HTML");
  Write("sample-report.html",d);Write("sample-report.html",d);Write("sample-report.json",d);
  if(File.ReadAllText("sample-report.json").Contains("DO_NOT_EXPORT"))throw new Exception("Report privacy");
 }
}