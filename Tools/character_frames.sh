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
for n in punch axe chainsaw greataxe; do   # 톱·원형 톱은 Tools/saw_weapons.lua
  rm -f "$OUT/${n}_"*.png
  "$A" -b "$SRC/플레이어_attack_$n.aseprite" --save-as "$OUT/${n}_{frame}.png"
done
"$A" -b --script-param out="$OUT/hand_0.png" --script Tools/hand.lua   # 무기 자루를 쥔 손
"$A" -b "$SRC/NPC.aseprite"             --save-as "$OUT/npc_{frame}.png"   # 상점 상인
"$A" -b "$SRC/플레이어 줍는 모션.gif"   --save-as "$OUT/pickup_{frame}.png"
ls "$OUT" | grep -c png

# ---- 나무 (성윤지): 번호 = 나무 단계. 1=초록(참나무·소나무), 1-2=초록(자작나무), 2=노랑(은행나무), 3=빨강(단풍나무), 4=갈색(밤나무), 5=검정(흑단나무) ----
# 서 있기(idle), 맞기(hit), 쓰러지기(death, 마지막 장이 그루터기)가 있음. 예전 통나무 캐릭터는 원본 파일만 남아 있음
T=Assets/Art/Trees
TO=Assets/Art/Trees/Frames
mkdir -p "$TO"
for n in 1 1-2 2 3 4 5; do
  "$A" -b "$T/나무 $n idle.aseprite" --save-as "$TO/tree${n}_idle_{frame}.png"
  # 맞기: 첫 장은 평소 그림이라 빼고 빨간 장만 (맞자마자 빨개지게)
  "$A" -b "$T/나무 $n hit.aseprite" --frame-range 1,2 --save-as "$TO/tree${n}_hit_{frame}.png"
done
for n in 1 2 5; do "$A" -b "$T/나무 $n death.aseprite" --save-as "$TO/tree${n}_death_{frame}.png"; done
# 쓰러지는 그림이 따로 없는 나무: 노란 나무 것에 색을 입힘
for n in 1-2 3 4; do
  "$A" -b --script-param src="$T/나무 $n idle.aseprite" --script-param out="$TO/tree${n}_death_" --script Tools/tree_death_recolor.lua
done
# 로딩 화면의 나무 = 초록 나무
for f in 0 1 2 3 4 5; do cp "$TO/tree1_idle_$f.png" "Assets/Art/UI/Loading/Resources/Loading/loading_tree_$f.png"; done
# 쓰러진 뒤 남는 통나무 조각 (여백 잘라냄)
for n in 1 2 5; do "$A" -b "$T/Drops/나무${n}이 죽었을 때 떨어지는 거.aseprite" --trim --save-as "$TO/tree${n}_drop.png"; done
ls "$TO" | grep -c png
