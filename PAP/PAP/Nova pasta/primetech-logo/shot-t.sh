#!/bin/bash
# screenshot com fundo transparente: shot-t.sh in.html out.png WxH
EDGE="/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe"
IN=$(cygpath -w "$(realpath "$1")"); OUT=$(cygpath -w "$(realpath -m "$2")")
"$EDGE" --headless=new --disable-gpu --hide-scrollbars --force-device-scale-factor=1 --default-background-color=00000000 --virtual-time-budget=2000 --window-size="$3" --screenshot="$OUT" "file:///${IN//\//}" 2>/dev/null
