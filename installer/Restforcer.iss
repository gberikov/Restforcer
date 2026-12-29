; Built by .github/workflows/release.yml, which passes /DVersion and /DArch (x64 or arm64) and puts the app into artifacts\app
#if !Defined(Version) || !Defined(Arch)
  #error Run it as: iscc /DVersion=0.1.0 /DArch=x64 installer\Restforcer.iss
#endif

; Languages the installed Inno Setup doesn't have fall back to English
#define Lang(str Code, str File) \
  FileExists(CompilerPath + "Languages\" + File + ".isl") \
    ? "Name: """ + Code + """; MessagesFile: ""compiler:Languages\" + File + ".isl""" : ""

[Setup]
; Never change the ID: updates find the installed copy by it
AppId={{5B0D3C0E-7C52-4A0B-9E0B-6B6F0C1F7A41}
AppName=Restforcer
AppVersion={#Version}
AppVerName=Restforcer {#Version}
AppPublisher=Gany Berikov
AppPublisherURL=https://github.com/gberikov/Restforcer
VersionInfoVersion={#Version}
; For the current user, without administrator rights
PrivilegesRequired=lowest
DefaultDirName={autopf}\Restforcer
DisableProgramGroupPage=yes
DisableDirPage=yes
ArchitecturesAllowed={#Arch == "x64" ? "x64compatible" : Arch}
ArchitecturesInstallIn64BitMode={#Arch == "x64" ? "x64compatible" : Arch}
MinVersion=10.0
; Neither an update nor removal is a way out of a break: the app has to quit first
AppMutex=Restforcer.Running
CloseApplications=no
SourceDir=..
OutputDir=artifacts
OutputBaseFilename=Restforcer-{#Version}-setup-{#Arch}
LicenseFile=LICENSE
SetupIconFile=src\Restforcer\app.ico
UninstallDisplayIcon={app}\Restforcer.exe
WizardStyle=modern
SolidCompression=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
{#Lang("ar", "Arabic")}
{#Lang("de", "German")}
{#Lang("es", "Spanish")}
{#Lang("fr", "French")}
{#Lang("it", "Italian")}
{#Lang("ja", "Japanese")}
{#Lang("ko", "Korean")}
{#Lang("nl", "Dutch")}
{#Lang("pl", "Polish")}
{#Lang("pt", "BrazilianPortuguese")}
{#Lang("ru", "Russian")}
{#Lang("tr", "Turkish")}
{#Lang("uk", "Ukrainian")}
{#Lang("zhhans", "ChineseSimplified")}
{#Lang("zhhant", "ChineseTraditional")}

[Files]
Source: "artifacts\app\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{autoprograms}\Restforcer"; Filename: "{app}\Restforcer.exe"

[Registry]
; The app writes this value itself at every start
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Restforcer"; Flags: dontcreatekey uninsdeletevalue

[Run]
Filename: "{app}\Restforcer.exe"; Description: "{cm:LaunchProgram,Restforcer}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{userappdata}\Restforcer"