"""Compile original transparent pixel tiles for XNA. Run after knife.py."""
from PIL import Image,ImageDraw,ImageFilter
from pathlib import Path
import math,struct,sys
root=Path(sys.argv[1])
reader=b'Microsoft.Xna.Framework.Content.Texture2DReader, Microsoft.Xna.Framework.Graphics, Version=4.0.0.0, Culture=neutral, PublicKeyToken=842cf8be1de50553'
def xnb(name,img):
 # XNA AlphaBlend expects premultiplied color even in the invisible padding.
 raw=img.convert('RGBa').tobytes()
 assert all(raw[j+3] or raw[j:j+3]==bytes(3) for j in range(0,len(raw),4))
 body=bytes([1,128|(len(reader)&127),len(reader)>>7])+reader+bytes(4)+bytes([0,1])+struct.pack('<5i',0,*img.size,1,len(raw))+raw
 (root/'Content/Graphics'/(name+'.xnb')).write_bytes(b'XNBw\x05\x00'+struct.pack('<I',10+len(body))+body)
def start(size=(32,32)):
 global im,d
 im=Image.new('RGBA',size);d=ImageDraw.Draw(im)
def finish():
 back=Image.new('RGBA',im.size,ink);back.putalpha(im.getchannel('A').filter(ImageFilter.MaxFilter(3)));back.alpha_composite(im);return back
def R(x,y,w,h,c):d.rectangle((x,y,x+w-1,y+h-1),fill=c)
def E(x,y,r,c):d.ellipse((x-r,y-r,x+r,y+r),fill=c)
def P(points,c):d.polygon(points,fill=c)
def L(points,c,w=1):d.line(points,fill=c,width=w)
ink='#191326';iron='#566178';steel='#a8bbca';ice='#f9ffff';brass='#f9bf38';red='#fc4a54';teal='#31f2dc';pink='#ff4095';lime='#abf54a'
start((32,22))
P([(2,18),(4,9),(9,6),(24,6),(28,10),(30,19)],'#ab5128');R(4,10,24,7,'#da7935');R(2,16,28,4,iron);R(2,16,28,1,steel)
L([(17,8),(18,4),(22,3)],iron,2);E(23,3,2,red);E(23,3,1,brass)
for x in [10,21]:
 E(x,13,5,ink);E(x,13,4,brass);E(x,13,3,'#285064');R(x-2,11,3,2,teal)
