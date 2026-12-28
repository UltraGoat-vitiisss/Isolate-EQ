Unicode true
!include "MUI2.nsh"
!include "x64.nsh"
!include "Sections.nsh"
!ifndef APP_SOURCE
 !define APP_SOURCE "..\dist\windows-x64"
!endif
!ifndef OUTFILE
 !define OUTFILE "..\dist\IsolateEQ-Setup-0.4.0-beta.4-x64.exe"
!endif
Name "Isolate EQ 0.4.0-beta.4"
OutFile "${OUTFILE}"
InstallDir "$LOCALAPPDATA\Programs\Isolate EQ"
RequestExecutionLevel user
SetCompressor /SOLID lzma
SetCompressorDictSize 32
VIProductVersion "0.4.0.4"
VIAddVersionKey /LANG=1033 "ProductName" "Isolate EQ"
VIAddVersionKey /LANG=1033 "CompanyName" "UltraGoat-vitiisss"
VIAddVersionKey /LANG=1033 "FileDescription" "Isolate EQ Setup (beta)"
VIAddVersionKey /LANG=1033 "FileVersion" "0.4.0-beta.4"
VIAddVersionKey /LANG=1033 "LegalCopyright" "Copyright (c) 2026 UltraGoat-vitiisss"
!define MUI_ICON "..\src\IsolateEQ\Assets\isolate.ico"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\IsolateEQ.exe"
!define MUI_FINISHPAGE_RUN_NOTCHECKED
!define MUI_FINISHPAGE_LINK "VB-CABLE by VB-Audio: download / donate"
!define MUI_FINISHPAGE_LINK_LOCATION "https://vb-audio.com/Cable/"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "..\LICENSE"
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "French"
LangString CloseApp ${LANG_ENGLISH} "Isolate EQ is running. Close it (including the tray) and try again."
LangString CloseApp ${LANG_FRENCH} "Isolate EQ est ouvert. Fermez-le (zone de notification comprise), puis réessayez."
LangString Only64 ${LANG_ENGLISH} "This beta requires Windows 11 x64."
LangString Only64 ${LANG_FRENCH} "Cette bêta nécessite Windows 11 x64."
LangString MainSection ${LANG_ENGLISH} "Isolate EQ (required)"
LangString MainSection ${LANG_FRENCH} "Isolate EQ (obligatoire)"
LangString DesktopSection ${LANG_ENGLISH} "Desktop shortcut"
LangString DesktopSection ${LANG_FRENCH} "Raccourci sur le bureau"
LangString CableSection ${LANG_ENGLISH} "VB-CABLE (VB-Audio, optional driver)"
LangString CableSection ${LANG_FRENCH} "VB-CABLE (VB-Audio, pilote facultatif)"
LangString CablePresent ${LANG_ENGLISH} "VB-CABLE detected - left unchanged"
LangString CablePresent ${LANG_FRENCH} "VB-CABLE détecté - conservé"
LangString CableDescription ${LANG_ENGLISH} "VB-CABLE by VB-Audio is donationware. All contributions are welcome: www.vb-cable.com. The optional official driver setup requires administrator confirmation and a restart."
LangString CableDescription ${LANG_FRENCH} "VB-CABLE de VB-Audio est un donationware. Toutes les contributions sont bienvenues : www.vb-cable.com. Le pilote officiel facultatif nécessite une confirmation administrateur et un redémarrage."
LangString CableFailure ${LANG_ENGLISH} "Could not verify or start the VB-Audio installer. Isolate EQ is installed. Download or repair VB-CABLE from www.vb-cable.com. No security checks have been bypassed."
LangString CableFailure ${LANG_FRENCH} "Impossible de vérifier ou lancer le programme VB-Audio. Isolate EQ est installé. Téléchargez ou réparez VB-CABLE depuis www.vb-cable.com. Aucune vérification de sécurité n’a été contournée."
LangString CableDone ${LANG_ENGLISH} "If you completed the VB-CABLE Install Driver step, restart Windows before launching Isolate EQ. If you cancelled, you can install it later from www.vb-cable.com."
LangString CableDone ${LANG_FRENCH} "Si vous avez terminé l’installation du pilote VB-CABLE, redémarrez Windows avant de lancer Isolate EQ. En cas d’annulation, installez-le plus tard depuis www.vb-cable.com."
LangString CableConfirm ${LANG_ENGLISH} "Install the original VB-Audio VB-CABLE driver? It is donationware, all contributions are welcome at www.vb-cable.com. The VB-Audio installer and Windows administrator prompt will open. Follow its license, choose Install Driver, then restart Windows."
LangString CableConfirm ${LANG_FRENCH} "Installer le pilote original VB-CABLE de VB-Audio ? C’est un donationware, toutes les contributions sont bienvenues sur www.vb-cable.com. Le programme VB-Audio et la demande administrateur Windows vont s’ouvrir. Suivez sa licence, choisissez Install Driver puis redémarrez Windows."



