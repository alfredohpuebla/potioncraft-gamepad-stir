#!/usr/bin/env bash
# Compila el mod y lo copia a BepInEx/plugins del juego.
set -euo pipefail
export DOTNET_ROOT="$HOME/.dotnet" PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1
GAME="${GAME:-$HOME/.steam/steam/steamapps/common/Potion Craft}"
cd "$(dirname "$0")/src"
dotnet build -c Release -nologo -v q
mkdir -p "$GAME/BepInEx/plugins"
cp bin/Release/net472/PotionCraftGamepadStir.dll "$GAME/BepInEx/plugins/"
echo "Instalado en $GAME/BepInEx/plugins"
