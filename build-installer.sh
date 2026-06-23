#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")"

RID="${RID:-win-x64}"
SELF_CONTAINED="${SELF_CONTAINED:-true}"
OUT_DIR="${OUT_DIR:-publish/win-x64}"

echo "[1/3] Publish ($RID, self-contained=$SELF_CONTAINED)..."
rm -rf "$OUT_DIR"
dotnet publish SalesDashboard.Avalonia/SalesDashboard.Avalonia.csproj \
  -c Release \
  -r "$RID" \
  --self-contained true \
  -p:UseAppHost=true \
  -p:PublishSingleFile=false \
  -o "$OUT_DIR"

echo "[2/3] Compile Inno Setup installer via Wine..."
ISCC="$HOME/.wine/drive_c/users/rulindana/AppData/Local/Programs/Inno Setup 6/ISCC.exe"
if [[ ! -f "$ISCC" ]]; then
  echo "ERROR: ISCC.exe not found at: $ISCC" >&2
  echo "Fix: locate it under ~/.wine/drive_c and update build-installer.sh" >&2
  exit 1
fi

wine "$ISCC" "Z:\\home\\rulindana\\CM\\installer\\ledgrflow.iss"

echo "[3/3] Done"
ls -lah installer/output || true
