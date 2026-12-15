#!/bin/bash
# Exporta os PNG (fundo transparente) do kit "Quadrado" com o Edge em modo headless.
# Uso: bash export.sh   (depois: powershell -File icons.ps1)
set -e
SRC="$(cd "$(dirname "$0")" && pwd)"
KIT="$(cd "$SRC/../../PrimeTech-Logo-Kit-Quadrado" && pwd)"
SHOT="$SRC/../shot-t.sh"
TMP="$SRC/tmp"; mkdir -p "$TMP"
n=0

png() { # png <svg relativo ao kit> <png relativo ao kit> <largura>
  local svg="$KIT/$1" out="$KIT/$2" W=$3
  local vb; vb=$(grep -o 'viewBox="[^"]*"' "$svg" | head -1 | sed 's/viewBox="//;s/"//')
  local H; H=$(echo "$vb" | awk -v W="$W" '{ printf "%d", W * $4 / $3 + 0.5 }')
  local html="$TMP/p$n.html"; n=$((n+1))
  printf '<!doctype html><html><head><meta charset="utf-8"></head><body style="margin:0;background:transparent"><img src="../../../PrimeTech-Logo-Kit-Quadrado/%s" width="%s" height="%s" style="display:block"></body></html>' "$1" "$W" "$H" > "$html"
  mkdir -p "$(dirname "$out")"
  bash "$SHOT" "$html" "$out" "${W}x${H}"
  echo "  $2 (${W}x${H})"
}

for v in color reverse black white navy; do
  png "01-simbolo/primetech-simbolo-$v.svg" "01-simbolo/png/primetech-simbolo-$v-1024.png" 1024
  png "02-logotipo-horizontal/primetech-horizontal-$v.svg" "02-logotipo-horizontal/png/primetech-horizontal-$v-1600.png" 1600
  png "03-logotipo-vertical/primetech-vertical-$v.svg" "03-logotipo-vertical/png/primetech-vertical-$v-1000.png" 1000
  png "04-wordmark/primetech-wordmark-$v.svg" "04-wordmark/png/primetech-wordmark-$v-1600.png" 1600
done
png 01-simbolo/primetech-simbolo-color.svg 01-simbolo/png/primetech-simbolo-color-256.png 256
png 02-logotipo-horizontal/primetech-horizontal-color.svg 02-logotipo-horizontal/png/primetech-horizontal-color-400.png 400

for s in 16 32 48; do png 05-icones-web/favicon.svg "05-icones-web/favicon-$s.png" $s; done
png 05-icones-web/app-icon.svg 05-icones-web/apple-touch-icon.png 180
png 05-icones-web/app-icon.svg 05-icones-web/icon-192.png 192
png 05-icones-web/app-icon.svg 05-icones-web/icon-512.png 512
png 05-icones-web/app-icon-maskable.svg 05-icones-web/icon-maskable-512.png 512
png 05-icones-web/app-icon-arredondado.svg 05-icones-web/app-icon-arredondado-1024.png 1024

rm -rf "$TMP"
echo exportado
