; SigConvert NSIS 安装脚本（NSIS 3.x，Unicode）
;
; 按用户安装（RequestExecutionLevel user，无需管理员）：默认装入
; %LOCALAPPDATA%\Programs\SigConvert。内置自更新器会就地替换 SigConvert.exe，
; 安装目录必须对当前用户可写。
;
; 由 scripts/build-installer.ps1 调用，通过 /D 传入：
;   VERSION / VERSION4 / SRC_EXE / SRC_NOTICE / ICON_FILE / OUTFILE
; 本文件必须保存为 UTF-8 with BOM，否则 makensis 按 ANSI 解析中文会乱码。

Unicode true
ManifestDPIAware true

!ifndef VERSION
  !define VERSION "0.0.0"
!endif
!ifndef VERSION4
  !define VERSION4 "${VERSION}.0"
!endif
!ifndef SRC_EXE
  !define SRC_EXE "..\publish\win-x64\SigConvert.exe"
!endif
!ifndef SRC_NOTICE
  !define SRC_NOTICE "..\publish\win-x64\NOTICE"
!endif
!ifndef ICON_FILE
  !define ICON_FILE "..\SigConvert\Resources\icon.ico"
!endif
!ifndef OUTFILE
  !define OUTFILE "..\publish\installer\SigConvert-Setup-${VERSION}-win-x64.exe"
!endif

!include "MUI2.nsh"

!define APP_NAME "SigConvert"
!define APP_DISPLAY_NAME "燧岚格式转换"
!define APP_EXE "SigConvert.exe"
!define UNINST_EXE "uninstall.exe"
!define UNINST_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_NAME}"
!define SHORTCUT_DESC "SigConvert 燧岚格式转换：批量转换图片格式"

Name "${APP_DISPLAY_NAME}"
OutFile "${OUTFILE}"
BrandingText "${APP_DISPLAY_NAME} ${VERSION}"
InstallDir "$LOCALAPPDATA\Programs\${APP_NAME}"
InstallDirRegKey HKCU "${UNINST_KEY}" "InstallLocation"
RequestExecutionLevel user
ShowInstDetails nevershow
ShowUninstDetails nevershow

VIProductVersion "${VERSION4}"
VIAddVersionKey "ProductName" "${APP_NAME}"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "FileDescription" "${APP_DISPLAY_NAME} 安装程序"
VIAddVersionKey "CompanyName" "燧岚 (FNSoftware)"
VIAddVersionKey "LegalCopyright" "Copyright (c) 2026 pengcunfu"

; ---------- 界面 ----------
!define MUI_ICON "${ICON_FILE}"
!define MUI_UNICON "${ICON_FILE}"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "安装 ${APP_DISPLAY_NAME} ${VERSION}"
!define MUI_WELCOMEPAGE_TEXT "${APP_DISPLAY_NAME}（SigConvert）是 Windows 上的图像格式批量转换工具：支持 PNG / JPG / WebP / BMP / GIF / TIFF / ICO 互转、质量调节与尺寸限制。$\r$\n$\r$\n安装到当前用户目录，无需管理员权限；设置与日志保存在「文档\FNSoftware\SigConvert」。$\r$\n$\r$\n点击「下一步」继续。"
!define MUI_FINISHPAGE_TITLE "${APP_DISPLAY_NAME} 安装完成"
!define MUI_FINISHPAGE_TEXT "${APP_DISPLAY_NAME} ${VERSION} 已安装到你的电脑。$\r$\n$\r$\n启动后选择图片、目标格式与输出目录即可开始批量转换。"
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "立即运行 ${APP_DISPLAY_NAME}"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "SimpChinese"

; ---------- 组件说明 ----------
LangString DESC_SecMain ${LANG_SIMPCHINESE} "主程序、开始菜单快捷方式与卸载程序。"
LangString DESC_SecDesktop ${LANG_SIMPCHINESE} "在桌面创建 ${APP_DISPLAY_NAME} 快捷方式。"

