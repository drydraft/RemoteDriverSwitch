using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace RemoteDriverSwitch
{
    public sealed class MemoryStore : IStore
    {
        public Snapshot State;public List<string> Logs=new List<string>();public bool FailSave;
        public Snapshot Load(){return Clone(State);}
        public void Save(Snapshot s){if(FailSave)throw new IOException("模拟备份失败");State=Clone(s);}
        public void Log(string text){Logs.Add(text);}
        private static Snapshot Clone(Snapshot s){return s==null?null:new JavaScriptSerializer().Deserialize<Snapshot>(new JavaScriptSerializer().Serialize(s));}
    }
    public sealed class FakePlatform : IPlatform
    {
        public string MachineKey="SIMULATION-ONLY";
        public string MachineId {get{return MachineKey;}}
        public string BootId {get;set;}
        public List<Device> Items=new List<Device>();
        public Dictionary<string,ServiceState> Services=new Dictionary<string,ServiceState>(StringComparer.OrdinalIgnoreCase);
        public List<string> Calls=new List<string>();
        public readonly List<StartupEntry> StartupValues=new List<StartupEntry>();
        public readonly HashSet<string> RunningClients=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public Action<StartupEntry,bool> BeforeStartupChange;
        public Action ClosingRemoteProcesses;
        public static readonly string[] DefaultTargetIds={"uu-hid","uu-filter","uu-display","oray-usb","oray-gamepad","oray-display","td-audio"};
        public string FailOnDevice,ProcessCloseHideTarget,FailOnAppStart;public bool FailOnce=true,Pending,Busy,RebootFail,HideFilterUntilServiceRuns,HideChildrenWithDisabledParent,ProcessCloseFailure,HideFilterUntilDriverRuns,FailAppStartUntilDriverLoaded;
        public int Reboots,DeviceScans,ServiceReads,SoftwareScans;
        public Dictionary<string,string> DeferredUntilAppRuns=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> DeferredEnableTargets=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public FakePlatform()
        {
            BootId="boot-1";
            foreach(string id in DefaultTargetIds)AddProfile(id);
            Items.Single(d=>d.InstanceId=="SIM\\uu-filter").ParentId="SIM\\uu-hid";
            foreach(var pair in Catalog.AppServices)AddApp(pair.Key,"D:\\RemoteApps\\"+pair.Value,pair.Key=="GameViewerService"?2:3,pair.Key=="GameViewerService");
        }
        public Device AddProfile(string id,string instanceId=null)
        {
            var t=Catalog.Find(id);if(t==null)throw new ArgumentException("Unknown simulation profile: "+id);
            var d=new Device {InstanceId=instanceId??"SIM\\"+t.Id,Name=t.Name,Service=t.DeviceService,Provider=t.Provider,HardwareIds=new[]{t.HardwareId},Inf="oem-example.inf",DriverVersion="1.0",Started=true,Problem=0,RawStatus=0x0180200B};Items.Add(d);
            foreach(string service in t.DriverServices)if(!Services.ContainsKey(service))Services.Add(service,new ServiceState {Name=service,Start=service=="OrayVGC"?1:3,ImagePath="C:\\Windows\\System32\\drivers\\"+service+".sys",Running=true});
            return d;
        }
        public void AddApp(string name,string executable,int start=3,bool running=false)
        {Services[name]=new ServiceState {Name=name,Start=start,ImagePath="\""+executable+"\" --service",Running=running};}
        public void EnsureReady(){if(Busy)throw new PendingOperationException("模拟设备操作仍在进行");}
        public List<Device> Devices()
        {
            DeviceScans++;
            return Items.Where(d=>{
                string appName;ServiceState appService;
                if(DeferredUntilAppRuns.TryGetValue(d.InstanceId,out appName)&&(!Services.TryGetValue(appName,out appService)||!appService.Running))return false;
                if(HideChildrenWithDisabledParent) {
                    var parent=Items.FirstOrDefault(x=>string.Equals(x.InstanceId,d.ParentId,StringComparison.OrdinalIgnoreCase));
                    var visited=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    while(parent!=null&&visited.Add(parent.InstanceId)) {
                        if(parent.Disabled)return false;
                        parent=Items.FirstOrDefault(x=>string.Equals(x.InstanceId,parent.ParentId,StringComparison.OrdinalIgnoreCase));
                    }
                }
                var t=Catalog.Targets.FirstOrDefault(x=>x.Matches(d));
                if(HideFilterUntilDriverRuns&&t!=null&&t.Id=="uu-filter"&&!Services["uuycinput"].Running)return false;
                if(!HideFilterUntilServiceRuns||t==null||!t.Id.EndsWith("-filter"))return true;
                string app=t.ProductId=="uu"?"GameViewerService":t.ProductId=="td"?"ToDesk_Service":"AweSunService";ServiceState s;
                return Services.TryGetValue(app,out s)&&s.Running;
            }).ToList();
        }
        public List<SoftwareInfo> Software(List<Device> devices)
        {
            SoftwareScans++;
            var result=new List<SoftwareInfo>();
            foreach(string id in new[]{"uu","oray","td"}) {
                var apps=Catalog.AppServices.Keys.Where(k=>Catalog.AppProduct(k)==id&&Services.ContainsKey(k)).Select(k=>Services[k]).ToList();
                bool installed=apps.Count>0||devices.Any(d=>Catalog.DeviceProduct(d)==id);string image=apps.Count>0?apps[0].ImagePath:"";string exe=image.StartsWith("\"")?image.Split('"')[1]:image;
                result.Add(new SoftwareInfo {Id=id,Name=id=="uu"?"UU远程":id=="oray"?"向日葵":"ToDesk",Version=installed?"simulation-1.0":"",InstallPath=string.IsNullOrEmpty(exe)?"":Path.GetDirectoryName(exe),Installed=installed,ProcessRunning=RunningClients.Contains(id),ServiceDetected=apps.Count>0,ServiceRunning=apps.Any(a=>a.Running),Evidence=new List<string>{installed?"模拟服务或已识别设备":"未发现模拟安装"}});
            }
            return result;
        }
        public ServiceState Service(string name){ServiceReads++;ServiceState s;if(!Services.TryGetValue(name,out s))return null;return new ServiceState {Name=s.Name,ImagePath=s.ImagePath,Start=s.Start,Running=s.Running};}
        public void SetStart(string name,int start){Calls.Add("start:"+name+":"+start);Services[name].Start=start;}
        public void StopApp(string name){Calls.Add("stop:"+name);Services[name].Running=false;}
        public void StartApp(string name){Calls.Add("run:"+name);if(name==FailOnAppStart)throw new IOException("模拟远控服务启动失败");if(FailAppStartUntilDriverLoaded&&name=="GameViewerService"&&!Services["uuycinput"].Running)throw new IOException("模拟远控服务依赖尚未重新加载的驱动");Services[name].Running=true;}
        private static bool SameStartupSlot(StartupEntry first,StartupEntry second)
        {
            return first.Scope==second.Scope&&first.View==second.View&&
                string.Equals(first.UserSid,second.UserSid,StringComparison.OrdinalIgnoreCase)&&
                string.Equals(first.Name,second.Name,StringComparison.OrdinalIgnoreCase);
        }
        private static StartupEntry CopyStartup(StartupEntry entry)
        {
            return new StartupEntry {
                Scope=entry.Scope,View=entry.View,UserSid=entry.UserSid,Name=entry.Name,
                Command=entry.Command,ProductId=entry.ProductId,Kind=entry.Kind
            };
        }
        public List<StartupEntry> StartupEntries()
        {
            return StartupValues.Where(entry=>entry.ProductId=="uu"||entry.ProductId=="td"||entry.ProductId=="oray").Select(CopyStartup).ToList();
        }
        public StartupEntry ReadStartup(StartupEntry entry)
        {
            var current=StartupValues.SingleOrDefault(value=>SameStartupSlot(value,entry));
            if(current==null)return null;
            var raw=CopyStartup(current);raw.ProductId=null;return raw;
        }
        public void SetStartup(StartupEntry entry,bool enabled)
        {
            if(BeforeStartupChange!=null)BeforeStartupChange(entry,enabled);
            var current=ReadStartup(entry);
            if(current!=null&&(current.Kind!=entry.Kind||current.Command!=entry.Command))
                throw new IOException("模拟启动项内容已变化");
            Calls.Add("startup:"+entry.Name+":"+enabled);
            if(enabled&&current==null)StartupValues.Add(CopyStartup(entry));
            if(!enabled&&current!=null)StartupValues.RemoveAll(value=>SameStartupSlot(value,entry));
        }
        public void CloseRemoteProcesses(){Calls.Add("close-processes");if(ClosingRemoteProcesses!=null)ClosingRemoteProcesses();if(ProcessCloseHideTarget!=null)Items.RemoveAll(d=>d.InstanceId==ProcessCloseHideTarget);if(ProcessCloseFailure)throw new IOException("模拟远控进程仍被占用或反复重启");}
        public void CloseRemoteProcesses(IEnumerable<string> products)
        {
            var targets=products.ToList();
            Calls.Add("close-processes:"+string.Join(",",targets));
            if(ClosingRemoteProcesses!=null)ClosingRemoteProcesses();
            if(ProcessCloseFailure)throw new IOException("模拟远控进程仍被占用或反复重启");
            foreach(string product in targets)RunningClients.Remove(product);
        }
        public void SetDevice(Device d,bool enabled)
        {
            Calls.Add((enabled?"enable:":"disable:")+d.InstanceId);
            if(d.InstanceId==FailOnDevice&&FailOnce){FailOnce=false;if(Pending)throw new PendingOperationException("模拟超时");throw new IOException("模拟设备切换失败");}
            d.Disabled=!enabled;d.ConfigFlags=enabled?0:1;
            if(enabled&&DeferredEnableTargets.Contains(d.InstanceId)){d.Started=false;d.Problem=14;d.RawStatus&=~8U;d.RebootRequired=true;return;}
            d.Started=enabled;d.Problem=enabled?0U:22U;d.RawStatus=enabled?(d.RawStatus|8U):(d.RawStatus&~8U);d.RebootRequired=false;
            if(enabled)foreach(var target in Catalog.Targets.Where(t=>t.Matches(d)))foreach(string driver in target.DriverServices)if(Services.ContainsKey(driver)&&Services[driver].Start!=4)Services[driver].Running=true;
        }
        public void Reboot(){if(RebootFail)throw new IOException("模拟重启失败");Reboots++;}
    }
}
