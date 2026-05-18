#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")"

RID="${RID:-win-x64}"
SELF_CONTAINED="${SELF_CONTAINED:-false}"

echo "[1/3] Publish ($RID, self-contained=$SELF_CONTAINED)..."
rm -rf "dist/$RID"
dotnet publish SalesDashboard.Avalonia/SalesDashboard.Avalonia.csproj \
  -c Release \
  -r "$RID" \
  --self-contained "$SELF_CONTAINED" \
  -p:UseAppHost=true \
  -p:AssemblyName=LedgrFlow \
  -o "dist/$RID"

echo "[2/3] Compile Inno Setup installer via Wine..."
ISCC="$HOME/.wine/drive_c/users/rulindana/AppData/Local/Programs/Inno Setup 6/ISCC.exe"
if [[ ! -f "$ISCC" ]]; then
  echo "ERROR: ISCC.exe not found at: $ISCC" >&2
  echo "Fix: locate it under ~/.wine/drive_c and update build-installer.sh" >&2
  exit 1
fi

wine "$ISCC" "Z:\\home\\rulindana\\CM\\installer\\ledgrflow.iss"

echo "[3/3] Done"
ls -lah dist/installer || true

