-- 무기를 들고만 있을 때 자루 위에 얹는 손 (공격 모션의 동그란 손과 같은 모양, 7x7)
local rows={"..###..",".#ooo#.","#ooooo#","#ooooo#","#ooooo#",".#ooo#.","..###.."}
local m=Image(7,7,ColorMode.RGB)
for y=1,7 do for x=1,7 do local c=rows[y]:sub(x,x)
  if c=="#" then m:drawPixel(x-1,y-1,app.pixelColor.rgba(0,0,0)) elseif c=="o" then m:drawPixel(x-1,y-1,app.pixelColor.rgba(255,255,255)) end end end
m:saveAs(app.params.out)
