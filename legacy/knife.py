"""Write a small, uncompressed XNA Color texture for the Scout projectile."""
import struct,sys
from pathlib import Path
reader=b'Microsoft.Xna.Framework.Content.Texture2DReader, Microsoft.Xna.Framework.Graphics, Version=4.0.0.0, Culture=neutral, PublicKeyToken=842cf8be1de50553'
art=[
'.....##.............',
'....#tt#...####.....',
'#####tt####wwww###..',
'#bbttttwwwwwwwwwww##',
'#bbttttsssssssssss##',
'#####tt####ssss###..',
'....#tt#...####.....',
'.....##.............']
colors=dict(zip('.#btws',['00000000','121124ff','734528ff','13dfcfff','fffdf4ff','74a4caff']))
pixels=bytes.fromhex(''.join(colors[k] for row in art for k in row))
assert len(pixels)==20*8*4
body=bytes([1,128|(len(reader)&127),len(reader)>>7])+reader+bytes(4)+bytes([0,1])+struct.pack('<5i',0,20,8,1,len(pixels))+pixels
(Path(sys.argv[1])/'Content/Graphics/Ammo/ScoutKnife.xnb').write_bytes(b'XNBw\x05\x00'+struct.pack('<I',10+len(body))+body)

# Gold filigree, pearl body and a flashing cross. Native 32px weapon art.
def holy(frame):
    grid=[['.']*32 for _ in range(32)]
    def rect(x,y,w,h,c):
        for j in range(y,y+h):
            for i in range(x,x+w):grid[j][i]=c
    for y in range(10,31):
        for x in range(5,27):
            d=(x-15.5)**2+(y-20)**2
            if d<=111:
                grid[y][x]='#' if d>91 else 'b' if d>75 else 'g' if d>60 else 's' if y>23 or x>20 else 'p'
    rect(13,2,6,10,'#');rect(10,5,12,5,'#')
    rect(14,3,4,9,'g');rect(11,6,10,3,'g')
    rect(15,3,2,8,'w');rect(11,6,9,1,'w')
    rect(11,10,10,3,'b');rect(12,10,8,2,'g')
    rect(14,13,4,16,'b');rect(15,13,2,16,'g')
    rect(7,19,18,4,'b');rect(7,19,18,2,'g')
    for j,w in enumerate([2,4,6,6,4,2]):
        rect(16-w//2,17+j,w,1,'#')
        if w>2:rect(17-w//2,17+j,w-2,1,['a','g','w'][frame])
    rect(10,15,3,2,'w')
    if frame:rect(23,5,1,5,'w');rect(21,7,5,1,'w')
    if frame==2:rect(6,10,1,5,'g');rect(4,12,5,1,'w')
    return grid
pal=dict(zip('.#bgpswa',['00000000','241632ff','a95e18ff','ffcc39ff','ffefcdff','bc9cc9ff','ffffffff','50f5edff']))
for name,frames in [('Ammo/HolyOrb',3),('Weapon/HolyBelt',1)]:
    data=bytes.fromhex(''.join(pal[k] for y in range(32) for f in range(frames) for k in holy(f)[y]))
    body=bytes([1,128|(len(reader)&127),len(reader)>>7])+reader+bytes(4)+bytes([0,1])+struct.pack('<5i',0,32*frames,32,1,len(data))+data
    (Path(sys.argv[1])/'Content/Graphics'/(name+'.xnb')).write_bytes(b'XNBw\x05\x00'+struct.pack('<I',10+len(body))+body)
