using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Threading;
using Microsoft.Win32;

namespace RemoteDriverSwitch
{
    public sealed class WindowsPlatform : IPlatform
    {
        private const string ServiceRoot="SYSTEM\\CurrentControlSet\\Services\\";
        private readonly Lazy<string> machineId=new Lazy<string>(ReadMachineId,true);
        private readonly Lazy<string> bootId=new Lazy<string>(ReadBootId,true);
        public Action<string> Diagnostic;
        private void Trace(string message){if(Diagnostic!=null)try{Diagnostic(message);}catch{}}
        public void EnsureReady()
        {
            using(var version=Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion")) {
                int build;
                if(version==null||!int.TryParse(Convert.ToString(version.GetValue("CurrentBuildNumber")),out build)||build<19041)
                    throw new InvalidOperationException("设备切换需要 Windows 10 2004（19041）及以上版本或 Windows 11，当前系统未执行任何切换。");
            }
            var processes=Process.GetProcessesByName("pnputil");
            try {if(processes.Length>0)throw new PendingOperationException("系统中仍有 PnPUtil 操作未结束，请等待后重试。");}
            finally {foreach(var process in processes)process.Dispose();}
        }
        public string MachineId {get{return machineId.Value;}}
        public string BootId {get{return bootId.Value;}}
        private static string ReadMachineId()
        {
            using(var key=Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Cryptography")) {
                string value=key==null?"":Convert.ToString(key.GetValue("MachineGuid"));
                if(string.IsNullOrWhiteSpace(value))throw new InvalidOperationException("无法读取本机身份，未执行切换。");
                return value;
            }
        }
        private static string ReadBootId()
        {
            using(var query=new ManagementObjectSearcher("SELECT LastBootUpTime FROM Win32_OperatingSystem")) {
                query.Options.Timeout=TimeSpan.FromSeconds(8);
                using(var rows=query.Get())foreach(ManagementObject row in rows)using(row) {
                    string value=Convert.ToString(row["LastBootUpTime"]);
                    if(!string.IsNullOrWhiteSpace(value))return value;
                }
            }
            throw new InvalidOperationException("无法读取系统启动时间。");
        }
        public List<SoftwareInfo> Software(List<Device> devices)
        {
            var services=new Dictionary<string,ServiceState>(StringComparer.OrdinalIgnoreCase);
            foreach(string name in Catalog.AppServices.Keys) {
                var service=Service(name);if(service!=null)services[name]=service;
            }
            return SoftwareInventory.Read(devices,services,null);
        }
        public ServiceState Service(string name)
        {
            using(var key=Registry.LocalMachine.OpenSubKey(ServiceRoot+name)) {
                if(key==null)return null;
                bool running=false;
                try {using(var sc=new ServiceController(name))running=sc.Status==ServiceControllerStatus.Running;}catch(InvalidOperationException){}
                return new ServiceState {Name=name,ImagePath=Convert.ToString(key.GetValue("ImagePath")),Start=Convert.ToInt32(key.GetValue("Start",-1)),Running=running};
            }
        }
        public void SetStart(string name,int value)
        {
            if(!Catalog.AppServices.ContainsKey(name)&&!Catalog.DriverNames.Contains(name,StringComparer.OrdinalIgnoreCase))throw new InvalidOperationException("目标服务不在固定清单内。");
            if(value<0||value>4)throw new ArgumentOutOfRangeException("value","服务启动类型无效。");
            IntPtr manager=IntPtr.Zero,service=IntPtr.Zero;
            try {
                manager=OpenSCManager(null,null,1); // SC_MANAGER_CONNECT
                if(manager==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error(),"无法连接 Windows 服务管理器。");
                service=OpenService(manager,name,2); // SERVICE_CHANGE_CONFIG
                if(service==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error(),"无法修改服务配置："+name);
                // Keep SCM's cached configuration and the persisted Start value in sync.
                if(!ChangeServiceConfig(service,0xffffffff,(uint)value,0xffffffff,null,null,IntPtr.Zero,null,null,null,null))
                    throw new Win32Exception(Marshal.GetLastWin32Error(),"服务启动类型修改失败："+name);
            }finally {
                if(service!=IntPtr.Zero)CloseServiceHandle(service);
                if(manager!=IntPtr.Zero)CloseServiceHandle(manager);
            }
        }
        public void StopApp(string name)
        {
            if(!Catalog.AppServices.ContainsKey(name))throw new InvalidOperationException("未知远控服务。");
            using(var service=new ServiceController(name)) {
                if(service.Status==ServiceControllerStatus.Stopped)return;
                if(!service.CanStop)throw new InvalidOperationException("服务暂不能停止，请先退出远控软件："+name);
                service.Stop();service.WaitForStatus(ServiceControllerStatus.Stopped,TimeSpan.FromSeconds(15));
            }
        }
        public void StartApp(string name)
        {
            if(!Catalog.AppServices.ContainsKey(name))throw new InvalidOperationException("未知远控服务。");
            using(var service=new ServiceController(name)) {
                if(service.Status==ServiceControllerStatus.Running)return;
                service.Start();service.WaitForStatus(ServiceControllerStatus.Running,TimeSpan.FromSeconds(15));
            }
        }
        public void CloseRemoteProcesses()
        {new RemoteProcessController(this,Trace).Close();}
        public void CloseRemoteProcesses(IEnumerable<string> products)
        {new RemoteProcessController(this,Trace).Close(products);}
        public List<StartupEntry> StartupEntries(){return WindowsStartup.Read();}
        public StartupEntry ReadStartup(StartupEntry entry){return WindowsStartup.ReadSlot(entry);}
        public void SetStartup(StartupEntry entry,bool enabled){WindowsStartup.SetEnabled(entry,enabled);}
        public static string Quote(string value)
        {
            if(value==null||value.IndexOfAny(new[]{'"','\r','\n','\0'})>=0||value.EndsWith("\\"))throw new ArgumentException("设备标识包含无效字符。");
            return "\""+value+"\"";
        }
        private static int Run(string file,string args,int timeout)
        {
            using(var process=new Process {StartInfo=new ProcessStartInfo {FileName=file,Arguments=args,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden}}) {
                process.Start();
                if(!process.WaitForExit(timeout)) {
                    // A timed-out device operation may still be completing; never race it with rollback.
                    throw new PendingOperationException("设备操作超过等待时间，请等待该操作结束后重新打开工具恢复。");
                }
                return process.ExitCode;
            }
        }
        public void SetDevice(Device device,bool enabled)
        {
            var target=Catalog.Targets.FirstOrDefault(t=>t.Matches(device));
            if(target==null)throw new InvalidOperationException("设备身份不在固定清单内。");
            var before=Devices().FirstOrDefault(d=>string.Equals(d.InstanceId,device.InstanceId,StringComparison.OrdinalIgnoreCase));
            if(before==null||!target.Matches(before))throw new InvalidOperationException("设备已退出枚举或身份已变化："+device.InstanceId);
            Trace("设备切换前："+Describe(before));
            if(enabled){EnableNative(device,before,target);return;}
            string executable=Path.Combine(Environment.SystemDirectory,"pnputil.exe");
            var result=DeviceCommandRunner.Run(executable,(enabled?"/enable-device ":"/disable-device ")+Quote(device.InstanceId),60000,Trace);
            Device current=null;string lastDescription=null;
            for(int attempt=0;attempt<12;attempt++) {
                current=Devices().FirstOrDefault(d=>string.Equals(d.InstanceId,device.InstanceId,StringComparison.OrdinalIgnoreCase));
                if(current!=null&&!target.Matches(current))throw new InvalidOperationException("切换后设备身份发生变化，已停止验证："+device.InstanceId);
                string description=Describe(current);
                if(description!=lastDescription){Trace("设备切换后："+description);lastDescription=description;}
                if(result.ExitCode!=0&&result.ExitCode!=3010)throw new Win32Exception(result.ExitCode,"设备切换失败："+device.Name+"，代码 "+result.ExitCode+"。命令输出已记录日志。");
                if(!enabled&&(current==null||current.Disabled))return;
                if(enabled&&current!=null&&!current.Disabled&&current.Problem==0)return;
                if(TransitionNeedsReboot(result.ExitCode,before,current)){Trace("设备状态切换已接受，Windows 要求重启后生效："+device.InstanceId);return;}
                Thread.Sleep(250);
            }
            string reason=!enabled&&before.RawStatus!=0&&(before.RawStatus&0x2000)==0?"；Windows 未将此设备标记为可在线禁用":"";
            throw new InvalidOperationException("操作结束后设备状态未符合预期："+device.Name+"；返回码 "+result.ExitCode+"；"+Describe(current)+reason+"。命令输出已记录日志。");
        }
        private void EnableNative(Device requested,Device before,Target target)
        {
            requested.RebootRequired=false;
            var result=NativeDeviceState.EnableDevice(before,Trace);
            bool pending=result.Decision==NativeEnableDecision.RebootRequired;
            Device current=null;string lastDescription=null;
            for(int attempt=0;attempt<12;attempt++) {
                current=Devices().FirstOrDefault(d=>string.Equals(d.InstanceId,requested.InstanceId,StringComparison.OrdinalIgnoreCase));
                if(current!=null&&!target.Matches(current))throw new InvalidOperationException("原生启用后设备身份发生变化："+requested.InstanceId);
                string description=Describe(current);if(description!=lastDescription){Trace("原生启用后："+description);lastDescription=description;}
                if(result.Decision==NativeEnableDecision.Failed) {
                    int error=result.LocalError!=0?result.LocalError:result.GlobalError!=0?result.GlobalError:result.LocalFlagsError!=0?result.LocalFlagsError:result.GlobalFlagsError;
                    throw new Win32Exception(error,"原生设备启用未通过："+requested.Name+"；"+result.Describe()+"；"+description+"。阶段及返回码已记录日志。");
                }
                if(pending){requested.RebootRequired=true;Trace("设备启用请求已接受，Windows 安装标志要求重启后生效："+requested.InstanceId);return;}
                if(current!=null&&!current.Disabled&&(current.ConfigFlags&1)==0&&current.Problem==0)return;
                if(current!=null&&!current.Disabled&&(current.ConfigFlags&1)==0&&current.Problem==32) {
                    requested.RebootRequired=true;Trace("启用配置已恢复，当前服务尚未加载，待重启核验："+requested.InstanceId);return;
                }
                if(TransitionNeedsReboot(0,before,current)){requested.RebootRequired=true;Trace("设备启用后出现新的重启要求："+requested.InstanceId);return;}
                System.Threading.Thread.Sleep(250);
            }
            throw new InvalidOperationException("原生启用后设备状态未符合预期："+requested.Name+"；"+Describe(current)+"；"+result.Describe());
        }
        public static bool TransitionNeedsReboot(int exitCode,Device before,Device after)
        {return exitCode==3010||(exitCode==0&&before!=null&&after!=null&&!before.RebootRequired&&after.RebootRequired);}
        private static string Describe(Device device)
        {return device==null?"设备未枚举":device.InstanceId+"；Disabled="+device.Disabled+"；Started="+device.Started+"；RawStatus=0x"+device.RawStatus.ToString("X8")+"；Problem="+device.Problem+"；ConfigFlags=0x"+device.ConfigFlags.ToString("X8")+"；RebootRequired="+device.RebootRequired;}
        public void Reboot()
        {
            // No /f and no OS countdown: unsaved applications retain their normal shutdown handling.
            int result=Run(Path.Combine(Environment.SystemDirectory,"shutdown.exe"),"/r /t 0",10000);
            if(result!=0)throw new Win32Exception(result,"Windows 未接受重启请求。");
        }
        public List<Device> Devices()
        {
            return WindowsDeviceInventory.Read();
        }
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]private static extern IntPtr OpenSCManager(string machine,string database,uint access);
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]private static extern IntPtr OpenService(IntPtr manager,string name,uint access);
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        [return:MarshalAs(UnmanagedType.Bool)]private static extern bool ChangeServiceConfig(IntPtr service,uint type,uint start,uint errorControl,string binaryPath,string group,IntPtr tag,string dependencies,string account,string password,string displayName);
        [DllImport("advapi32.dll",SetLastError=true)]
        [return:MarshalAs(UnmanagedType.Bool)]private static extern bool CloseServiceHandle(IntPtr handle);
    }
    public sealed class PendingOperationException : Exception { public PendingOperationException(string text):base(text){} }
}
