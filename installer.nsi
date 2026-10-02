; LedgrFlow — Sales Dashboard Setup Wizard
; Company name + admin credentials setup on install.

!define APP_NAME        "LedgrFlow"
!define APP_VERSION     "1.1.0"
!define APP_PUBLISHER   "RUNI Rw"
!define APP_URL         "https://runirw.com"
!define APP_EXE         "LedgrFlow.exe"
!define INSTALL_DIR     "$PROGRAMFILES64\LedgrFlow"
!define UNINSTALL_KEY   "Software\Microsoft\Windows\CurrentVersion\Uninstall\LedgrFlow"

Name              "${APP_NAME} ${APP_VERSION}"
OutFile           "LedgrFlow-Setup.exe"
InstallDir        "${INSTALL_DIR}"
InstallDirRegKey  HKLM "${UNINSTALL_KEY}" "InstallLocation"
RequestExecutionLevel admin
SetCompressor     bzip2
Unicode           True

!include "MUI2.nsh"
!include "nsDialogs.nsh"
!include "LogicLib.nsh"

!define MUI_ABORTWARNING
!define MUI_ICON                    "publish\windows\app.ico"
!define MUI_UNICON                  "publish\windows\app.ico"

!define MUI_WELCOMEPAGE_TITLE "Welcome to LedgrFlow Setup"
!define MUI_WELCOMEPAGE_TEXT  "This wizard will install and configure LedgrFlow Sales Dashboard.$\r$\n$\r$\nAll data is stored locally — no internet needed.$\r$\n$\r$\nClick Next to continue."
!define MUI_FINISHPAGE_RUN         "$INSTDIR\LedgrFlow.exe"
!define MUI_FINISHPAGE_RUN_TEXT    "Launch LedgrFlow now"
!define MUI_FINISHPAGE_LINK        "Visit runirw.com"
!define MUI_FINISHPAGE_LINK_LOCATION "https://runirw.com"

; ── Variables ─────────────────────────────────────────────────────────────────
Var CompanyName
Var AdminUser
Var AdminPass

; Controls
Var H_CompanyName
Var H_AdminUser
Var H_AdminPass

; ── Pages ─────────────────────────────────────────────────────────────────────
!insertmacro MUI_PAGE_WELCOME
Page custom PageSetup              PageSetupLeave
Page custom PageReadme
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Function .onInit
    StrCpy $CompanyName "My Company"
    StrCpy $AdminUser   "admin"
    StrCpy $AdminPass   ""
FunctionEnd

; ════════════════════════════════════════════════════════════════════════════
; PAGE — Company + Admin Setup
; ════════════════════════════════════════════════════════════════════════════
Function PageSetup
    ; Skip on reinstall if DB already exists
    ${If} ${FileExists} "$LOCALAPPDATA\LedgrFlow\app.db"
        Abort
    ${EndIf}

    !insertmacro MUI_HEADER_TEXT "Setup Your Business" \
        "Enter your company name and admin credentials."

    nsDialogs::Create 1018
    Pop $0

    ${NSD_CreateGroupBox} 0 0 100% 90u "Business Setup"
    Pop $0

    ${NSD_CreateLabel}    4u  14u  90u  10u  "Company Name:"
    Pop $0
    ${NSD_CreateText}     4u  25u  200u 13u  "$CompanyName"
    Pop $H_CompanyName

    ${NSD_CreateLabel}    4u  44u  90u  10u  "Admin Username:"
    Pop $0
    ${NSD_CreateText}     4u  55u  90u  13u  "$AdminUser"
    Pop $H_AdminUser

    ${NSD_CreateLabel}    100u 44u  90u  10u  "Admin Password:"
    Pop $0
    ${NSD_CreatePassword} 100u 55u  100u 13u  "$AdminPass"
    Pop $H_AdminPass

    nsDialogs::Show
FunctionEnd

Function PageSetupLeave
    ${NSD_GetText} $H_CompanyName $CompanyName
    ${NSD_GetText} $H_AdminUser   $AdminUser
    ${NSD_GetText} $H_AdminPass   $AdminPass

    ${If} $CompanyName == ""
        MessageBox MB_OK|MB_ICONEXCLAMATION "Please enter a company name."
        Abort
    ${EndIf}

    ${If} $AdminUser == ""
        MessageBox MB_OK|MB_ICONEXCLAMATION "Please enter an admin username."
        Abort
    ${EndIf}

    ${If} $AdminPass == ""
        MessageBox MB_OK|MB_ICONEXCLAMATION "Please enter an admin password."
        Abort
    ${EndIf}

    StrLen $0 $AdminPass
    ${If} $0 < 4
        MessageBox MB_OK|MB_ICONEXCLAMATION "Password must be at least 4 characters."
        Abort
    ${EndIf}
FunctionEnd

