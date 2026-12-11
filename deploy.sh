#!/usr/bin/env bash
# Compila el mod y lo copia a BepInEx/plugins del juego.
set -euo pipefail
export DOTNET_ROOT="$HOME/.dotnet" PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1
GAME="${GAME:-$HOME/.steam/steam/steamapps/common/Potion Craft}"
cd "$(dirname "$0")/src"
dotnet build -c Release -nologo -v q
mkdir -p "$GAME/BepInEx/plugins"
# Si el juego está abierto tiene la DLL cargada: sobrescribirla en el sitio la corrompe
# para el proceso (BadImageFormatException). Copiamos aparte y renombramos: el juego
# sigue usando el fichero viejo y la versión nueva se carga al reiniciar.
DST="$GAME/BepInEx/plugins/PotionCraftGamepadStir.dll"
cp bin/Release/net472/PotionCraftGamepadStir.dll "$DST.new"
mv -f "$DST.new" "$DST"
if ps -eo comm | grep -qi "potion craft"; then
  echo "Aviso: el juego está abierto; la versión nueva se cargará al reiniciarlo."
fi
echo "Instalado en $GAME/BepInEx/plugins"
