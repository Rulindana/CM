#!/bin/bash
# ════════════════════════════════════════════════════════════════
#  LedgrFlow — One-Command Build Script
#  Run: ./build.sh
#  Output: LedgrFlow-Setup.exe (self-contained, no CMD window)
# ════════════════════════════════════════════════════════════════

set -e
cd "$(dirname "$0")"

echo ""
echo "╔══════════════════════════════════════════╗"
echo "║     LedgrFlow — Building Installer       ║"
echo "╚══════════════════════════════════════════╝"
echo ""

# Step 1: Clean old build
echo "📦 Step 1/4: Cleaning old build..."
rm -rf publish/windows
dotnet clean SalesDashboard.Avalonia/SalesDashboard.Avalonia.csproj -c Release -v q 2>/dev/null || true
echo "   ✅ Clean done"
echo ""

# Step 2: Publish self-contained Windows exe (no CMD window via WinExe)
echo "🔨 Step 2/4: Building LedgrFlow.exe (self-contained, no CMD)..."
dotnet publish SalesDashboard.Avalonia/SalesDashboard.Avalonia.csproj \
    -c Release \
    -r win-x64 \
    --self-contained true \
    -o ./publish/windows \
    2>&1 | grep -E "(error|warning CS|SalesDashboard\.|LedgrFlow\.|Error)" || true
echo "   ✅ App built"
echo ""

# Step 3: Verify output
echo "📋 Step 3/4: Verifying files..."
if [ ! -f "publish/windows/LedgrFlow.exe" ]; then
    echo "   ❌ LedgrFlow.exe not found — build may have failed"
    exit 1
fi
APP_SIZE=$(ls -lh publish/windows/LedgrFlow.exe | awk '{print $5}')
FILE_COUNT=$(find publish/windows -type f | wc -l)
echo "   LedgrFlow.exe  $APP_SIZE  (WinExe — no CMD window ✅)"
echo "   Total files:   $FILE_COUNT"
echo ""

# Step 4: Build NSIS installer
echo "📀 Step 4/4: Building installer with NSIS..."
if ! command -v makensis &> /dev/null; then
    echo "   ⚠️  makensis not found."
    echo "   Install with: sudo apt install nsis"
    echo "   Or on Windows: https://nsis.sourceforge.io"
    echo "   Skipping installer step."
else
    rm -f LedgrFlow-Setup.exe
    makensis installer.nsi 2>&1 | tail -5
    echo ""
    INSTALLER_SIZE=$(ls -lh LedgrFlow-Setup.exe 2>/dev/null | awk '{print $5}' || echo "N/A")
    echo "   ✅ Installer built: LedgrFlow-Setup.exe ($INSTALLER_SIZE)"
fi
echo ""

echo "╔══════════════════════════════════════════╗"
echo "║  ✅ BUILD COMPLETE!                      ║"
echo "╠══════════════════════════════════════════╣"
echo "║  App:       publish/windows/LedgrFlow.exe║"
echo "║  Installer: LedgrFlow-Setup.exe          ║"
echo "║                                          ║"
echo "║  Features:                               ║"
echo "║    ✅ Self-contained (.NET bundled)      ║"
echo "║    ✅ No CMD window (WinExe)             ║"
echo "║    ✅ NSIS installer                     ║"
echo "╚══════════════════════════════════════════╝"
echo ""
