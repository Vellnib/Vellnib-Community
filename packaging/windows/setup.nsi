Unicode true
ManifestDPIAware true
RequestExecutionLevel user
SetCompressor /SOLID lzma
!include "MUI2.nsh"
!include "x64.nsh"
!define CLS "Software\Classes"
!define CAP "Software\VellnibCommunity\Capabilities"
!define PROG "VellnibCommunity.Markdown"
!include "LogicLib.nsh"
!define ARP "Software\Microsoft\Windows\CurrentVersion\Uninstall\VellnibCommunity"
!define WV "Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}"
Name "Vellnib Community"
OutFile "${OUT}\Vellnib-Community-${VER}-Setup-x64.exe"
InstallDir "$LOCALAPPDATA\Programs\VellnibCommunity"
InstallDirRegKey HKCU "${ARP}" "InstallLocation"
VIProductVersion "${VER}.0"
VIAddVersionKey "ProductName" "Vellnib Community"
VIAddVersionKey "ProductVersion" "${VER}"
VIAddVersionKey "FileVersion" "${VER}.0"
VIAddVersionKey "FileDescription" "Vellnib Community 安装程序"
VIAddVersionKey "LegalCopyright" "Vellnib Community"
!define MUI_ICON "${OUT}\checks\app.ico"
!define MUI_UNICON "${OUT}\checks\app.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "安装 Vellnib Community ${VER}"
!define MUI_WELCOMEPAGE_TEXT "在本机编辑 Markdown，随时切换排版与源码视图。$\r$\n$\r$\n安装程序会为当前用户创建桌面和开始菜单快捷方式。保留原有文件关联和个人设置。$\r$\n$\r$\n请先保存文档并退出正在运行的 Vellnib Community。"
!insertmacro MUI_PAGE_WELCOME
!define MUI_PAGE_CUSTOMFUNCTION_LEAVE CheckDir
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\VellnibCommunity.exe"
!define MUI_FINISHPAGE_RUN_TEXT "启动 Vellnib Community"
!define MUI_FINISHPAGE_TEXT "Vellnib Community 已安装，原有的 .md 打开方式保持不变。"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_UNPAGE_FINISH
!insertmacro MUI_LANGUAGE "SimpChinese"


Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_OK|MB_ICONSTOP "Vellnib Community 需要 64 位 Windows。" /SD IDOK
    SetErrorLevel 3
    Abort
  ${EndIf}
  SetRegView 64
  SetShellVarContext current
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 528040
    MessageBox MB_YESNO|MB_ICONEXCLAMATION "需要 .NET Framework 4.8。是否打开微软下载页？安装后请重新运行本安装程序。" /SD IDNO IDNO +2
    ExecShell "open" "https://dotnet.microsoft.com/download/dotnet-framework/net48"
    SetErrorLevel 4
    Abort
  ${EndIf}
  ReadRegStr $1 HKLM "Software\WOW6432Node\${WV}" "pv"
  ${If} $1 == ""
    ReadRegStr $1 HKCU "Software\${WV}" "pv"
  ${EndIf}
  ${If} $1 == ""
  ${OrIf} $1 == "0.0.0.0"
    MessageBox MB_YESNO|MB_ICONINFORMATION "尚未检测到 WebView2 运行时。Vellnib Community 启动时需要此组件。是否打开微软官方下载页？" /SD IDNO IDNO +2
    ExecShell "open" "https://developer.microsoft.com/microsoft-edge/webview2/"
  ${EndIf}
FunctionEnd

Function CheckDir
  ReadRegStr $0 HKCU "${ARP}" "InstallLocation"
  ${If} $0 != ""
    ${If} $0 != $INSTDIR
      MessageBox MB_OK|MB_ICONEXCLAMATION "已安装 Vellnib Community，请使用原目录 $0 或先卸载旧版。" /SD IDOK
      SetErrorLevel 5
      Abort
    ${EndIf}
  ${Else}
    IfFileExists "$INSTDIR\*.*" 0 +4
      MessageBox MB_OK|MB_ICONEXCLAMATION "请选择尚未创建的目录，避免覆盖已有文件。" /SD IDOK
      SetErrorLevel 6
      Abort
  ${EndIf}
FunctionEnd

