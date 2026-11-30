#define AppName "远控驱动开关"
#define AppFile AppName + ".exe"
#define RuntimeName "NDP48-x86-x64-AllOS-ENU.exe"

[Setup]
AppId=RemoteDriverSwitch
AppName={#AppName}
AppVersion={#AppVersion}
VersionInfoVersion={#FileVersion}
VersionInfoDescription={#AppName}离线安装包
DefaultDirName={commonpf64}\RemoteDriverSwitch
UsePreviousAppDir=no
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=admin
MinVersion=10.0.19041
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
AppMutex=Global\RemoteDriverSwitch.Ui.v2,Global\RemoteDriverSwitch.ApplyUpdate.v1
SetupMutex=RemoteDriverSwitch.OfflineSetup
CloseApplications=no
RestartApplications=no
UninstallDisplayIcon={app}\{#AppFile}
SetupIconFile={#AppIcon}
OutputDir={#OutputDir}
OutputBaseFilename=RemoteDriverSwitch-v{#AppVersion}-Windows-x64-Offline-Setup
WizardStyle=modern
Compression=lzma2
SolidCompression=no

[Languages]
Name: "zh"; MessagesFile: "{#ChineseMessages}"

[Messages]
SetupAppRunningError=远控驱动开关正在运行或更新。请等待更新完成，从托盘菜单选择“退出”，然后单击“确定”继续安装。
UninstallAppRunningError=请从远控驱动开关的托盘菜单选择“退出”，然后单击“确定”继续卸载。

[Files]
Source: "{#RuntimeFile}"; Flags: dontcopy nocompression
Source: "{#AppExe}"; DestDir: "{app}"; Flags: replacesameversion

[Icons]
Name: "{commonprograms}\{#AppName}"; Filename: "{app}\{#AppFile}"

[Code]
var
  RuntimeNeedsRestart: Boolean;

function RuntimeReady: Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM64, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release);
  if Result then
    Result := (Release >= 528040) and
      FileExists(ExpandConstant('{win}\Microsoft.NET\Framework64\v4.0.30319\clr.dll')) and
      FileExists(ExpandConstant('{win}\Microsoft.NET\Framework64\v4.0.30319\mscorlib.dll'));
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Existing, Package: String;
  MajorMinor, BuildRevision: Cardinal;
  ExitCode: Integer;
begin
  Result := '';
  if CompareText(ExpandConstant('{app}'), ExpandConstant('{commonpf64}\RemoteDriverSwitch')) <> 0 then begin
    Result := '请使用默认安装目录。';
    Exit;
  end;
  Existing := ExpandConstant('{app}\{#AppFile}');
  if FileExists(Existing) then begin
    if not GetVersionNumbers(Existing, MajorMinor, BuildRevision) then begin
      Result := '无法识别安装目录中现有程序的版本。请核对文件后重试。';
      Exit;
    end;
    if (MajorMinor > {#VersionMS}) or ((MajorMinor = {#VersionMS}) and (BuildRevision > {#VersionLS})) then begin
      Result := '已安装的远控驱动开关版本较新。请退出本安装包。';
      Exit;
    end;
  end;
  if RuntimeReady then Exit;

  WizardForm.PreparingLabel.Caption := '正在安装 Microsoft .NET Framework 4.8，请稍候…';
  ExtractTemporaryFile('{#RuntimeName}');
  Package := ExpandConstant('{tmp}\{#RuntimeName}');
  if CompareText(GetSHA256OfFile(Package), '{#RuntimeHash}') <> 0 then begin
    Result := 'Microsoft .NET Framework 离线文件校验失败。请重新获取安装包。';
    Exit;
  end;
  if not Exec(Package, '/passive /norestart', '', SW_SHOW, ewWaitUntilTerminated, ExitCode) then begin
    Result := '无法启动 Microsoft .NET Framework 安装程序：' + SysErrorMessage(ExitCode);
    Exit;
  end;
  case ExitCode of
    0:
      if not RuntimeReady then
        Result := 'Windows 中的 .NET Framework 4.8 组件仍不完整。请通过 Windows Update 或系统组件修复功能修复后重试。';
    1641, 3010:
      RuntimeNeedsRestart := True;
    1602:
      Result := '已取消 .NET Framework 安装。要继续安装远控驱动开关，请重新运行安装包。';
  else
    Result := Format('Microsoft .NET Framework 安装失败（代码 %d）。请先通过 Windows Update 修复系统组件，再重新运行安装包。', [ExitCode]);
  end;
end;

function NeedRestart: Boolean;
begin
  Result := RuntimeNeedsRestart;
end;
