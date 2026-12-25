#!/bin/bash
# play.sh <old|new> <папка з грою> [папка збереження старої версії]
name=$1; game=$(find "$PWD/$2" -maxdepth 3 -type f \( -name '*.x86_64' -o -name StandaloneLinux64 \) | head -1); save=$3
export LANG=C.UTF-8 LC_ALL=C.UTF-8
chmod +x "$game"; ls -la "$(dirname "$game")"
prefs=~/.config/unity3d
play() {
  mkdir -p "$PWD/shots/$1" $prefs; log="$PWD/$1.log"
  for gfx in -force-glcore -force-vulkan; do
    timeout 75 xvfb-run -a -s "-screen 0 900x1400x24 +extension GLX" "$game" $gfx -screen-fullscreen 0 \
      -screen-width 591 -screen-height 1280 -logFile "$log" -shots "$PWD/shots/$1" $2
    code=$?; echo "== $name $1 $gfx exit $code"
    grep -E "CISTATE|Exception|rror|Unable" "$log" | sort | uniq -c | head -30
    ls "$PWD/shots/$1" | grep -q png && return
    echo "-- log"; tail -60 "$log"
  done
}
if [ -n "$save" ] && [ -d "$save/unity3d" ]; then
  rm -rf $prefs; mkdir -p ~/.config; cp -r "$save/unity3d" ~/.config/; play fromold; rm -rf $prefs
fi
play fresh "-play 1"
mkdir -p out; cp -r $prefs out/; find out -type f
play loaded
for f in shots/*/*.png; do
  [ -f "$f" ] || continue
  convert "$f" -resize 443x -quality 72 s.jpg
  echo "IMG $name/$(echo "$f" | cut -d/ -f2-)"; base64 -w 3000 s.jpg; echo ENDIMG
done
