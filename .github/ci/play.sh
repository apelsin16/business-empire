#!/bin/bash
# play.sh <old|new> <папка з грою> [папка збереження старої версії]
name=$1; game=$(find "$PWD/$2" -maxdepth 3 -type f \( -name '*.x86_64' -o -name StandaloneLinux64 \) | head -1); save=$3
export LANG=C.UTF-8 LC_ALL=C.UTF-8
chmod +x "$game"; ls -la "$(dirname "$game")"
prefs=~/.config/unity3d
play() {
  mkdir -p "$PWD/shots/$1" $prefs; log="$PWD/$1.log"
  # Без віконного менеджера вікно не отримує фокус, і Unity стоїть на паузі
  cat > run.sh <<R
openbox & sleep 2
"$game" -force-glcore -screen-fullscreen 0 -screen-width 591 -screen-height 1280 -logFile "$log" -shots "$PWD/shots/$1" $2 & pid=\$!
for i in \$(seq 1 12); do sleep 5; kill -0 \$pid 2>/dev/null || break
  w=\$(xdotool search --onlyvisible --pid \$pid | tail -1); [ -n "\$w" ] && xdotool windowactivate \$w; done
import -window root "$PWD/shots/$1/root.png" 2>/dev/null
kill \$pid 2>/dev/null; pkill openbox
R
  xvfb-run -a -s "-screen 0 900x1400x24 +extension GLX" bash run.sh
  echo "== $name $1"
  grep -E "CISTATE|Exception|rror|Unable" "$log" | grep -v ALSA | sort | uniq -c | head -30
  echo "-- log"; grep -v ALSA "$log" | grep -v memorysetup | tail -25
}
if [ "$name" = fonts ]; then play fonts "-fonts 1"
elif [ -n "$save" ] && [ -d "$save/unity3d" ]; then
  rm -rf $prefs; mkdir -p ~/.config; cp -r "$save/unity3d" ~/.config/; play fromold; rm -rf $prefs
fi
if [ "$name" != fonts ]; then
play fresh "-play 1"
mkdir -p out; cp -r $prefs out/; find out -type f
play loaded
fi
for f in shots/*/*.png; do
  [ -f "$f" ] || continue
  convert "$f" -resize 600x1300\> -quality 80 s.jpg
  echo "IMG $name/$(echo "$f" | cut -d/ -f2-)"; base64 -w 3000 s.jpg; echo ENDIMG
done
