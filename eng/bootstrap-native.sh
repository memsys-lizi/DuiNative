#!/usr/bin/env sh
set -eu
root="${1:-$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)}"
vendor="$root/src/native/vendor"
mkdir -p "$vendor"

if [ ! -d "$vendor/cimgui/.git" ]; then
  git clone --recursive https://github.com/cimgui/cimgui.git "$vendor/cimgui"
fi
git -C "$vendor/cimgui" fetch origin docking_inter
git -C "$vendor/cimgui" checkout --detach fedb6d334a062705ec8f34ede1aff9409da406b1
git -C "$vendor/cimgui" submodule update --init --recursive

if [ ! -d "$vendor/yoga/.git" ]; then
  git clone https://github.com/react/yoga.git "$vendor/yoga"
fi
git -C "$vendor/yoga" fetch --tags origin
git -C "$vendor/yoga" checkout --detach v3.2.1
