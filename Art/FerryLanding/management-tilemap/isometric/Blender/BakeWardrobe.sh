#!/bin/sh
# Reuse one high-resolution staging buffer. Publish only the approved sheets.
set -eu
studio=$(CDPATH= cd "$(dirname "$0")" && pwd)
blender=${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}
stage=$(mktemp -d)
echo "Staging at $stage"
mkdir -p "$stage/sheets" "$stage/review"
node "$studio/CheckHallGait.mjs"
for model in Arthur Hunter Guard
do
  "$blender" -b "$studio/$model.blend" --python-exit-code 1 -P "$studio/CheckArthur.py"
done
bake_part() {
  model=$1
  part=$2
  variant=${3:-$1}
  "$blender" -b "$studio/$model.blend" --python-exit-code 1 \
    -P "$studio/BakeArthur.py" -- "$stage/render" --part "$part" --variant "$variant" --size 5 --tga
  node "$studio/PackArthur.mjs" "$stage/render" "$stage/sheets/$part$variant.png"
}
bake_part Arthur Body Base
for model in Arthur Hunter Guard
do
  for part in Body Face Hair
  do
    bake_part "$model" "$part"
  done
done
bake_part Hunter Beard
bake_part Guard Beard
bake_part Hunter Overlay
node "$studio/CheckWardrobe.mjs" "$stage/sheets" --seal
node "$studio/CheckWardrobe.mjs" "$stage/sheets" --review "$stage/review"
echo "Ready for review in $stage/review and $stage/sheets"
