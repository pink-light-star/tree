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
# 공격 동작: 무기마다 따로 (무기 그림과 프레임 수·시간이 똑같음). punch 는 맨손
for n in punch axe chainsaw greataxe; do
  rm -f "$OUT/${n}_"*.png
  "$A" -b "$SRC/플레이어_attack_$n.aseprite" --save-as "$OUT/${n}_{frame}.png"
done
"$A" -b "$SRC/플레이어 줍는 모션.gif"   --save-as "$OUT/pickup_{frame}.png"
ls "$OUT" | grep -c png

# ---- 나무 캐릭터 (성윤지): 1=갈색(참나무·소나무), 2=흰색(자작나무), 3=분홍빛(단풍나무) ----
T=Assets/Art/Trees
TO=Assets/Art/Trees/Frames
mkdir -p "$TO"
"$A" -b "$T/나무 idle.gif"          --save-as "$TO/tree1_idle_{frame}.png"
"$A" -b "$T/나무1 run.gif"          --save-as "$TO/tree1_run_{frame}.png"
"$A" -b "$T/나무 hit.aseprite"      --save-as "$TO/tree1_hit_{frame}.png"
"$A" -b "$T/나무 death.gif"         --save-as "$TO/tree1_death_{frame}.png"
"$A" -b "$T/나무2 idle.gif"         --save-as "$TO/tree2_idle_{frame}.png"
"$A" -b "$T/나무 2 run.gif"         --save-as "$TO/tree2_run_{frame}.png"
"$A" -b "$T/나무2 hit.aseprite"     --save-as "$TO/tree2_hit_{frame}.png"
"$A" -b "$T/나무2 death.aseprite"   --save-as "$TO/tree2_death_{frame}.png"
"$A" -b "$T/나무 3 idle.gif"        --save-as "$TO/tree3_idle_{frame}.png"
"$A" -b "$T/나무 3 run.aseprite"    --save-as "$TO/tree3_run_{frame}.png"
"$A" -b "$T/나무 3 hit.aseprite"    --save-as "$TO/tree3_hit_{frame}.png"
"$A" -b "$T/나무 3 death.aseprite"  --save-as "$TO/tree3_death_{frame}.png"
# 쓰러진 뒤 남는 통나무 조각 (여백 잘라냄)
for n in 1 2 3; do "$A" -b "$T/Drops/나무${n}이 죽었을 때 떨어지는 거.aseprite" --trim --save-as "$TO/tree${n}_drop.png"; done
ls "$TO" | grep -c png
