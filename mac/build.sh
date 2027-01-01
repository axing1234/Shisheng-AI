#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
mkdir -p dist
work=$(mktemp -d)
vol="$work/volume"
app="$vol/拾声 AI.app"
bin="$app/Contents/MacOS"
res="$app/Contents/Resources"
mkdir -p "$bin" "$res"
cp bin/*.{cjs,json,txt,wasm} mac/server.cjs mac/index.html "$res/"
clang -arch arm64 -arch x86_64 -mmacosx-version-min=13.5 -framework Cocoa -fobjc-arc mac/main.m -o "$bin/Shisheng"
python3 - "$app/Contents/Info.plist" <<'PY'
import plistlib,sys
with open(sys.argv[1],'wb') as f:
 plistlib.dump(dict(CFBundleIdentifier='top.a-xing.shisheng',CFBundleName='拾声 AI',CFBundleExecutable='Shisheng',CFBundleVersion='1.0.1',CFBundleShortVersionString='1.0.1',CFBundlePackageType='APPL',LSMinimumSystemVersion='13.5',CFBundleIconFile='AppIcon',LSUIElement=True),f)
PY
sips -s format png app.ico --out "$work/icon.png"
mkdir "$work/AppIcon.iconset"
for size in 16 32 128 256 512; do
 sips -z "$size" "$size" "$work/icon.png" --out "$work/AppIcon.iconset/icon_${size}x${size}.png"
 sips -z "$((size*2))" "$((size*2))" "$work/icon.png" --out "$work/AppIcon.iconset/icon_${size}x${size}@2x.png"
done
iconutil -c icns "$work/AppIcon.iconset" -o "$res/AppIcon.icns"
cd "$work"
download(){ /usr/bin/curl -q -fLSs --proto '=https' --retry 3 --connect-timeout 25 "$1" -o "$2"; }

for arch in arm64 x64; do
if [ "$arch" = arm64 ]; then
 nodehash=e1a97e14c99c803e96c7339403282ea05a499c32f8d83defe9ef5ec66f979ed1
 ffurl=https://registry.npmjs.org/@ffmpeg-installer/darwin-arm64/-/darwin-arm64-4.1.5.tgz
 ffhash='hYqTiP63mXz7wSQfuqfFwfLOfwwFChUedeCVKkBtl/cliaTM7/ePI9bVzfZ2c+dWu3TqCwLDRWNSJ5pqZl8otA=='
else
 arch=x64
 nodehash=dfd0dbd3e721503434df7b7205e719f61b3a3a31b2bcf9729b8b91fea240f080
 ffurl=https://registry.npmjs.org/@ffmpeg-installer/darwin-x64/-/darwin-x64-4.1.0.tgz
 ffhash='Z4EyG3cIFjdhlY8wI9aLUXuH8nVt7E9SlMVZtWvSPnm2sm37/yC2CwjUzyCQbJbySnef1tQwGG2Sx+uWhd9IAw=='
fi
 download "https://nodejs.org/dist/v24.18.0/node-v24.18.0-darwin-$arch.tar.gz" node.tgz
 echo "$nodehash  node.tgz" | shasum -a 256 -c -
 tar -xOf node.tgz "node-v24.18.0-darwin-$arch/bin/node" > node-"$arch"
 download "$ffurl" ff.tgz
 test "$(openssl dgst -sha512 -binary ff.tgz | openssl base64 -A)" = "$ffhash"
 tar -xOf ff.tgz package/ffmpeg > ffmpeg-"$arch"

done
for tool in node ffmpeg; do
 lipo -create "$tool-arm64" "$tool-x64" -output "$bin/$tool"
 chmod 755 "$bin/$tool"
 codesign --force -s - "$bin/$tool"
done
 download https://github.com/yt-dlp/yt-dlp/releases/download/2026.12.12/yt-dlp_macos yt-dlp
 echo "1f5896e8d8f6a29c97ce1b9831923284cbe852d086a52b9d7286065e5bbed619  yt-dlp" | shasum -a 256 -c -

mv yt-dlp "$bin/"
chmod 755 "$bin/yt-dlp"
codesign --verify "$bin/yt-dlp" || codesign -f -s - "$bin/yt-dlp"
for file in "$bin"/*; do
 file "$file"
 lipo -verify_arch arm64 x86_64 "$file"
done
"$bin/ffmpeg" -version
"$bin/yt-dlp" --version
(cd "$res"; "$bin/node" bootstrap.cjs)
codesign -s - "$app"
codesign --verify --deep --strict --verbose=2 "$app"
ln -s /Applications "$vol/Applications"
cd - >/dev/null
dmg=dist/Shisheng-AI-1.0.1-macOS-Universal.dmg
hdiutil create -ov -format UDZO -volname ShishengAI -srcfolder "$vol" "$dmg"
hdiutil verify "$dmg"
hdiutil attach -readonly -nobrowse -mountpoint "$work/test" "$dmg"
python3 mac/smoke.py "$work/test/拾声 AI.app/Contents/MacOS"
hdiutil detach "$work/test"
(cd dist; shasum -a 256 *.dmg > macOS-SHA256.txt)
