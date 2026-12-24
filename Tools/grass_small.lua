-- 배경의 잔디 포기만 골라 작게 (0.7배). 꽃·돌·나무는 그대로
local OUT=app.params.out   -- 사용법: aseprite -b --script-param src=<원본 폴더> --script-param out=<결과 폴더> --script Tools/grass_small.lua (줄인 그림에 또 돌리면 더 작아짐)
local pc=app.pixelColor
local SCALE=0.7
-- 나무·꽃에 붙어 있어서 저절로 못 고르는 포기 (x, y, 폭, 높이)
local EXTRA={
  ["배경"]={{556,40,32,18},{1042,55,45,20},{36,222,28,18},{1284,470,34,24},{226,650,44,22},{110,600,30,19},{4,546,30,18}},
  ["배경2"]={{784,408,50,34},{580,560,50,32},{978,188,38,26}},
  ["배경_숲"]={{774,372,38,28},{986,472,44,26},{226,650,44,22},{1284,470,34,24},{1296,236,34,20},{4,546,30,20}},
}
for _,name in ipairs{"배경","배경_숲","배경2"} do
  local m=Image{fromFile=app.params.src.."/"..name..".png"} local W,H=m.width,m.height
  local function rgb(x,y) local c=m:getPixel(x,y) return pc.rgbaR(c),pc.rgbaG(c),pc.rgbaB(c) end
  -- 풀밭 바탕: 밝은 연두
  local function isBase(x,y) local r,g,b=rgb(x,y) return r>=146 and g>=205 and b<=132 and g-r>=35 and g-r<=75 end
  local function isTuft(x,y) local r,g,b=rgb(x,y) return g>r+40 and g>b+45 and g>=140 and r<150 end
  local seen={} local n,kept=0,{}
  local GAP=9
  for y=0,H-1 do for x=0,W-1 do local k=y*W+x if not seen[k] and not isBase(x,y) then
    local q={k} seen[k]=true local i=1 local x0,x1,y0,y1,ok,cnt=x,x,y,y,true,0
    while i<=#q do local cx,cy=q[i]%W,q[i]//W i=i+1 cnt=cnt+1
      if cx<x0 then x0=cx end if cx>x1 then x1=cx end if cy<y0 then y0=cy end if cy>y1 then y1=cy end
      if not isTuft(cx,cy) then local r,g,b=rgb(cx,cy) if not (g>r+15 and g>b+20 and g>=140) then ok=false end end
      for dy=-GAP,GAP do for dx=-GAP,GAP do local a,b=cx+dx,cy+dy if a>=0 and b>=0 and a<W and b<H then local z=b*W+a if not seen[z] and not isBase(a,b) then seen[z]=true q[#q+1]=z end end end end
    end
    local w,h=x1-x0+1,y1-y0+1
    if ok and cnt>=24 and w>=8 and w<=80 and h>=6 and h<=45 and x0>2 and y0>2 and x1<W-3 and y1<H-3 then kept[#kept+1]={x0,y0,w,h,cnt} end
  end end end
  for _,b in ipairs(EXTRA[name] or {}) do   -- 상자 안의 풀 색만으로 딱 맞게 줄임
    local x0,x1,y0,y1=9999,-1,9999,-1
    for y=b[2],b[2]+b[4]-1 do for x=b[1],b[1]+b[3]-1 do if isTuft(x,y) then x0=math.min(x0,x) x1=math.max(x1,x) y0=math.min(y0,y) y1=math.max(y1,y) end end end
    if x1>0 then kept[#kept+1]={x0,y0,x1-x0+1,y1-y0+1,0} end
  end
  local o=m:clone()
  for _,t in ipairs(kept) do local x0,y0,w,h=t[1],t[2],t[3],t[4]
    -- 풀과 그 둘레 2픽셀만 지우고, 양옆 바탕 색을 이어서 채움
    local near={}
    for y=y0,y0+h-1 do for x=x0,x0+w-1 do if isTuft(x,y) then for b=-2,2 do for a=-2,2 do near[(y+b)*W+x+a]=true end end end end end
    for y=math.max(0,y0-2),math.min(H-1,y0+h+1) do for x=math.max(0,x0-2),math.min(W-1,x0+w+1) do if near[y*W+x] then
      local l,r=x,x while near[y*W+l] do l=l-1 end while near[y*W+r] do r=r+1 end
      if l<0 then l=r end if r>=W then r=l end
      local k=(r==l) and 0 or (x-l)/(r-l) local r1,g1,b1=rgb(l,y) local r2,g2,b2=rgb(r,y)
      if not isBase(l,y) then k=1 elseif not isBase(r,y) then k=0 end
      o:drawPixel(x,y,pc.rgba(math.floor(r1+(r2-r1)*k+.5),math.floor(g1+(g2-g1)*k+.5),math.floor(b1+(b2-b1)*k+.5),255))
    end end end
    local nw,nh=math.floor(w*SCALE+.5),math.floor(h*SCALE+.5) local ox,oy=x0+(w-nw)//2,y0+h-nh
    for b=0,nh-1 do for a=0,nw-1 do local sx,sy=x0+math.floor((a+.5)*w/nw),y0+math.floor((b+.5)*h/nh) if isTuft(sx,sy) then o:drawPixel(ox+a,oy+b,m:getPixel(sx,sy)) end end end
  end
  print(name,#kept) o:saveAs(OUT.."/"..name..".png")
end
