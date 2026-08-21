; FastPlayer 安装脚本（Inno Setup 6/7 均可编译）
; 用法：.opencode-downloads\tools\innosetup\ISCC.exe "E:\DIY\player\build\setup.iss"
; 前置：先 dotnet build -c Release（打包 bin\Release\net8.0-windows）

#define MyAppName "FastPlayer"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "FastPlayer"
#define MyAppExeName "FastPlayer.App.exe"
#define OutputDir "E:\DIY\player\build\output"

[Setup]
AppId={{8E1F4A2C-5B3D-4A6E-9C2D-7F5A1E0B8C3D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={userpf}\FastPlayer
DefaultGroupName=FastPlayer
OutputDir={#OutputDir}
OutputBaseFilename=FastPlayerSetup
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
SetupIconFile=E:\DIY\player\src\FastPlayer.App\Assets.ico
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "chinesesimplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "E:\DIY\player\src\FastPlayer.App\bin\Release\net8.0-windows\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\卸载 {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Classes\FastPlayerVideo"; ValueType: string; ValueName: ""; ValueData: "FastPlayer 视频文件"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\FastPlayerVideo\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" ""%1"""; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\.mp4"; ValueType: string; ValueName: ""; ValueData: "FastPlayerVideo"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\.mkv"; ValueType: string; ValueName: ""; ValueData: "FastPlayerVideo"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\.avi"; ValueType: string; ValueName: ""; ValueData: "FastPlayerVideo"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\.flv"; ValueType: string; ValueName: ""; ValueData: "FastPlayerVideo"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\.ts"; ValueType: string; ValueName: ""; ValueData: "FastPlayerVideo"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\.webm"; ValueType: string; ValueName: ""; ValueData: "FastPlayerVideo"; Flags: uninsdeletekey

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
