; Instalador do Atendimento de Portaria – Diário de Atendimento (Inno Setup 6)
; Gere com build.bat (ou abra este arquivo no Inno Setup e clique em Compilar).

[Setup]
AppName=Atendimento de Portaria – Diário de Atendimento
AppVersion=3.0.0
DefaultDirName={localappdata}\AtendimentoPortaria
DefaultGroupName=Atendimento de Portaria
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=dist
OutputBaseFilename=Instalador_AtendimentoPortaria_v3
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\AtendimentoPortaria.exe

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "Criar atalho na Área de Trabalho"; GroupDescription: "Atalhos:"

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Atendimento de Portaria"; Filename: "{app}\AtendimentoPortaria.exe"
Name: "{autodesktop}\Atendimento de Portaria"; Filename: "{app}\AtendimentoPortaria.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\AtendimentoPortaria.exe"; Description: "Abrir o programa agora"; Flags: nowait postinstall skipifsilent
