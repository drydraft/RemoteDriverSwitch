using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace RemoteDriverSwitch
{
    internal sealed class WindowsDeviceInventory
    {
        private const uint Present = 0x2, AllClasses = 0x4;
        private const uint Description = 0, HardwareIds = 1, Service = 4, DriverKey = 9, FriendlyName = 12;
        private const int NoMoreItems = 259, InsufficientBuffer = 122, FileNotFound = 2, InvalidData = 13;
        private const int MaximumPropertyBytes = 1024 * 1024;
        private static readonly uint DeviceInfoSize = (uint)Marshal.SizeOf(typeof(DeviceInfo));
        private static readonly char[] NullSeparator = { '\0' };
        // DEVPKEY_Device_IsRebootRequired (DEVPROP_TYPE_BOOLEAN).
        private static readonly PropertyKey RebootRequiredKey = new PropertyKey {
            FormatId = new Guid("540b947e-8b40-45bc-a8a2-6a0b894cbda2"), PropertyId = 16
        };

        // Each enumeration owns its scratch space, including concurrent calls to Devices().
        private byte[] propertyBytes = new byte[1024];
        private readonly StringBuilder identifier = new StringBuilder(4096);

        internal static Device ReadByInstanceId(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId)) return null;
            uint devInst;
            // CM_LOCATE_DEVNODE_NORMAL (0) succeeds only for currently present devices, matching DIGCF_PRESENT.
            if (CM_Locate_DevNode(out devInst, instanceId, 0) != 0) return null;
            IntPtr set = SetupDiCreateDeviceInfoList(IntPtr.Zero, IntPtr.Zero);
            if (set == new IntPtr(-1)) throw new Win32Exception();
            try {
                var info = new DeviceInfo { Size = DeviceInfoSize };
                if (!SetupDiOpenDeviceInfo(set, instanceId, IntPtr.Zero, 0, ref info)) return null;
                return new WindowsDeviceInventory().ReadDevice(set, ref info);
            }
            finally {
                SetupDiDestroyDeviceInfoList(set);
            }
        }

        internal static List<Device> Read()
        {
            IntPtr set = SetupDiGetClassDevs(IntPtr.Zero, null, IntPtr.Zero, Present | AllClasses);
            if (set == new IntPtr(-1)) throw new Win32Exception();
            try {
                var inventory = new WindowsDeviceInventory();
                var devices = new List<Device>();
                for (uint index = 0; ; index++) {
                    var info = new DeviceInfo { Size = DeviceInfoSize };
                    if (!SetupDiEnumDeviceInfo(set, index, ref info)) {
                        int error = Marshal.GetLastWin32Error();
                        if (error == NoMoreItems) return devices;
                        throw new Win32Exception(error);
                    }
                    devices.Add(inventory.ReadDevice(set, ref info));
                }
            }
            finally {
                SetupDiDestroyDeviceInfoList(set);
            }
        }

        private Device ReadDevice(IntPtr set, ref DeviceInfo info)
        {
            uint needed;
            identifier.Clear();
            if (!SetupDiGetDeviceInstanceId(set, ref info, identifier, (uint)identifier.Capacity, out needed))
                throw new Win32Exception();

            var device = new Device { InstanceId = identifier.ToString(), Provider = "", Inf = "", DriverVersion = "", ParentId = "" };
            string driver = ReadProperty(set, ref info, DriverKey);
            if (driver.Length > 0) {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\" + driver)) {
                    if (key != null) {
                        device.Provider = Convert.ToString(key.GetValue("ProviderName"));
                        device.Inf = Convert.ToString(key.GetValue("InfPath"));
                        device.DriverVersion = Convert.ToString(key.GetValue("DriverVersion"));
                    }
                }
            }

            if (CM_Get_DevNode_Status(out device.RawStatus, out device.Problem, info.DevInst, 0) != 0) {
                device.RawStatus = 0;
                device.Problem = uint.MaxValue;
            }
            using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\" + device.InstanceId)) {
                if (key != null) device.ConfigFlags = Convert.ToInt32(key.GetValue("ConfigFlags", 0));
            }

            device.Name = ReadProperty(set, ref info, FriendlyName);
            if (device.Name.Length == 0) device.Name = ReadProperty(set, ref info, Description);
            uint parent;
            if (CM_Get_Parent(out parent, info.DevInst, 0) == 0) {
                identifier.Clear();
                if (CM_Get_Device_ID(parent, identifier, (uint)identifier.Capacity, 0) == 0)
                    device.ParentId = identifier.ToString();
            }
            device.RebootRequired = device.Problem == 14 || (device.RawStatus & 0x100) != 0 || ReadRebootRequired(set, ref info);
            device.Disabled = device.Problem == 22 || (device.ConfigFlags & 1) != 0;
            device.Started = (device.RawStatus & 8) != 0;
            device.Service = ReadProperty(set, ref info, Service);
            device.HardwareIds = ReadProperty(set, ref info, HardwareIds).Split(NullSeparator, StringSplitOptions.RemoveEmptyEntries);
            return device;
        }

        private bool ReadRebootRequired(IntPtr set, ref DeviceInfo info)
        {
            PropertyKey key = RebootRequiredKey;
            uint type, needed;
            return SetupDiGetDeviceProperty(set, ref info, ref key, out type, propertyBytes, 1, out needed, 0)
                && type == 0x11 && needed == 1 && propertyBytes[0] != 0;
        }

        private string ReadProperty(IntPtr set, ref DeviceInfo info, uint property)
        {
            uint type, needed;
            while (!SetupDiGetDeviceRegistryProperty(set, ref info, property, out type, propertyBytes, (uint)propertyBytes.Length, out needed)) {
                int error = Marshal.GetLastWin32Error();
                if (error == InvalidData || error == FileNotFound) return "";
                if (error != InsufficientBuffer) throw new Win32Exception(error, "设备属性读取失败。");
                if (needed <= propertyBytes.Length || needed > MaximumPropertyBytes)
                    throw new InvalidDataException("设备属性数据异常，已停止扫描。");
                int capacity = Math.Max((int)needed, Math.Min(propertyBytes.Length * 2, MaximumPropertyBytes));
                propertyBytes = new byte[capacity];
            }
            if (needed > propertyBytes.Length) throw new InvalidDataException("设备属性数据异常，已停止扫描。");
            // RequiredSize counts bytes, including terminators. Keep embedded separators in REG_MULTI_SZ.
            return Encoding.Unicode.GetString(propertyBytes, 0, (int)needed).TrimEnd('\0');
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DeviceInfo
        {
            public uint Size;
            public Guid ClassGuid;
            public uint DevInst;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PropertyKey
        {
            public Guid FormatId;
            public uint PropertyId;
        }

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern IntPtr SetupDiCreateDeviceInfoList(IntPtr classGuid, IntPtr parent);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetupDiOpenDeviceInfo(IntPtr set, string id, IntPtr parent, uint flags, ref DeviceInfo info);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SetupDiGetClassDevs(IntPtr guid, string enumerator, IntPtr parent, uint flags);
        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiEnumDeviceInfo(IntPtr set, uint index, ref DeviceInfo data);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetupDiGetDeviceInstanceId(IntPtr set, ref DeviceInfo data, [Out] StringBuilder id, uint size, out uint needed);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetupDiGetDeviceRegistryProperty(IntPtr set, ref DeviceInfo data, uint property, out uint type, [Out] byte[] buffer, uint size, out uint needed);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiGetDevicePropertyW")]
        private static extern bool SetupDiGetDeviceProperty(IntPtr set, ref DeviceInfo data, ref PropertyKey key, out uint type, [Out] byte[] buffer, uint size, out uint needed, uint flags);
        [DllImport("setupapi.dll")]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, EntryPoint = "CM_Locate_DevNodeW")]
        private static extern uint CM_Locate_DevNode(out uint devInst, string deviceId, uint flags);
        [DllImport("cfgmgr32.dll")]
        private static extern uint CM_Get_DevNode_Status(out uint status, out uint problem, uint devInst, uint flags);
        [DllImport("cfgmgr32.dll")]
        private static extern uint CM_Get_Parent(out uint parent, uint devInst, uint flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, EntryPoint = "CM_Get_Device_IDW")]
        private static extern uint CM_Get_Device_ID(uint devInst, [Out] StringBuilder id, uint size, uint flags);
    }
}
