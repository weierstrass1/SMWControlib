-- Screen-space oracle. Test tiles are {x, y, side, tile number, attributes}.
local rows = {
    {2,-5,8,0x21,0x03}, {-7,5,16,0x31,0x42}, {10,9,8,0x45,0x86},
    {-12,-8,16,0x62,0x04}, {5,7,8,0x13,0x43}, {72,-3,16,0x57,0x87}
}
local cases, totals, failures, examples = {}, {}, {}, {}
local variants = {"mixed","constant","single","empty","pair"}
local families = {"Normal","Cluster","Extended"}
local function add(f,v,p,x,y,flip,cam,mode)
    cases[#cases+1] = {f=f,v=v,p=p,x=x,y=y,flip=flip,cam=cam,mode=mode or "free"}
end
for f=1,3 do
    for _,x in ipairs({-330,-72,-65,-64,-16,-15,-8,-7,-1,0,80,254,255,256,319,320,500}) do
        for _,y in ipairs({-255,-16,-15,-8,-7,-1,0,96,223,224,239,250,510}) do
            for flip=0,3 do add(f,1,2,x,y,flip*4,0x1F8) end
        end
    end
    for v=1,5 do
        for p=0,2 do
            for flip=0,15 do
                add(f,v,p,80,90,flip*4,(p==1 and 0xFFFC or 0x307))
            end
        end
    end
    for _,xy in ipairs({{-16,-16},{-7,0},{0,-7},{255,223},{256,224}}) do
        for v=2,5 do add(f,v,0,xy[1],xy[2],12,0) end
    end
    if f>1 then
        for _,mode in ipairs({"one","full","rewind","newframe","badcursor"}) do
            add(f,1,2,90,40,0,0xFFFE,mode)
        end
    end
end

local mem = emu.memType.snesWorkRam
local function read(a) return emu.read(a,mem) end
local function put(a,v) emu.write(a,v & 255,mem) end
local slot = 3
local coords = {{0xE4,0x14E0,0xD8,0x14D4},{0x1E16,0x1E3E,0x1E02,0x1E2A},
                {0x171F,0x1733,0x1715,0x1729}}
local pool = {0x10,0x38,0x90,0xFC}
local function occupied(mode,offset)
    return mode=="full" or (mode=="one" and offset~=0x90)
        or (mode=="rewind" and offset~=0x10)
end
local function init(c)
    for a=0,15 do put(a,0xA5) end
    for a=0x200,0x49F do put(a,0xAA) end
    for a=0x201,0x3FD,4 do put(a,0xF0) end
    for _,o in ipairs(pool) do
        if occupied(c.mode,o) then put(0x201+o,111) end
    end
    put(0x13,0)
    put(0x1F50,c.mode=="newframe" and 255 or 0)
    local cursor = ({rewind=3,badcursor=253,newframe=2})[c.mode] or 0
    put(0x1F51,cursor)
    local wx,wy = c.cam+c.x,c.cam+5+c.y
    local t=coords[c.f]
    put(t[1]+slot,wx) put(t[2]+slot,wx>>8)
    put(t[3]+slot,wy) put(t[4]+slot,wy>>8)
    put(0x1A,c.cam) put(0x1B,c.cam>>8)
    put(0x1C,c.cam+5) put(0x1D,(c.cam+5)>>8)
    put(0x1504+slot,c.p) put(0x1510+slot,c.flip)
    put(0x64,0x20) put(0x190F+slot,0) put(0x15E9,slot)
    put(0x15EA+slot,0x18)
    put(0x60,(c.f-1)*5+c.v-1)
end
local function visible(x,y,n)
    return x<256 and x+n>0 and y<224 and y+n>0
end
local function descriptor(x,y,n,t,p)
    return string.format("(%d,%d %dx%d $%02X/$%02X)",x,y,n,n,t,p)
end
local function expected(c,formatTile)
    local tiles
    if c.v==1 then tiles=({{rows[1]}, {}, {rows[4],rows[5],rows[6]}})[c.p+1]
    elseif c.v==2 then tiles={rows[2]}
    elseif c.v==3 then tiles={rows[c.p+1]}
    elseif c.v==4 then tiles={}
    else
        local first=({1,2,4})[c.p+1]
        tiles={rows[first],rows[first+1]}
    end
    local fx=((c.flip&4)~=0) ~= ((c.flip&16)~=0)
    local fy=((c.flip&8)~=0) ~= ((c.flip&32)~=0)
    fx=fx and (c.v==1 or c.v==3)
    fy=fy and (c.v==1 or c.v==5)
    local out={}
    local limit=({full=0,one=1,rewind=1})[c.mode] or 4
    for _,t in ipairs(tiles) do
        local x,y,n,id,p=table.unpack(t)
        if c.v==5 then y,n,p=-4,8,0 end
        if fx then x=-x-n end
        if fy then y=c.v==5 and 3 or -y-n end
        x,y=c.x+x,c.y+y
        p=(p ~ (fx and 64 or 0) ~ (fy and 128 or 0)) | 0x20
        if visible(x,y,n) and #out<limit then
            out[#out+1]=(formatTile or descriptor)(x,y,n,id,p)
        end
    end
    return out
end
local function check(c)
    local actual,base={},c.f==1 and 0x300 or 0x200
    local ext=base==0x300 and 0x460 or 0x420
    local allowed={}
    if c.f==1 then for i=0x18,0x20,4 do allowed[i]=true end
    else for _,o in ipairs(pool) do allowed[o]=not occupied(c.mode,o) end end
    for o=0,252,4 do
        local x,y,t,p=read(base+o),read(base+o+1),read(base+o+2),read(base+o+3)
        local h=read(ext+o//4)
        local other=base==0x300 and 0x200 or 0x300
        local otherExt=ext==0x460 and 0x420 or 0x460
        if read(other+o)~=170 or read(other+o+1)~=240 or read(other+o+2)~=170
            or read(other+o+3)~=170 or read(otherExt+o//4)~=170 then
            return string.format("otra página OAM alterada, slot $%04X: %02X %02X %02X %02X",
                other+o,read(other+o),read(other+o+1),read(other+o+2),read(other+o+3))
        end
        if not allowed[o] then
            local originalY=c.f~=1 and occupied(c.mode,o) and 111 or 240
            -- Only the four configured slots can be occupied by the fixture.
            if o~=16 and o~=56 and o~=144 and o~=252 then originalY=240 end
            if x~=170 or y~=originalY or t~=170 or p~=170 or h~=170 then
                return "slot ajeno alterado "..o
            end
        elseif y~=240 then
            local n=(h&2)==0 and 8 or 16
            if (h&1)~=0 then x=x-256 end
            if y+n>256 then y=y-256 end
            if visible(x,y,n) then actual[#actual+1]=descriptor(x,y,n,t,p) end
        end
    end
    local want,got=table.concat(expected(c)," "),table.concat(actual," ")
    if want~=got then return "esperado ["..want.."] obtenido ["..got.."]" end
    if read(0x61)~=slot or (read(0x62)&0x30)~=0x30 or read(0x68)~=255 or read(0x69)~=31 then
        return "registro X, anchos o pila alterados"
    end
    if c.mode=="newframe" and (read(0x1F50)~=0 or read(0x1F51)~=3) then return "cursor de nuevo frame" end
end

-- Render the routine's output and a separately constructed reference through
-- the same PPU. Compare every output pixel after two complete frame boundaries.
local pictures={}
for f=1,3 do
    for _,sample in ipairs({{80,90,0},{80,90,4},{80,90,8},{80,90,12},
        {-72,40,0},{319,40,4},{320,40,4},{-2,-1,0},{250,219,0},{350,400,0}}) do
        pictures[#pictures+1]={f=f,v=1,p=2,x=sample[1],y=sample[2],
            flip=sample[3],cam=0x1FA,mode="free"}
    end
end
local pic,phase,frames,pixels,totalFailed,pictureFailed=0,nil,0,nil,0,0
local spriteRam=emu.memType.snesSpriteRam
local function backdrop(color)
    emu.write(0,color&255,emu.memType.snesCgRam)
    emu.write(1,color>>8,emu.memType.snesCgRam)
end
local function art()
    for a=0,65535 do
        local tile=a//32
        local row=(a%16)//2
        local pattern=((0x83 ~ tile) >> (row%4)) | (1 << ((tile+row)%8))
        emu.write(a,(a%2==0 and a%32<16) and pattern&255 or 0,emu.memType.snesVideoRam)
    end
    for index=0,255 do
        local color=index==0 and 0 or (31 | (((index//16)*3%32)<<5))
        emu.write(index*2,color&255,emu.memType.snesCgRam)
        emu.write(index*2+1,color>>8,emu.memType.snesCgRam)
    end
end
local function copyOam()
    for a=0,511 do emu.write(a,read(0x200+a),spriteRam) end
    for group=0,31 do
        local high=0
        for j=0,3 do high=high | ((read(0x420+group*4+j)&3) << (2*j)) end
        emu.write(512+group,high,spriteRam)
    end
end
local function reference(c)
    for a=0,543 do emu.write(a,(a<512 and a%4==1) and 240 or 0,spriteRam) end
    local tiles=expected(c,function(...) return {...} end)
    local high=0
    for i,tile in ipairs(tiles) do
        local x,y,n,t,p=table.unpack(tile)
        local a=(i-1)*4
        emu.write(a,x&255,spriteRam) emu.write(a+1,y&255,spriteRam)
        emu.write(a+2,t,spriteRam) emu.write(a+3,p,spriteRam)
        high=high | (((x<0 and 1 or 0) | (n==16 and 2 or 0)) << ((i-1)*2))
    end
    emu.write(512,high,spriteRam)
    return #tiles
end
local function preparePicture()
    pic=pic+1
    if pic>#pictures then
        print(string.format("PPU %d casos, %d fallos",#pictures,pictureFailed))
        print(string.format("TOTAL %d casos, %d fallos",#cases+#pictures,totalFailed+pictureFailed))
        emu.stop(totalFailed+pictureFailed>0 and 1 or 0)
        return
    end
    init(pictures[pic])
    for a=0x420,0x49F do put(a,0) end
    phase="draw"
    put(0x63,0)
end
emu.addEventCallback(function()
    if phase~="actual" and phase~="reference" then return end
    frames=frames+1
    if frames<3 then return end
    local buffer=emu.getScreenBuffer()
    -- At maximum speed the video output can still show an earlier frame.
    -- A blue/green backdrop identifies which OAM image actually reached it.
    local background=buffer[#buffer//2+128]
    local b,g=background&255,(background>>8)&255
    if (phase=="actual" and b<=g) or (phase=="reference" and g<=b) then
        if frames>180 then print("ERROR: pantalla desactualizada") emu.stop(2) end
        return
    end
    for j=1,#buffer do if buffer[j]==background then buffer[j]=0 end end
    if phase=="actual" then
        pixels=buffer
        reference(pictures[pic])
        backdrop(0x03E0)
        frames,phase=0,"reference"
    else
        local diff,lit=0,0
        for j=1,#buffer do
            if buffer[j]~=pixels[j] then diff=diff+1 end
            if (buffer[j]&0xFFFFFF)~=0 then lit=lit+1 end
        end
        local c=pictures[pic]
        if #buffer==0 or (c.x==80 and lit==0) then
            print("ERROR: imagen de referencia vacía") emu.stop(2) return
        end
        if diff>0 then
            pictureFailed=pictureFailed+1
            print(string.format("PIXEL %s (%d,%d) flip=$%02X: %d distintos",
                families[c.f],c.x,c.y,c.flip,diff))
        end
        preparePicture()
    end
end,emu.eventType.endFrame)

local i=0
local function nextCase()
    if phase=="draw" then
        copyOam()
        backdrop(0x7C00)
        frames,phase=0,"actual"
        put(0x63,1)
        return
    end
    if i>0 then
        local c=cases[i]
        local k=families[c.f].."/"..variants[c.v]
        totals[k]=(totals[k] or 0)+1
        local err=check(c)
        if err then
            failures[k]=(failures[k] or 0)+1
            if not examples[k] then
                examples[k]=true
                print(string.format("FAIL %s pose=%d x=%d y=%d flip=$%02X modo=%s %s",
                    k,c.p,c.x,c.y,c.flip,c.mode,err))
            end
        end
    end
    i=i+1
    if i>#cases then
        local failed=0
        for _,f in ipairs(families) do for _,v in ipairs(variants) do
            local k=f.."/"..v
            failed=failed+(failures[k] or 0)
            print(string.format("RESULT %s %d/%d fallos",k,failures[k] or 0,totals[k]))
        end end
        print(string.format("OAM %d casos, %d fallos",#cases,failed))
        totalFailed=failed
        art()
        preparePicture()
    else init(cases[i]) end
end
emu.addMemoryCallback(nextCase,emu.callbackType.exec,0x8100)