Section "Vellnib Community"
  Call CheckDir
  SetOutPath "$INSTDIR"
  File /r "${OUT}\checks\app\*.*"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortCut "$DESKTOP\Vellnib Community.lnk" "$INSTDIR\VellnibCommunity.exe"
  CreateShortCut "$SMPROGRAMS\Vellnib Community.lnk" "$INSTDIR\VellnibCommunity.exe"
  WriteRegStr HKCU "${ARP}" "DisplayName" "Vellnib Community"
  WriteRegStr HKCU "${ARP}" "DisplayVersion" "${VER}"
  WriteRegStr HKCU "${ARP}" "Publisher" "Vellnib Community"
  WriteRegStr HKCU "${ARP}" "DisplayIcon" "$INSTDIR\VellnibCommunity.exe,0"
  WriteRegStr HKCU "${ARP}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${ARP}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${ARP}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${ARP}" "NoModify" 1
  WriteRegDWORD HKCU "${ARP}" "NoRepair" 1
  WriteRegDWORD HKCU "${ARP}" "EstimatedSize" ${SIZEKB}
  ; Register as an available Markdown handler. Retain the user's default application.
  WriteRegStr HKCU "${CLS}\${PROG}" "" "Markdown 文档"
  WriteRegStr HKCU "${CLS}\${PROG}\Application" "ApplicationName" "Vellnib Community"
  WriteRegStr HKCU "${CLS}\${PROG}\Application" "ApplicationIcon" "$INSTDIR\VellnibCommunity.exe,0"
  WriteRegStr HKCU "${CLS}\${PROG}\DefaultIcon" "" "$INSTDIR\VellnibCommunity.exe,0"
  WriteRegStr HKCU "${CLS}\${PROG}\shell\open\command" "" '"$INSTDIR\VellnibCommunity.exe" "%1"'
  WriteRegStr HKCU "${CLS}\.md\OpenWithProgids" "${PROG}" ""
  WriteRegStr HKCU "${CLS}\Applications\VellnibCommunity.exe" "FriendlyAppName" "Vellnib Community"
  WriteRegStr HKCU "${CLS}\Applications\VellnibCommunity.exe\SupportedTypes" ".md" ""
  WriteRegStr HKCU "${CLS}\Applications\VellnibCommunity.exe\shell\open\command" "" '"$INSTDIR\VellnibCommunity.exe" "%1"'
  WriteRegStr HKCU "${CAP}" "ApplicationName" "Vellnib Community"
  WriteRegStr HKCU "${CAP}" "ApplicationDescription" "本地 Markdown 编辑器"
  WriteRegStr HKCU "${CAP}" "ApplicationIcon" "$INSTDIR\VellnibCommunity.exe,0"
  WriteRegStr HKCU "${CAP}\FileAssociations" ".md" "${PROG}"
  WriteRegStr HKCU "Software\RegisteredApplications" "Vellnib Community" "${CAP}"
  System::Call 'shell32::SHChangeNotify(i 0x8000000,i 0,p 0,p 0)'
SectionEnd

Section "Uninstall"
  SetRegView 64
  SetShellVarContext current
  ReadRegStr $0 HKCU "${ARP}" "InstallLocation"
  ${If} $0 != $INSTDIR
    MessageBox MB_OK|MB_ICONSTOP "请从社区版安装目录运行卸载程序。" /SD IDOK
    SetErrorLevel 7
    Abort
  ${EndIf}
  ClearErrors
  Delete "$INSTDIR\VellnibCommunity.exe"
  IfFileExists "$INSTDIR\VellnibCommunity.exe" 0 +4
    MessageBox MB_OK|MB_ICONSTOP "请先保存文档并关闭 Vellnib Community。" /SD IDOK
    SetErrorLevel 8
    Abort
  !include "${OUT}\checks\installer\remove-community.nsh"
  DeleteRegValue HKCU "${CLS}\.md\OpenWithProgids" "${PROG}"
  DeleteRegKey HKCU "${CLS}\${PROG}"
  DeleteRegValue HKCU "Software\RegisteredApplications" "Vellnib Community"
  DeleteRegKey HKCU "${CAP}"
  DeleteRegKey /ifempty HKCU "Software\VellnibCommunity"
  DeleteRegKey HKCU "${CLS}\Applications\VellnibCommunity.exe"
  DeleteRegKey HKCU "${ARP}"
  Delete "$DESKTOP\Vellnib Community.lnk"
  Delete "$SMPROGRAMS\Vellnib Community.lnk"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  System::Call 'shell32::SHChangeNotify(i 0x8000000,i 0,p 0,p 0)'
SectionEnd