finish().save(root/'J5.png')
start((32,24))
P([(2,10),(4,4),(9,2),(17,5),(22,18),(6,18),(8,7)],pink)
P([(14,18),(19,6),(25,3),(30,6),(29,12),(25,8),(24,19)],teal)
L([(5,5),(9,3),(14,5)],'#ffaac1',2);R(4,17,24,4,'#793ba3')
for x in range(6,28,5):P([(x,16),(x+2,19),(x,21),(x-2,19)],brass)
for x in (3,28):E(x,11,2,brass);R(x-1,10,2,1,ice)
finish().save(root/'W6.png')
def belt(i,f,held):
 start();y=21 if held else 16;x=10 if held else 16
 if held:R(3,20,26,2,'#673c29');R(14,20,4,3,brass)
 r=4 if held else 9
 a=[brass,teal,red][f]
 if i==24:
  for k in [-1,0,1]:
   u=x+k*(r//2+1);R(u-1,y-r,3,2*r,red);R(u-1,y-r,1,2*r,'#ff9880')
  R(x-r,y-2,r*2+1,4,iron);R(x-1,y-1,3,2,a)
 elif i==25:
  P([(5,24),(11,17),(15,16),(13,20)],ice);L([(5,24),(8,21)],teal,2)
 elif i==48:
  R(5,18,10,6,iron);R(6,18,6,2,brass);R(14,17,3,2,teal);R(14,22,3,2,teal);L([(11,18),(8,21),(11,21),(9,24)],ice)
 else:
  c={26:'#a761cf',34:'#e16b37',35:'#8fa246',45:'#6e41ab',46:'#e3438b',47:'#15bece'}[i]
  if i==35:
   for j in range(8):
    t=j*math.pi/4;L([(x,y),(x+round((r+3)*math.cos(t)),y+round((r+3)*math.sin(t)))],steel,2)
  E(x,y,r,c);E(x,y,r-2,ink)
  if i==26:
   R(x-r,y-1,r*2,3,steel);E(x,y,r//2,lime);E(x,y,r//3,a)
  if i==34:
   P([(x-r,y),(x-r-3,y-4),(x-r+1,y-r-4),(x+2,y-r)],brass);R(x-1,y-r+1,3,2*r-1,iron);R(x-r+1,y-1,2*r-1,3,a)
  if i==35:E(x,y,r//2,a);R(x-1,y-r//2,2,r,red)
  if i==45:
   d.ellipse((x-r-3,y-r//3,x+r+3,y+r//3),outline=a,width=2);E(x,y,r//2,ink)
  if i==46:
   R(x-r,y-r,2*r,2*r,pink);R(x-2,y-2,4,4,ice);R(x-r,y-r,3,3,brass);R(x+r-3,y+r-3,3,3,brass)
  if i==47:
   P([(x-r//2,y-r//2),(x+r//2,y-r//2),(x-r//2,y+r//2),(x+r//2,y+r//2)],a)
  R(x-r//2,y-r+1,2,1,ice)
 if not held:
  L([(x,y-r),(x+1,4),(x+4,3)],steel,2);E(x+4,3,1+f%2,a)
 return finish()
def primary(i,f):
 start()
 if i in (49,50):
  tip=[22,30,28,23][f];h=[13,16,18,15][f]
  if i==49:
   L([(2,20),(tip-5,h)],'#b86b37',3);L([(2,19),(tip-5,h-1)],brass)
   P([(tip-10,h-4),(tip,h),(tip-10,h+4),(tip-8,h)],steel);L([(tip-9,h-2),(tip,h)],ice,2);R(tip-11,h-2,2,6,red)
  else:
   R(4,16,8,3,'#743b48');E(10,17,3,brass);L([(10,16),(tip,h)],ice,2);L([(10,17),(tip,h+1)],teal)
   if f==1:L([(17,13),(27,14)],steel)
  return finish()
 c=[['#ff8323',brass,'#f35932','#d68755',red,'#faad43'],[teal,lime,'#56bafb','#41ffd0','#11c99b','#85dff4'],['#9c95ff',lime,'#e96afa','#bb79ff','#6cff7c','#c57cff'],['#fca654',brass,'#fff499','#ffd17f','#f0b947',ice]][i//6][i%6] if i<24 else [red,brass,lime,'#fa6a25','#e3a04e',teal][(i-28)%6]
 k=i if i<24 else i-4
 t=k%6;z=k//6
 x=3-[0,2,1,0][f];y=16
 R(x+6,17,4,7,iron);R(x+7,19,2,4,c)
 R(x+3,14,16,5,iron);R(x+4,14,15,1,steel)
 if t in (0,3,5):R(x,13,5,8,c);R(x,13,2,8,steel)
 if t in (1,4):E(x+12,19,4,iron);E(x+12,19,2,c)
 if t==2:R(x+12,18,4,6,c);R(x+10,10,6,3,steel)
 if t==3:L([(x+5,14),(x+7,10),(x+13,10),(x+15,14)],c,2)
 if t==5:R(x+7,9,6,5,iron);R(x+8,10,4,2,c)
 if z==0:
  R(x+14,12,11,9,c);R(x+14,16,11,3,iron)
  for j in range(t%3+1):R(x+16+j*3,12,1,8,ink)
 elif z==1:
  P([(x+8,16),(x+12,12),(x+24,10+t),(x+19,17)],c);R(x+15,16,10,2,steel);R(x+5,15,6,2,c)
 elif z==2:
  R(x+12,15,15,2,steel);R(x+22,14,4,4,c);R(x+6,9,11,3,iron);R(x+14,8,3,5,c);R(x+9,12,2,2,steel)
 elif z==3:
  E(x+17,16,6,c);E(x+17,16,4,ink);E(x+17,16,2,ice);R(x+22,15,4,3,brass)
  for j in range(t+1):R(x+9+j*2,12-j%2*2,1,4,c)
 elif z==4:
  R(x+13,12,12,8,'#a34d2d');R(x+14,13,10,2,c);R(x+21,11,3,10,steel)
  for j in range(3):R(x+11+j*3,17,2,4,brass)
 else:
  c=[pink,teal,lime,brass,'#ff77ab','#69e6fa','#c29aff','#9c63ec','#ff575e'][i-36]
  R(x+4,14,12,4,c);R(x+14,15,11,2,ice)
  if i in (36,39,42):
   E(x+17,15,7,c);E(x+17,15,5,ink)
   for j in range({36:2,39:4,42:8}[i]):
    a=j*2*math.pi/{36:2,39:4,42:8}[i];L([(x+17,15),(x+17+5*math.cos(a),15+5*math.sin(a))],ice)
  elif i==37:L([(x+15,10),(x+23,16),(x+15,22)],c,3)
  elif i==38:L([(x+10,12),(x+14,9),(x+19,19),(x+24,10)],c,3)
  elif i==40:P([(x+13,13),(x+19,5),(x+25,13)],c)
  elif i==41:
   for j in range(3):R(x+14+4*j,9+j*2,3,5,c)
  elif i==43:E(x+19,16,7,c);E(x+19,16,5,ink);R(x+10,15,18,2,teal)
  else:
   for j in range(3):R(x+12+4*j,7+j*2,5,9,ice);R(x+13+4*j,10+j*2,3,3,red)
 # Individual receiver motifs and muzzle profiles.
 if i==0:R(x+16,20,8,3,steel)
 if i==1:P([(x+21,11),(x+27,16),(x+21,21)],brass)
 if i==3:R(x+22,9,4,14,steel)
 if i==4:R(x+17,9,7,2,red)
 if i==5:E(x+17,17,5,ink);E(x+17,17,3,red)
 if i==6:R(x+17,12,11,2,iron)
 if i==8:R(x+19,20,6,2,c)
 if i==9:E(x+17,15,4,ink);E(x+17,15,2,ice)
 if i==10:R(x+15,10,10,2,c);R(x+19,20,6,2,c)
 if i==11:E(x+20,14,5,brass);E(x+20,14,3,ink)
 if i==12:R(x+21,14,6,4,'#b87946')
 if i==13:R(x+15,19,12,2,lime)
 if i==14:R(x+16,14,9,4,ice);R(x+16,15,13,2,c)
 if i==15:P([(x+16,15),(x+24,9),(x+27,11),(x+20,16)],c)
 if i==16:R(x+10,7,9,3,ink);R(x+18,13,8,1,lime);R(x+18,18,8,1,lime)
 if i==17:E(x+19,16,6,'#5f388d');E(x+19,16,3,ice)
 if i==19:R(x+22,11,4,10,steel)
 if i==20:L([(x+13,12),(x+17,5),(x+21,12)],brass,2)
 if i==22:P([(x+15,10),(x+17,4),(x+19,10)],ice)
 if i==23:E(x+17,16,4,brass);E(x+17,16,2,ice)
 if i==28:R(x+22,15,6,2,steel)
 if i==29:P([(x+21,13),(x+27,9),(x+27,23),(x+21,19)],brass)
 if i==30:R(x+15,9,10,2,lime);R(x+15,21,10,2,lime)
 if i==31:E(x+16,14,4,red);E(x+16,14,2,brass)
 if i==32:R(x+14,8,5,5,iron);R(x+15,9,3,3,red)
 if i==33:R(x+21,8,6,15,iron);R(x+22,9,2,13,teal)
 if f==1:P([(26,14),(30,12),(29,16),(30,19),(26,17)],brass)
 if f==2:R(27,15,3,2,ice)
 return finish()
def strip(items):
 sheet=Image.new('RGBA',(32*len(items),32))
 for j,tile in enumerate(items):sheet.paste(tile,(32*j,0))
 return sheet
for i in range(51):
 if i==27:continue
 if i in [24,25,26,34,35,45,46,47,48]:
  tile=belt(i,0,True)
  if i not in [25,48]:xnb('Ammo/Orb'+str(i),strip([belt(i,j,False) for j in range(3)]))
 else:tile=strip([primary(i,j) for j in range(4)])
 xnb('Weapon/Kit'+str(i),tile)
# Shift gear and equipment. Weapon IDs mirror AddShift.
for j,key in enumerate(['P7','R8','W9','F10','D11','B12']):
 start((32,24));c=[brass,teal,'#526aaf','#96dcff',red,lime][j]
 E(16,15,12,c);R(4,12,24,9,c);R(3,18,26,4,iron);R(4,18,23,1,ice)
 if j==0:
  R(6,7,20,11,'#a45525');R(2,16,28,4,'#dc8a32');R(7,13,18,3,ink);E(17,14,3,brass)
 if j==1:
  R(6,9,20,9,'#fc8120');E(16,11,7,iron);E(16,11,5,brass);E(16,11,3,ice);L([(23,5),(28,4),(28,12)],teal,2)
 if j==2:
  R(4,11,24,10,steel);R(6,14,20,5,ink)
  for v in range(8,26,4):R(v,13,2,8,steel)
 if j==3:
  for v in range(4,31,5):E(v,17,3,ice)
  for v in (10,22):E(v,11,6,ink);E(v,11,5,teal);E(v-1,10,2,ice)
 if j==4:
  R(2,18,28,3,red);E(19,14,3,brass);P([(16,12),(10,4),(4,2),(14,2),(21,7),(20,12)],pink);R(9,12,16,4,ink)
 if j==5:
  R(2,11,28,3,brass);R(4,14,24,8,iron)
  for v in range(5,28,4):R(v,14,1,8,brass)
  R(4,17,24,1,brass);E(24,6,3,brass);R(24,3,2,7,ink)
 finish().save(root/(key+'.png'))
def shift(i,f):
 start();j=i-51;c=[brass,teal,'#849afa','#94deff',red,lime,steel,pink,teal][j//7]
 a=[red,brass,lime,teal,pink,ice,steel][j%7]
 if i>=108 or i<93 and j%7==6:
  R(3,19,26,3,iron);R(14,18,5,5,brass);E(9,19,6,c);R(6,16,7,7,ink)
  for k in range(4):
   if (i-50 if i<108 else i-99)&(1<<k):R(6+k%2*4,16+k//2*4,3,3,a)
 elif i in (66,73,79,81,83,95):
  y=[17,12,17,21][f];L([(5,17),(26,y)],steel,2 if i==81 else 4);R(7,12,3,10,c);R(21,y-(i%5+2),6,i%5+4,a)
 else:
  x=0 if f!=1 else -2;R(7+x,15,5,9,iron);R(6+x,11,13,8,c);R(8+x,12,9,2,ice)
  R(18+x,13,8+i%4,3+i%3,steel);R(23+x,11,3,6+i%4,a)
  for k in range(3):
   if (j%7+1)&(1<<k):R(9+x+3*k,8-j//7%3,2,5,a)
  R(11+x,16,6,2,ink);R(9+x,20,3,3,a)
  if f==1:E(28,15,2,brass)
 return finish()
for i in range(51,113):
 tile=shift(i,0) if i>=108 or i<93 and (i-51)%7==6 else strip([shift(i,f) for f in range(4)])
 xnb('Weapon/Kit'+str(i),tile)