; ---------- 安装段 ----------
Section "主程序" SecMain
  SectionIn RO
  SetShellVarContext current

  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM ${APP_EXE} /F'
  Pop $0
  Sleep 500

  SetOutPath "$INSTDIR"
  File "/oname=${APP_EXE}" "${SRC_EXE}"
  File "/oname=NOTICE" "${SRC_NOTICE}"
  WriteUninstaller "$INSTDIR\${UNINST_EXE}"

  Delete "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_NAME}\卸载 ${APP_NAME}.lnk"
  RMDir "$SMPROGRAMS\${APP_NAME}"
  Delete "$DESKTOP\${APP_NAME}.lnk"

  CreateDirectory "$SMPROGRAMS\${APP_DISPLAY_NAME}"
  CreateShortcut "$SMPROGRAMS\${APP_DISPLAY_NAME}\${APP_DISPLAY_NAME}.lnk" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE}" 0 SW_SHOWNORMAL "" "${SHORTCUT_DESC}"
  CreateShortcut "$SMPROGRAMS\${APP_DISPLAY_NAME}\卸载 ${APP_DISPLAY_NAME}.lnk" "$INSTDIR\${UNINST_EXE}"

  WriteRegStr HKCU "${UNINST_KEY}" "DisplayName" "${APP_DISPLAY_NAME}"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINST_KEY}" "Publisher" "燧岚 (FNSoftware)"
  WriteRegStr HKCU "${UNINST_KEY}" "Comments" "SigConvert 图像格式批量转换工具"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayIcon" "$INSTDIR\${APP_EXE}"
  WriteRegStr HKCU "${UNINST_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINST_KEY}" "UninstallString" '"$INSTDIR\${UNINST_EXE}"'
  WriteRegStr HKCU "${UNINST_KEY}" "QuietUninstallString" '"$INSTDIR\${UNINST_EXE}" /S'
  WriteRegDWORD HKCU "${UNINST_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINST_KEY}" "NoRepair" 1
SectionEnd

Section "桌面快捷方式" SecDesktop
  SetShellVarContext current
  CreateShortcut "$DESKTOP\${APP_DISPLAY_NAME}.lnk" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE}" 0 SW_SHOWNORMAL "" "${SHORTCUT_DESC}"
SectionEnd

!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
  !insertmacro MUI_DESCRIPTION_TEXT ${SecMain} $(DESC_SecMain)
  !insertmacro MUI_DESCRIPTION_TEXT ${SecDesktop} $(DESC_SecDesktop)
!insertmacro MUI_FUNCTION_DESCRIPTION_END

; ---------- 卸载段 ----------
Section "Uninstall"
  SetShellVarContext current

  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM ${APP_EXE} /F'
  Pop $0
  Sleep 500

  Delete "$INSTDIR\${APP_EXE}.bak"
  Delete "$INSTDIR\${APP_EXE}.rollback"
  Delete "$INSTDIR\.update_ok"
  Delete "$INSTDIR\${APP_EXE}"
  Delete "$INSTDIR\NOTICE"

  Delete "$DESKTOP\${APP_DISPLAY_NAME}.lnk"
  Delete "$DESKTOP\${APP_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_DISPLAY_NAME}\${APP_DISPLAY_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_DISPLAY_NAME}\卸载 ${APP_DISPLAY_NAME}.lnk"
  RMDir "$SMPROGRAMS\${APP_DISPLAY_NAME}"
  Delete "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_NAME}\卸载 ${APP_NAME}.lnk"
  RMDir "$SMPROGRAMS\${APP_NAME}"

  DeleteRegKey HKCU "${UNINST_KEY}"

  Delete "$INSTDIR\${UNINST_EXE}"
  RMDir "$INSTDIR"

  MessageBox MB_YESNO|MB_ICONQUESTION "是否同时删除用户数据（设置、缓存与日志）？$\r$\n$\r$\n位置：$DOCUMENTS\FNSoftware\SigConvert$\r$\n选择「否」将保留数据，以后重新安装可继续使用。" /SD IDNO IDNO KeepData
  RMDir /r "$DOCUMENTS\FNSoftware\SigConvert"
  KeepData:
SectionEnd
