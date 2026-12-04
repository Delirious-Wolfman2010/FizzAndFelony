#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ROOT_DIR"

PROJECT="FizzAndFelony.csproj"
OUT_DIR="$ROOT_DIR/Builds"
STAGE_ROOT="$OUT_DIR/_staging"
RUNTIMES=("win-x64" "linux-x64" "osx-arm64" "osx-x64")

rm -rf "$OUT_DIR"
mkdir -p "$OUT_DIR" "$STAGE_ROOT"

for RID in "${RUNTIMES[@]}"; do
    echo "========================================"
    echo "Publishing Fizz & Felony for $RID..."
    echo "========================================"
    PUB_PATH="$STAGE_ROOT/$RID"

    dotnet publish "$PROJECT" \
        -c Release \
        -r "$RID" \
        --self-contained true \
        -o "$PUB_PATH"

    rm -f "$PUB_PATH/steam_appid.txt"
    rm -f "$PUB_PATH"/*.pdb

    if [[ "$RID" != win-* && -f "$PUB_PATH/FizzAndFelony" ]]; then
        chmod +x "$PUB_PATH/FizzAndFelony"
    fi

    ZIP_PATH="$OUT_DIR/FizzAndFelony-$RID.zip"
    (cd "$PUB_PATH" && zip -r -y -q "$ZIP_PATH" .)
    echo "Created $ZIP_PATH"
done

rm -rf "$STAGE_ROOT"
echo "All 4 builds published and zipped into $OUT_DIR"
