#!/usr/bin/env bash
set -e

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ROOT_DIR"

PROJECT="FizzAndFelony.csproj"
OUT_DIR="$ROOT_DIR/Builds"
RUNTIMES=("win-x64" "linux-x64" "osx-arm64" "osx-x64")

rm -rf "$OUT_DIR"
mkdir -p "$OUT_DIR"

for RID in "${RUNTIMES[@]}"; do
    echo "========================================"
    echo "Publishing Fizz & Felony for $RID..."
    echo "========================================"
    dotnet publish "$PROJECT" -c Release -r "$RID" --self-contained true

    PUB_PATH="$ROOT_DIR/bin/Release/net9.0/$RID/publish"
    rm -f "$PUB_PATH/steam_appid.txt"

    if [[ "$RID" != win-* && -f "$PUB_PATH/FizzAndFelony" ]]; then
        chmod +x "$PUB_PATH/FizzAndFelony"
    fi

    ZIP_PATH="$OUT_DIR/FizzAndFelony-$RID.zip"
    (cd "$PUB_PATH" && zip -r -q "$ZIP_PATH" .)
    echo "Created $ZIP_PATH"
done

echo "All 4 builds published and zipped into $OUT_DIR"
