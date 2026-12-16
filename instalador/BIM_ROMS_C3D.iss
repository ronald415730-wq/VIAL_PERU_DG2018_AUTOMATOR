; =====================================================================================
;  Instalador .exe de BIM_ROMS_C3D (opcional) - Inno Setup 6  (https://jrsoftware.org)
;  1. Ejecute primero instalador/empaquetar.sh (o copie la carpeta BIM_ROMS_C3D.bundle
;     a instalador\salida\BIM_ROMS_C3D.bundle).
;  2. Abra este archivo en Inno Setup en Windows y pulse "Compile".
;  Resultado: instalador\salida\Instalar_BIM_ROMS_C3D.exe (no requiere administrador).
; =====================================================================================
#define AppName "BIM_ROMS_C3D"
#define AppVersion "1.3.0"

[Setup]
AppId={{D51AAD31-93EE-469C-9C79-63FE913ECA66}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=BIM_ROMS · Ing. Ronald Muro Sandoval
DefaultDirName={userappdata}\Autodesk\ApplicationPlugins\BIM_ROMS_C3D.bundle
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=salida
OutputBaseFilename=Instalar_BIM_ROMS_C3D
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
UninstallDisplayName=BIM_ROMS para AutoCAD y Civil 3D 2024-2027

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Files]
Source: "salida\BIM_ROMS_C3D.bundle\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Messages]
spanish.FinishedLabel=BIM_ROMS quedó instalado. Abra AutoCAD o Civil 3D 2024-2027: verá las pestañas BIM_ROMS Topografía y (en Civil 3D) BIM_ROMS_C3D.
