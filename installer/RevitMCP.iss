; Revit MCP Plugin installer. Built in CI after the AddIn folders and the bundled server are in place:
;   ISCC.exe /DAppVersion=2.3.0 installer\RevitMCP.iss
; Installs per user (no admin) into %APPDATA%\Autodesk\Revit\Addins\<year> for each installed Revit.
; Silent test install without Revit present: RevitMCP-Setup.exe /VERYSILENT /FORCE=1

#ifndef AppVersion
  #define AppVersion "0.0.0-dev"
#endif
#define Bin "..\plugin\bin"

[Setup]
AppId={{6C1F3E0A-8E1B-4C5D-9B7A-2F4D6A9E3B21}
AppName=Revit MCP Plugin
AppVersion={#AppVersion}
AppPublisher=ikfalukfi
AppPublisherURL=https://github.com/ikfalukfi/Revit-MCP
DefaultDirName={localappdata}\RevitMCP
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\release-assets
OutputBaseFilename=RevitMCP-Setup-{#AppVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName=Revit MCP Plugin
CloseApplications=no

[Types]
Name: "auto"; Description: "All installed Revit versions"
Name: "custom"; Description: "Choose versions"; Flags: iscustom

[Components]
Name: "r2023"; Description: "Revit 2023"; Types: auto; Check: RevitFound('2023')
Name: "r2024"; Description: "Revit 2024"; Types: auto; Check: RevitFound('2024')
Name: "r2025"; Description: "Revit 2025"; Types: auto; Check: RevitFound('2025')
Name: "r2026"; Description: "Revit 2026"; Types: auto; Check: RevitFound('2026')
Name: "r2027"; Description: "Revit 2027"; Types: auto; Check: RevitFound('2027')

[InstallDelete]
; Old plugin files of another build would be loaded next to the new ones
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2023\revit_mcp_plugin"; Components: r2023
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2024\revit_mcp_plugin"; Components: r2024
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2025\revit_mcp_plugin"; Components: r2025
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2026\revit_mcp_plugin"; Components: r2026
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2027\revit_mcp_plugin"; Components: r2027

[Files]
Source: "{#Bin}\AddIn 2023 Release R23\*"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2023"; Excludes: "*.bat,\scripts"; Flags: recursesubdirs createallsubdirs ignoreversion skipifsourcedoesntexist; Components: r2023
Source: "{#Bin}\AddIn 2024 Release R24\*"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2024"; Excludes: "*.bat,\scripts"; Flags: recursesubdirs createallsubdirs ignoreversion skipifsourcedoesntexist; Components: r2024
Source: "{#Bin}\AddIn 2025 Release R25\*"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2025"; Excludes: "*.bat,\scripts"; Flags: recursesubdirs createallsubdirs ignoreversion skipifsourcedoesntexist; Components: r2025
Source: "{#Bin}\AddIn 2026 Release R26\*"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2026"; Excludes: "*.bat,\scripts"; Flags: recursesubdirs createallsubdirs ignoreversion skipifsourcedoesntexist; Components: r2026
Source: "{#Bin}\AddIn 2027 Release R27\*"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2027"; Excludes: "*.bat,\scripts"; Flags: recursesubdirs createallsubdirs ignoreversion skipifsourcedoesntexist; Components: r2027
Source: "configure-claude.ps1"; DestDir: "{app}"; Flags: ignoreversion

[UninstallDelete]
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2023\revit_mcp_plugin"; Components: r2023
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2024\revit_mcp_plugin"; Components: r2024
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2025\revit_mcp_plugin"; Components: r2025
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2026\revit_mcp_plugin"; Components: r2026
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2027\revit_mcp_plugin"; Components: r2027

[Run]
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\configure-claude.ps1"" -AddinsRoot ""{userappdata}\Autodesk\Revit\Addins"""; StatusMsg: "Configuring Claude Desktop..."; Flags: runhidden waituntilterminated

[Messages]
FinishedLabel=The plugin is installed. Restart Claude Desktop, then open Revit: the MCP server starts by itself.

[Code]
function Forced: Boolean;
begin
  Result := ExpandConstant('{param:FORCE|0}') = '1';
end;

function RevitFound(Year: String): Boolean;
begin
  Result := Forced or DirExists(ExpandConstant('{commonpf64}\Autodesk\Revit ') + Year)
    or RegKeyExists(HKLM64, 'SOFTWARE\Autodesk\Revit\Autodesk Revit ' + Year);
end;

function InitializeSetup: Boolean;
begin
  Result := RevitFound('2023') or RevitFound('2024') or RevitFound('2025')
    or RevitFound('2026') or RevitFound('2027');
  if not Result then
    MsgBox('No Revit 2023-2027 found on this computer.', mbError, MB_OK);
end;

function RevitRunning: Boolean;
var
  Locator, Service, Procs: Variant;
begin
  Result := False;
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    Procs := Service.ExecQuery('SELECT ProcessId FROM Win32_Process WHERE Name = ''Revit.exe''');
    Result := Procs.Count > 0;
  except
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  // Revit locks the plugin DLLs while it runs
  while RevitRunning do
    if WizardSilent or (MsgBox('Close Revit first, then press OK. Press Cancel to stop.',
                               mbError, MB_OKCANCEL) = IDCANCEL) then
    begin
      Result := 'Revit is running. Close Revit and run the installer again.';
      Exit;
    end;
end;
