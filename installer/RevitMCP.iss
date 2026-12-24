; Revit MCP - Windows installer (Inno Setup 6)
;
; Build (from the repository root, after the CI staging step has filled dist\addins):
;   ISCC.exe /DAppVersion=2.3.0 installer\RevitMCP.iss
;
; Expected layout:
;   dist\addins\<year>\mcp-servers-for-revit.addin    one folder per Revit version that was built
;   dist\addins\<year>\revit_mcp_plugin\...         plugin and command set
;   dist\server\...                                  MCP server + portable node.exe, the same for every version
;
; The installer is per-user (no admin rights): add-ins go to
; %APPDATA%\Autodesk\Revit\Addins\<year>, the uninstaller and tools to
; %LOCALAPPDATA%\Programs\Revit MCP.

#ifndef AppVersion
  #define AppVersion "0.0.0-dev"
#endif

#define AppName      "Revit MCP"
#define AppPublisher "Sisymphus"
#define AppUrl       "https://github.com/Sisymphus/Revit-MCP"
#define AddinRoot    "..\dist\addins"
#define ServerRoot   "..\dist\server"

[Setup]
AppId={{237CC6A2-E663-498B-B44B-F2BD23ACF3E8}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
VersionInfoVersion={#Copy(AppVersion, 1, Pos("-", AppVersion + "-") - 1)}
DefaultDirName={localappdata}\Programs\{#AppName}
DefaultGroupName={#AppName}
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\dist
OutputBaseFilename=RevitMCP-Setup-{#AppVersion}
SetupIconFile=RevitMCP.ico
UninstallDisplayIcon={app}\RevitMCP.ico
LicenseFile=..\LICENSE
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Types]
Name: "custom"; Description: "Selected Revit versions"; Flags: iscustom

[Components]
#if DirExists(AddinRoot + "\2023")
Name: "revit2023"; Description: "Revit 2023"
#endif
#if DirExists(AddinRoot + "\2024")
Name: "revit2024"; Description: "Revit 2024"
#endif
#if DirExists(AddinRoot + "\2025")
Name: "revit2025"; Description: "Revit 2025"
#endif
#if DirExists(AddinRoot + "\2026")
Name: "revit2026"; Description: "Revit 2026"
#endif
#if DirExists(AddinRoot + "\2027")
Name: "revit2027"; Description: "Revit 2027"
#endif

[Files]
; The server files have one source for all Revit versions, so the installer stores them only once.
#if DirExists(AddinRoot + "\2023")
Source: "{#AddinRoot}\2023\*"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2023"; Components: revit2023; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#ServerRoot}\*"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2023\revit_mcp_plugin\Commands\RevitMCPCommandSet\server"; Components: revit2023; Flags: ignoreversion recursesubdirs createallsubdirs
#endif
#if DirExists(AddinRoot + "\2024")
Source: "{#AddinRoot}\2024\*"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2024"; Components: revit2024; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#ServerRoot}\*"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2024\revit_mcp_plugin\Commands\RevitMCPCommandSet\server"; Components: revit2024; Flags: ignoreversion recursesubdirs createallsubdirs
#endif
#if DirExists(AddinRoot + "\2025")
Source: "{#AddinRoot}\2025\*"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2025"; Components: revit2025; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#ServerRoot}\*"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2025\revit_mcp_plugin\Commands\RevitMCPCommandSet\server"; Components: revit2025; Flags: ignoreversion recursesubdirs createallsubdirs
#endif
#if DirExists(AddinRoot + "\2026")
Source: "{#AddinRoot}\2026\*"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2026"; Components: revit2026; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#ServerRoot}\*"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2026\revit_mcp_plugin\Commands\RevitMCPCommandSet\server"; Components: revit2026; Flags: ignoreversion recursesubdirs createallsubdirs
#endif
#if DirExists(AddinRoot + "\2027")
Source: "{#AddinRoot}\2027\*"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2027"; Components: revit2027; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#ServerRoot}\*"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2027\revit_mcp_plugin\Commands\RevitMCPCommandSet\server"; Components: revit2027; Flags: ignoreversion recursesubdirs createallsubdirs
#endif
; Troubleshooting scripts
Source: "..\scripts\common.ps1";   DestDir: "{app}\tools"; Flags: ignoreversion
Source: "..\scripts\diagnose.ps1"; DestDir: "{app}\tools"; Flags: ignoreversion
Source: "..\scripts\fix-mcp.ps1";  DestDir: "{app}\tools"; Flags: ignoreversion
Source: "RevitMCP.ico";            DestDir: "{app}";       Flags: ignoreversion

[Icons]
Name: "{group}\Revit MCP Diagnostics"; Filename: "powershell.exe"; Parameters: "-NoExit -ExecutionPolicy Bypass -File ""{app}\tools\diagnose.ps1"""; IconFilename: "{app}\RevitMCP.ico"
Name: "{group}\Uninstall Revit MCP";   Filename: "{uninstallexe}"

[UninstallDelete]
; Removes only this plugin's files; other add-ins in the same folders are untouched.
#if DirExists(AddinRoot + "\2023")
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2023\revit_mcp_plugin"; Components: revit2023
#endif
#if DirExists(AddinRoot + "\2024")
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2024\revit_mcp_plugin"; Components: revit2024
#endif
#if DirExists(AddinRoot + "\2025")
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2025\revit_mcp_plugin"; Components: revit2025
#endif
#if DirExists(AddinRoot + "\2026")
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2026\revit_mcp_plugin"; Components: revit2026
#endif
#if DirExists(AddinRoot + "\2027")
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2027\revit_mcp_plugin"; Components: revit2027
#endif

[Messages]
SelectComponentsDesc=Which Revit versions should get the plugin?
SelectComponentsLabel2=Revit versions found on this computer are already selected. Close Revit before you continue.

[Code]
function RevitInstalled(Year: String): Boolean;
begin
  Result := RegKeyExists(HKLM, 'SOFTWARE\Autodesk\Revit\Autodesk Revit ' + Year)
    or DirExists(ExpandConstant('{commonpf64}\Autodesk\Revit ') + Year);
end;

function IsRevitRunning(): Boolean;
var
  ResultCode: Integer;
begin
  // tasklist | find exits with 0 when Revit.exe is in the process list
  Result := Exec(ExpandConstant('{cmd}'), '/C tasklist /FI "IMAGENAME eq Revit.exe" | find /I "Revit.exe" >nul',
    '', SW_HIDE, ewWaitUntilTerminated, ResultCode) and (ResultCode = 0);
end;

procedure InitializeWizard();
var
  Year: Integer;
begin
  // Preselect every Revit version that is installed; the user can still change the list.
  for Year := 2023 to 2027 do
    if RevitInstalled(IntToStr(Year)) then
      WizardSelectComponents('revit' + IntToStr(Year));
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID = wpSelectComponents then
  begin
    if WizardSelectedComponents(False) = '' then
    begin
      MsgBox('Select at least one Revit version.', mbError, MB_OK);
      Result := False;
    end;
  end;
  if (CurPageID = wpReady) and IsRevitRunning() then
  begin
    // Revit locks the plugin DLLs while it runs
    MsgBox('Revit is running. Close Revit, then click Install again.', mbError, MB_OK);
    Result := False;
  end;
end;
