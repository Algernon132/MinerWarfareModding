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
