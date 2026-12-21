#!/bin/bash
# 팀원 캐릭터 그림(aseprite/gif)을 프레임별 png 로 뽑기 → Assets/Art/Character/Frames/
#   bash Tools/character_frames.sh
# 그림을 고친 다음 이걸 다시 돌리고, 유니티 메뉴 Tree/Apply Team Art (배경·캐릭터) 를 누르면 됨.
cd "$(dirname "$0")/.."
A=/Applications/Aseprite.app/Contents/MacOS/aseprite
SRC=Assets/Art/Character
OUT=$SRC/Frames
mkdir -p "$OUT"
"$A" -b "$SRC/플레이어 idle.gif"        --save-as "$OUT/idle_{frame}.png"
"$A" -b "$SRC/플레이어 run.aseprite"    --save-as "$OUT/run_{frame}.png"
"$A" -b "$SRC/플레이어 attack.aseprite" --save-as "$OUT/attack_{frame}.png"
"$A" -b "$SRC/플레이어 줍는 모션.gif"   --save-as "$OUT/pickup_{frame}.png"
ls "$OUT" | grep -c png