Section "$(MainSection)" SECAPP
 SectionIn RO
 SetOutPath "$INSTDIR"
 File /r "${APP_SOURCE}\*"
 WriteUninstaller "$INSTDIR\Uninstall.exe"
 CreateDirectory "$SMPROGRAMS\Isolate EQ"
 CreateShortCut "$SMPROGRAMS\Isolate EQ\Isolate EQ.lnk" "$INSTDIR\IsolateEQ.exe"
 CreateShortCut "$SMPROGRAMS\Isolate EQ\Uninstall.lnk" "$INSTDIR\Uninstall.exe"
 WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\IsolateEQ" "DisplayName" "Isolate EQ (beta)"
 WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\IsolateEQ" "Publisher" "UltraGoat-vitiisss"
 WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\IsolateEQ" "DisplayVersion" "0.4.0-beta.4"
 WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\IsolateEQ" "InstallLocation" "$INSTDIR"
 WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\IsolateEQ" "DisplayIcon" "$INSTDIR\IsolateEQ.exe"
 WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\IsolateEQ" "UninstallString" '"$INSTDIR\Uninstall.exe"'
 WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\IsolateEQ" "NoModify" 1
 WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\IsolateEQ" "NoRepair" 1
SectionEnd

Section /o "$(DesktopSection)" SECDESK
 CreateShortCut "$DESKTOP\Isolate EQ.lnk" "$INSTDIR\IsolateEQ.exe"
SectionEnd

Section /o "$(CableSection)" SECCABLE
 ; Recheck to avoid invoking an installer that might offer Remove Driver.
 Call DetectCable
 ${If} $0 == "present"
  DetailPrint "$(CablePresent)"
  Return
 ${EndIf}
 MessageBox MB_YESNO|MB_ICONQUESTION|MB_DEFBUTTON2 "$(CableConfirm)" IDYES cable_continue
 Return
 cable_continue:
 InitPluginsDir
 SetOutPath "$PLUGINSDIR"
 File "vendor\VBCABLE_Driver_Pack46.zip"
 ; Fixed package SHA-256, full archive extraction, and Windows Authenticode validation.
 ; No PowerShell execution-policy override. All preparation runs without elevation.
 System::Call 'kernel32::SetEnvironmentVariableW(w "ISEQ_VBCABLE_STAGE", w "$PLUGINSDIR") i.r0'
 ${If} $0 == 0
  MessageBox MB_OK|MB_ICONEXCLAMATION "$(CableFailure)"
  Return
 ${EndIf}
 ; A single explicit command, no script downloaded/executed; the path comes via the environment.
 nsExec::ExecToStack /TIMEOUT=120000 `"$SYSDIR\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NonInteractive -Command "$$ErrorActionPreference='Stop'; $$z=Join-Path $$env:ISEQ_VBCABLE_STAGE 'VBCABLE_Driver_Pack46.zip'; $$d=Join-Path $$env:ISEQ_VBCABLE_STAGE 'VB-CABLE'; if ((Get-FileHash -LiteralPath $$z -Algorithm SHA256).Hash -ne 'BC44E8974191A5A2427D6C979E2DAB08DBB09925F3F435DFA2F0BA3E45B6EB90') { exit 10 }; Expand-Archive -LiteralPath $$z -DestinationPath $$d; $$e=Join-Path $$d 'VBCABLE_Setup_x64.exe'; $$s=Get-AuthenticodeSignature -LiteralPath $$e; if ($$s.Status -ne 'Valid' -or $$s.SignerCertificate.Subject -notmatch 'CN=BUREL VINCENT Entrepreneur individuel(,|$$)') { exit 11 }; exit 0"`
 Pop $1
 Pop $2
 System::Call 'kernel32::SetEnvironmentVariableW(w "ISEQ_VBCABLE_STAGE", p 0) i.r0'
 ${If} $1 != "0"
  DetailPrint "VB-CABLE verification: $1"
  MessageBox MB_OK|MB_ICONEXCLAMATION "$(CableFailure)"
  SetOutPath "$INSTDIR"
  Return
 ${EndIf}
 SetOutPath "$PLUGINSDIR\VB-CABLE"
 ClearErrors
 ExecShellWait "runas" "$PLUGINSDIR\VB-CABLE\VBCABLE_Setup_x64.exe" "" SW_SHOWNORMAL
 ${If} ${Errors}
  MessageBox MB_OK|MB_ICONEXCLAMATION "$(CableFailure)"
 ${Else}
  MessageBox MB_OK|MB_ICONINFORMATION "$(CableDone)"
 ${EndIf}
 SetOutPath "$INSTDIR"
