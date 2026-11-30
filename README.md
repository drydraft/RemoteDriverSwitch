# 远控驱动开关

在 Windows 上排查远控虚拟键鼠对游戏输入的影响。切到游戏模式会暂时停用 UU 远程、ToDesk 和向日葵已适配的设备、驱动、服务及登录启动项，切回远控模式会按本机备份恢复。

**[下载 Windows x64 版](https://github.com/drydraft/RemoteDriverSwitch/releases/latest)** · [使用说明](./使用说明.md) · [版本记录](https://github.com/drydraft/RemoteDriverSwitch/releases)

![远控驱动开关主窗口，使用模拟数据展示三款远控软件、驱动组件和模式切换操作](./docs/images/main-window.png)

## 开始使用

支持 Windows 10 2004（内部版本 19041）及以上的 x64 系统和 Windows 11 x64。需要 .NET Framework 4.8 或更高版本，以及管理员权限。

1. 已有 .NET Framework 4.8 或更高版本的电脑，可解压便携 ZIP 后运行 `远控驱动开关.exe`。需要一并安装运行库时，选择含微软官方运行库的离线安装包。
2. 保存正在编辑的文件，在能直接操作电脑时选择「禁用并重启（游戏）」。现有远控连接会中断。重启后登录同一 Windows 账户，等待工具自动核验。
3. 需要重新使用远控时，选择「恢复并重启（远控）」。原先停用的设备和服务会按切换前的设置恢复。

客户端进程、远控服务和驱动分别显示状态。登录启动项覆盖当前用户和本机注册表中能确认属于这三款软件的 `Run` 项。更多识别规则、重启后仍显示运行中的排查方法和旧版升级步骤见[使用说明](./使用说明.md)。

## 从源码构建

在仓库根目录打开 PowerShell。构建脚本使用 Windows 自带的 .NET Framework 编译器，生成的便携程序位于 `dist\远控驱动开关.exe`。测试使用模拟设备和服务。

```powershell
.\build.ps1
.\build\RemoteDriverSwitch.Tests.exe
```

生成离线安装包时，先完成上面的构建，再运行 `.\build-installer.ps1`。首次打包需要联网下载依赖，脚本会校验依赖文件的 SHA-256。

[MIT 许可证](./LICENSE)
