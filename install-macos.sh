#!/bin/sh
# Installs Happ Kill Switch on macOS and opens it. No administrator rights, no network settings touched.
set -eu

main() {
  [ "$(uname -s)" = Darwin ] || { echo "Этот установщик только для macOS."; exit 1; }
  major=$(sw_vers -productVersion | cut -d. -f1)
  [ "$major" -ge 12 ] || { echo "Нужна macOS 12 или новее."; exit 1; }

  # hw.optional.arm64 is 1 on Apple Silicon even inside a Rosetta terminal
  if [ "$(sysctl -n hw.optional.arm64 2>/dev/null || echo 0)" = 1 ]; then arch=arm64; else arch=x64; fi

  url="https://github.com/singlentity/happ-killswitch/releases/latest/download/HappKillSwitch-macos-$arch.tar.gz"
  tmp=$(mktemp -d)
  trap 'rm -rf "$tmp"' EXIT

  echo "Скачиваю Happ Kill Switch ($arch)…"
  curl -fL --progress-bar -o "$tmp/app.tar.gz" "$url"
  tar -xzf "$tmp/app.tar.gz" -C "$tmp"
  codesign --verify --deep --strict "$tmp/HappKillSwitch.app" || { echo "Архив повреждён, установка отменена."; exit 1; }

  dir=/Applications
  [ -w "$dir" ] || { dir="$HOME/Applications"; mkdir -p "$dir"; }
  rm -rf "$dir/HappKillSwitch.app"
  mv "$tmp/HappKillSwitch.app" "$dir/"
  echo "Готово: $dir/HappKillSwitch.app"
  open "$dir/HappKillSwitch.app"
}

main