SectionEnd

!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
 !insertmacro MUI_DESCRIPTION_TEXT ${SECCABLE} "$(CableDescription)"
!insertmacro MUI_FUNCTION_DESCRIPTION_END

Function DetectCable
 ; The service name is identical in the official current and older INF files.
 ClearErrors
 ReadRegStr $0 HKLM "SYSTEM\CurrentControlSet\Services\VBAudioVACMME" "ImagePath"
 ${If} $0 != ""
  StrCpy $0 "present"
 ${Else}
  StrCpy $0 "unknown"
 ${EndIf}
FunctionEnd

Function .onInit
 !insertmacro MUI_LANGDLL_DISPLAY
 ${IfNot} ${RunningX64}
  MessageBox MB_OK|MB_ICONSTOP "$(Only64)"
  Abort
 ${EndIf}
 System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "Local\IsolateEQ.UltraGoat-vitiisss") p.r0'
 ${If} $0 != 0
  System::Call 'kernel32::CloseHandle(p r0)'
  MessageBox MB_OK|MB_ICONSTOP "$(CloseApp)"
  Abort
 ${EndIf}
 SetShellVarContext current
 StrCpy $INSTDIR "$LOCALAPPDATA\Programs\Isolate EQ"
 Call DetectCable
 ${If} $0 == "present"
  SectionSetFlags ${SECCABLE} ${SF_RO}
  SectionSetText ${SECCABLE} "$(CablePresent)"
 ${EndIf}
FunctionEnd

Function un.onInit
 SetShellVarContext current
 StrCpy $INSTDIR "$LOCALAPPDATA\Programs\Isolate EQ"
 System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "Local\IsolateEQ.UltraGoat-vitiisss") p.r0'
 ${If} $0 != 0
  System::Call 'kernel32::CloseHandle(p r0)'
  MessageBox MB_OK|MB_ICONSTOP "$(CloseApp)"
  Abort
 ${EndIf}
FunctionEnd

Section "Uninstall"
 ReadRegStr $0 HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "IsolateEQ"
 ${If} $0 == '"$INSTDIR\IsolateEQ.exe"'
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "IsolateEQ"
 ${EndIf}
 Delete "$DESKTOP\Isolate EQ.lnk"
 Delete "$SMPROGRAMS\Isolate EQ\Isolate EQ.lnk"
 Delete "$SMPROGRAMS\Isolate EQ\Uninstall.lnk"
 RMDir "$SMPROGRAMS\Isolate EQ"
 DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\IsolateEQ"
 RMDir /r "$INSTDIR"
 ; User profiles/preferences and separately installed VB-CABLE are intentionally untouched.
SectionEnd