; ════════════════════════════════════════════════════════════════════════════
; PAGE — README / Quick Guide
; ════════════════════════════════════════════════════════════════════════════
Function PageReadme
    !insertmacro MUI_HEADER_TEXT "Quick Guide" \
        "Important information about your LedgrFlow installation"

    nsDialogs::Create 1018
    Pop $0

    nsDialogs::CreateControl "EDIT" "0x50010080" 0 0 20u 100% 250u ""
    Pop $0

    StrCpy $1 ""
    StrCpy $1 "$1==============================================$\r$\n"
    StrCpy $1 "$1  LEDGRFLOW — SALES DASHBOARD$\r$\n"
    StrCpy $1 "$1==============================================$\r$\n"
    StrCpy $1 "$1$\r$\n"
    StrCpy $1 "$1  Your Admin Login:$\r$\n"
    StrCpy $1 "$1  Username: $AdminUser$\r$\n"
    StrCpy $1 "$1  Password: (the one you just set)$\r$\n"
    StrCpy $1 "$1$\r$\n"
    StrCpy $1 "$1  This app tracks:$\r$\n"
    StrCpy $1 "$1    - Daily sales, payouts, deposits$\r$\n"
    StrCpy $1 "$1    - Weekly & monthly reports$\r$\n"
    StrCpy $1 "$1    - Gross profits, savings, missing$\r$\n"
    StrCpy $1 "$1    - Cafe and Bakery departments$\r$\n"
    StrCpy $1 "$1$\r$\n"
    StrCpy $1 "$1  NOTE: Remember your password!$\r$\n"
    StrCpy $1 "$1  It cannot be recovered if lost.$\r$\n"
    StrCpy $1 "$1$\r$\n"
    StrCpy $1 "$1----------------------------------------------$\r$\n"
    StrCpy $1 "$1  YOUR DATA$\r$\n"
    StrCpy $1 "$1----------------------------------------------$\r$\n"
    StrCpy $1 "$1$\r$\n"
    StrCpy $1 "$1  Database: %%LOCALAPPDATA%%\LedgrFlow\$\r$\n"
    StrCpy $1 "$1  All data stays on THIS computer.$\r$\n"
    StrCpy $1 "$1  No internet needed.$\r$\n"
    StrCpy $1 "$1$\r$\n"
    StrCpy $1 "$1  NEED HELP?  https://runirw.com$\r$\n"
    StrCpy $1 "$1==============================================$\r$\n"
    StrCpy $1 "$1  (c) 2026 RUNI Rw$\r$\n"

    SendMessage $0 ${WM_SETTEXT} 0 "STR:$1"

    nsDialogs::Show
FunctionEnd

; ════════════════════════════════════════════════════════════════════════════
; INSTALL SECTION
; ════════════════════════════════════════════════════════════════════════════
Section "LedgrFlow" SecMain

    SetOutPath "$INSTDIR"
    File /r "publish\windows\*.*"
    File /oname=app.ico "publish\windows\app.ico"

    ; Seed the database with company name and admin credentials
    DetailPrint "Configuring LedgrFlow..."
    nsExec::ExecToLog '"$INSTDIR\LedgrFlow.exe" --seed \
        --company "$CompanyName" \
        --adminuser "$AdminUser" \
        --adminpass "$AdminPass" \
        --dbpath "$LOCALAPPDATA\LedgrFlow\app.db"'
    Pop $0

    ; Shortcuts
    CreateDirectory "$SMPROGRAMS\${APP_NAME}"
    CreateShortcut  "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk" \
                    "$INSTDIR\LedgrFlow.exe" "" "$INSTDIR\app.ico" 0
    CreateShortcut  "$DESKTOP\${APP_NAME}.lnk" \
                    "$INSTDIR\LedgrFlow.exe" "" "$INSTDIR\app.ico" 0

    WriteUninstaller "$INSTDIR\Uninstall.exe"

    WriteRegStr   HKLM "${UNINSTALL_KEY}" "DisplayName"      "${APP_NAME}"
    WriteRegStr   HKLM "${UNINSTALL_KEY}" "DisplayVersion"   "${APP_VERSION}"
    WriteRegStr   HKLM "${UNINSTALL_KEY}" "Publisher"        "${APP_PUBLISHER}"
    WriteRegStr   HKLM "${UNINSTALL_KEY}" "URLInfoAbout"     "${APP_URL}"
    WriteRegStr   HKLM "${UNINSTALL_KEY}" "InstallLocation"  "$INSTDIR"
    WriteRegStr   HKLM "${UNINSTALL_KEY}" "UninstallString"  "$INSTDIR\Uninstall.exe"
    WriteRegStr   HKLM "${UNINSTALL_KEY}" "DisplayIcon"      "$INSTDIR\app.ico"
    WriteRegDWORD HKLM "${UNINSTALL_KEY}" "NoModify"         1
    WriteRegDWORD HKLM "${UNINSTALL_KEY}" "NoRepair"         1

SectionEnd

; ════════════════════════════════════════════════════════════════════════════
; UNINSTALL SECTION
; ════════════════════════════════════════════════════════════════════════════
Section "Uninstall"
    Delete "$INSTDIR\app.ico"
    RMDir /r "$INSTDIR"
    Delete "$DESKTOP\${APP_NAME}.lnk"
    RMDir /r "$SMPROGRAMS\${APP_NAME}"
    DeleteRegKey HKLM "${UNINSTALL_KEY}"
SectionEnd
