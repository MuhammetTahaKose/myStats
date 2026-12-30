; myStats kurulum dosyasının tarifi. Inno Setup derler, elle değil installer\build.ps1 ile çalıştırılır.
; Version ve SourceExe değerlerini o betik verir.

[Setup]
; Windows uygulamayı bu numarayla tanır. Değişirse yeni sürüm eskisinin üstüne değil yanına kurulur.
AppId={{8C0B4C0E-6C2B-4C43-9B0B-6E9E5D0F7A31}
AppName=myStats
AppVersion={#Version}
AppVerName=myStats {#Version}
AppPublisher=myStats
AppPublisherURL=https://github.com/MuhammetTahaKose/myStats
VersionInfoVersion={#Version}

; lowest: yalnızca bu kullanıcıya kurar, yönetici izni istemez. {autopf} o zaman %LOCALAPPDATA%\Programs olur.
PrivilegesRequired=lowest
DefaultDirName={autopf}\myStats
DisableDirPage=yes
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0

; Güncellerken açık olan uygulama önce kapatılır. Süren seans kaybolmaz, yeniden açılınca kaldığı yerden sürer.
CloseApplications=yes
RestartApplications=no

SetupIconFile=..\src\MyStats.App\Assets\app.ico
UninstallDisplayIcon={app}\myStats.exe
OutputBaseFilename=myStats-v{#Version}-kurulum
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[Messages]
ConfirmUninstall=%1 kaldırılsın mı?%n%nSeansların, görevlerin ve yedeklerin silinmez. Yeniden kurarsan kaldığın yerden devam edersin.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "{#SourceExe}"; DestDir: "{app}"; DestName: "myStats.exe"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\myStats"; Filename: "{app}\myStats.exe"
Name: "{autodesktop}\myStats"; Filename: "{app}\myStats.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\myStats.exe"; Description: "{cm:LaunchProgram,myStats}"; Flags: nowait postinstall skipifsilent

[Code]
const
  // SingleInstance.cs içindeki mutex adı ve AutoStart.cs içindeki liste.
  RunningMutex = 'Local\myStats';
  StartupKey = 'Software\Microsoft\Windows\CurrentVersion\Run';

// Açık program silinemez. Kullanıcı kapatana kadar sorulur, vazgeçerse kaldırma hiç başlamaz.
function InitializeUninstall(): Boolean;
begin
  Result := True;

  while Result and CheckForMutexes(RunningMutex) do
    Result := SuppressibleMsgBox(
      'myStats açık. Saatin yanındaki simgesinden çıkıp yeniden dene.',
      mbError, MB_RETRYCANCEL, IDCANCEL) = IDRETRY;
end;

// "Windows ile birlikte başla" kaydı kalırsa Windows her açılışta silinmiş dosyayı arardı.
// Kayıt başka bir klasördeki myStats.exe'yi gösteriyorsa dokunulmaz.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Command: String;
begin
  if (CurUninstallStep = usUninstall)
    and RegQueryStringValue(HKCU, StartupKey, 'myStats', Command)
    and (Pos(Lowercase(ExpandConstant('{app}\')), Lowercase(Command)) > 0) then
    RegDeleteValue(HKCU, StartupKey, 'myStats');
end;
