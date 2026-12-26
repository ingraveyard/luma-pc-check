using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32;

static class Drivers {
 [StructLayout(LayoutKind.Sequential)]
 struct Device {public int size;public Guid group;public uint id;public IntPtr reserved;}
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode)]
 static extern IntPtr SetupDiGetClassDevs(IntPtr g,string e,IntPtr w,int flags);
 [DllImport("setupapi.dll",SetLastError=true)]
 static extern bool SetupDiEnumDeviceInfo(IntPtr set,uint index,ref Device device);
 [DllImport("setupapi.dll",CharSet=CharSet.Unicode)]
 static extern bool SetupDiGetDeviceRegistryProperty(IntPtr set,ref Device device,int property,out int type,byte[] buffer,int length,out int needed);
 [DllImport("setupapi.dll")]
 static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
 [DllImport("cfgmgr32.dll")]
 static extern int CM_Get_DevNode_Status(out uint flags,out uint problem,uint id,uint zero);

 public static readonly string[] Links={"https://www.nvidia.com/en-us/drivers/",
"https://www.amd.com/en/support/download/drivers.html",
"https://www.intel.com/content/www/us/en/download-center/home.html",
"https://www.realtek.com/Download/Index",
"https://support.lenovo.com/",
"https://www.dell.com/support/home/en-us",
"https://support.hp.com/us-en/drivers",
"https://www.asus.com/support/download-center/",
"https://www.acer.com/us-en/support/drivers-and-manuals",
"https://support.microsoft.com/en-us/windows/hardware/drivers/automatically-get-recommended-and-updated-hardware-drivers"};
 public static readonly string[] Brands={"NVIDIA","AMD","Intel","Realtek","Lenovo","Dell","HP","ASUS","Acer","Microsoft"};
 public static string Model="",Maker="";
 public static int Destination(string maker,string id,string provider){
  string m=maker.Trim().ToUpperInvariant();
  if(m.StartsWith("LENOVO"))return 4;
  if(m.StartsWith("DELL"))return 5;
  if(m=="HP"||m.StartsWith("HEWLETT-PACKARD")||m.StartsWith("HP INC"))return 6;
  if(m.StartsWith("ASUS"))return 7;
  if(m.StartsWith("ACER"))return 8;
  string s=id.ToUpperInvariant();
  if(s.StartsWith(@"PCI\VEN_10DE"))return 0;
  if(s.StartsWith(@"PCI\VEN_1002")||s.StartsWith(@"PCI\VEN_1022"))return 1;
  if(s.StartsWith(@"PCI\VEN_8086")||s.StartsWith(@"USB\VID_8087"))return 2;
  if(s.StartsWith(@"PCI\VEN_10EC")||s.StartsWith(@"USB\VID_0BDA")||s.StartsWith(@"HDAUDIO\FUNC_01&VEN_10EC"))return 3;
  return 9;
 }
 public static string Hint(int dest,int? problem,bool online){
  if(!online)return "Сеть недоступна. Запишите модель и ID для проверки позже.";
  if(problem==22)return "Устройство отключено. Уточните причину в Диспетчере устройств.";
  if(dest>=4&&dest<9)return "Найдите модель ПК на сайте производителя и сверьте версию Windows.";
  if(dest==9)return "Сверьте ID и модель ПК. Проверьте необязательные обновления Windows.";
  return "Для готового ПК сначала проверьте сайт его марки. Сверьте модель компонента.";
 }
 public static void VerifyLinks(){
  if(Destination("Lenovo","","")!=4||Destination("HP","","")!=6||Destination("ASUSTeK","","")!=7||Destination("Acer","","")!=8)throw new Exception();
  if(Destination("Dell Inc.",@"PCI\VEN_10DE","")!=5||Destination("",@"PCI\VEN_10DE","")!=0||
   Destination("",@"PCI\VEN_1002","")!=1||Destination("",@"PCI\VEN_8086","")!=2||
   Destination("",@"USB\VID_0BDA","")!=3||Destination("Unknown","unknown","")!=9||
   !Hint(9,28,false).Contains("недоступна"))throw new Exception();
  for(int i=0;i<Links.Length;i++){
   var uri=new Uri(Links[i]);
   if(uri.Scheme!="https"||uri.Query!=""||!uri.Host.EndsWith("."+Brands[i].ToLowerInvariant()+".com"))throw new Exception();
  }
 }
 public class Entry {
  [System.Web.Script.Serialization.ScriptIgnore] public string hardwareId;
  [System.Web.Script.Serialization.ScriptIgnore] public bool basicDriver;
  public string category,name,provider,version,status;
  public int? problem;
 }
 public static readonly string[] Groups={"Видео","Wi-Fi","LAN","Аудио","Bluetooth","Система","Сеть / другое","Прочие ошибки"};
 static string Prop(IntPtr set,ref Device dev,int key){
  byte[] data=new byte[8192];int type,n;
  if(!SetupDiGetDeviceRegistryProperty(set,ref dev,key,out type,data,data.Length,out n))return "";
  return System.Text.Encoding.Unicode.GetString(data,0,n).TrimEnd('\0').Replace('\0',' ');
 }
 static string Classify(string group,string description,string service,string compat,int medium){
  string n=description.ToLowerInvariant();
  string cc=compat.ToLowerInvariant();
  if(group=="Display"||cc.Contains("pci\\cc_03"))return Groups[0];
  if(group=="Bluetooth"||cc.Contains("usb\\class_e0&subclass_01&prot_01"))return Groups[4];
  if(group=="MEDIA"||group=="AudioEndpoint"||cc.Contains("pci\\cc_0403"))return Groups[3];
  if(group=="Net"||cc.Contains("pci\\cc_02")){
   if(service.Equals("kdnic",StringComparison.OrdinalIgnoreCase)||n.Contains("kernel debug")||n.Contains("отладкой ядра")||n.Contains("virtual")||n.Contains("виртуаль")||n.Contains("vpn")||n.Contains("miniport"))return Groups[6];
   if(medium==1||medium==9||n.Contains("wi-fi")||n.Contains("wifi")||n.Contains("802.11")||n.Contains("wlan")||n.Contains("беспроводн")||n.Contains("wireless"))return Groups[1];
   if(medium==14||cc.Contains("pci\\cc_0200")||n.Contains("ethernet")||n.Contains("gbe"))return Groups[2];
   return Groups[6];
  }
  if(group=="System"||cc.Contains("pci\\cc_06")||cc.Contains("pci\\cc_0c05"))return Groups[5];
  return null;
 }
 static bool IsBasic(string category,string service,string name){
  return category==Groups[0] && (service.Equals("BasicDisplay",StringComparison.OrdinalIgnoreCase)
   ||name.Contains("Microsoft Basic Display Adapter")||name.Contains("Базовый видеоадаптер"));
 }
 static string State(int? error,bool basic,bool bound,bool started){
  if(error==28)return "Нет драйвера (28)";
  if(error==22)return "Отключено (22)";
  if(error>0)return "Ошибка "+error;
  if(basic)return "Базовый драйвер Microsoft";
  if(!error.HasValue)return "Статус недоступен";
  if(!bound)return "Привязка неизвестна";
  return started?"Запущено":"Без кода ошибки";
 }
 public class Report {
  public bool complete;
  public List<Entry> devices=new List<Entry>();
 }
 public static Report Scan(){
  var report=new Report();
  try{
   const string path=@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\BIOS";
   Maker=Convert.ToString(Registry.GetValue(path,"SystemManufacturer",""));
   Model=Convert.ToString(Registry.GetValue(path,"SystemProductName",""));
  }catch{}
  IntPtr set=SetupDiGetClassDevs(IntPtr.Zero,null,IntPtr.Zero,6);
  if(set==new IntPtr(-1))return report;
  try{
   Device dev=new Device();dev.size=Marshal.SizeOf(dev);
   for(uint i=0;;i++){
    if(!SetupDiEnumDeviceInfo(set,i,ref dev)){report.complete=Marshal.GetLastWin32Error()==259;break;}
    uint flags,problem;
    int? err=CM_Get_DevNode_Status(out flags,out problem,dev.id,0)==0?(int?)((flags&0x400)!=0?problem:0):null;
    string group=Prop(set,ref dev,7),name=Prop(set,ref dev,0),service=Prop(set,ref dev,4);
    string compat=Prop(set,ref dev,2);
    string kind=Classify(group,name,service,compat,-1);
    if(kind==null&&err==0)continue;
    string key=Prop(set,ref dev,9),provider=null,version=null;
    try{
     if(System.Text.RegularExpressions.Regex.IsMatch(key,@"^\{[0-9a-fA-F-]{36}\}\\[0-9]+$"))
     using(var k=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\"+key)){
      if(k!=null){
       provider=k.GetValue("ProviderName") as string;version=k.GetValue("DriverVersion") as string;
       int medium;
       if(group=="Net"&&int.TryParse(Convert.ToString(k.GetValue("*PhysicalMediaType")),out medium))
        kind=Classify(group,name,service,compat,medium);
      }
     }
    }catch{}
    bool basic=IsBasic(kind,service,name);
    report.devices.Add(new Entry{hardwareId=Prop(set,ref dev,1).Split(' ')[0],basicDriver=basic,category=kind??Groups[7],name=name==""?"Неизвестное устройство":name,
     provider=provider??"—",version=version??"—",problem=err,status=State(err,basic,key!="",(flags&8)!=0)});
   }
  }finally{SetupDiDestroyDeviceInfoList(set);}
  report.devices.Sort((a,b)=>{
   int group=Array.IndexOf(Groups,a.category).CompareTo(Array.IndexOf(Groups,b.category));
   return group!=0?group:(b.problem>0||b.basicDriver).CompareTo(a.problem>0||a.basicDriver);
  });
  return report;
 }
 public static void Test(){
  VerifyLinks();
  if(Classify("Net","Debug","kdnic","",14)!=Groups[6]||IsBasic(Groups[5],"BasicDisplay","")||!IsBasic(Groups[0],"BasicDisplay",""))throw new Exception();
  if(State(28,false,false,false)!="Нет драйвера (28)"||State(22,false,true,false)!="Отключено (22)"||
   State(43,false,true,false)!="Ошибка 43"||!State(0,true,true,true).Contains("Microsoft")||
   State(null,false,false,false)!="Статус недоступен"||
   Classify("Net","Wi-Fi 6","","",9)!="Wi-Fi"||Classify("Net","Ethernet","","",14)!="LAN"||
   Classify("","Unknown","","PCI\\CC_0280",-1)!="Сеть / другое")throw new Exception();
 }
}
