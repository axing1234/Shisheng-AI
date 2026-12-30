#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
rev=$(python3 -c 'import json;print(json.load(open("../bin/catalog.json"))["commit"])')
src=$(mktemp -d)
trap 'rm -rf "$src"' EXIT
assets=app/src/main/assets
out=app/src/main/jniLibs/arm64-v8a
mkdir -p "$assets" "$out"
cp ../bin/{catalog.json,*License.txt,GPL-3.txt} "$assets/"
git -C "$src" init -q
git -C "$src" remote add origin https://github.com/dkaraush/tinyasr.git
git -C "$src" fetch --depth=1 --filter=blob:none origin "$rev"
git -C "$src" checkout FETCH_HEAD -- Cargo.toml src include models/zh.tzf.gz models/en-ru-uk.tzf.gz models/tinylid.bin.gz models/silero_vad.onnx.gz
cp "$src"/models/*.gz "$assets/"
rustup target add aarch64-linux-android
cargo build --manifest-path "$src/Cargo.toml" --release --features c-api --target aarch64-linux-android
cc="$ANDROID_NDK_HOME/toolchains/llvm/prebuilt/linux-x86_64/bin/aarch64-linux-android26-clang"
"$cc" -shared -fPIC -O2 -Wl,-z,max-page-size=16384 -Wl,--no-undefined -I"$src/include" bridge.c "$src/target/aarch64-linux-android/release/libtinyasr.a" -lm -ldl -llog -o "$out/libshisheng.so"
