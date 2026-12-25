from reportlab.pdfgen.canvas import Canvas
from reportlab.pdfbase import pdfmetrics as fm
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.colors import HexColor
import csv,math
for t,n in [('b','Sans-Bold'),('r','Sans'),('m','SansMono-Bold')]:fm.registerFont(TTFont(t,'/usr/share/fonts/truetype/dejavu/DejaVu'+n+'.ttf'))
c=Canvas('MinerWarfare-Field-Guide-v8.pdf',pagesize=(612,792))
c.setTitle('Miner Warfare Legacy  /  Class Pack 8 field guide')
rows=list(csv.reader(open('Weapons.csv')))
white='#f1f6f9';muted='#aec2d5';navy='#0b131e';panel='#142333';gold='#ffcb57'
colors=['#ff954b','#36e6dc','#cb99ff',gold]
def box(x,y,w,h,col):
 c.setFillColor(HexColor(col));c.rect(x,792-y-h,w,h,fill=1,stroke=0)
def label(x,y,t,size=10,col=white,f='r',limit=550):
 assert fm.stringWidth(t,f,size)<limit,(t,fm.stringWidth(t,f,size))
 c.setFillColor(HexColor(col));c.setFont(f,size);c.drawString(x,792-y,t)
def page(i,col):
 box(0,0,612,792,navy);box(0,0,612,6,col)
 label(34,33,'MINER WARFARE   /   LEGACY',9,col,'m');label(439,33,'CLASS PACK 8    0%d / 07'%i,9,muted,'m')
 box(34,747,544,1,panel)
def pic(i,x,y,s):c.drawImage('art/class%d.png'%i,x,792-y-s,s,s)
import sys,struct
from pathlib import Path
from PIL import Image
from reportlab.lib.utils import ImageReader
root=Path(sys.argv[1])/'Content/Graphics'
def icon(i,x,y,size):
 name='Weapon/Kit'+str(i)
 if i in (24,26,34,35,45,46,47):name='Ammo/Orb'+str(i)
 if i==27:name='Ammo/HolyOrb'
 raw=(root/(name+'.xnb')).read_bytes()
 pos=13+((raw[11]&127)+128*raw[12])+6
 fmt,w,h,n,length=struct.unpack_from('<5i',raw,pos)
 im=Image.frombytes('RGBA',(w,h),raw[-length:])
 assert fmt==0 and h==32
 offset=32 if i in [49,50] else 0
 im=im.crop((offset,0,offset+32,32)).resize((size*4,size*4),Image.Resampling.NEAREST)
 c.drawImage(ImageReader(im),x,792-y-size,size,size,mask='auto')
page(1,gold)
label(34,86,'Choose your miner',34,white,'b')
label(35,114,'Ready up, then cycle with A / D or the left stick. Confirm with Space or Cross.',11)
for i,role in enumerate([0,1,2,3,5,6]):
 x=34+i%2*278;y=136+i//2*102
 box(x,y,266,93,panel);pic(role,x+6,y+6,81)
 label(x+95,y+40,['Heavy','Scout','Sniper','Cleric','Junker','Wildcard'][i],16,(colors+['#ffac68','#ff75ad'])[i],'b')
 label(x+95,y+63,['Armor and mining','Mobility and air jumps','Precise piercing shots','Healing and light rings','Explosives specialist','Unusual projectile paths'][i],10)
label(34,466,'Default',16,gold,'b');label(120,465,'Original stats and regular loot, including the three new weapons.',10)
label(34,486,'Random',11,gold,'b');label(120,486,'Roll once on confirmation. All seven choices have equal odds.',10)
label(34,516,'New in the regular pool',20,white,'b')
for j,i in enumerate([48,49,50]):
 a=rows[i];y=529+j*63
 box(34,y,544,58,panel);icon(i,42,y-2,60)
 label(115,y+23,'Épée' if i==50 else a[3],13,gold,'b')
 label(235,y+23,'TIER '+a[1]+'    /    '+('BELT' if i==48 else 'PRIMARY')+'    /    '+a[7]+' USES',10,muted,'m')
 label(115,y+42,a[9],10)
label(34,735,'R2 or left-click fires your primary. R1 or right-click uses your belt item.',10)
label(34,769,'A Taser reaches six tiles. Sparks mark a stunned player. Walls block all three attacks.',9,muted)
c.showPage()
bios=[
['150 HP. Your pickaxe hits 40% harder.','Armor restores a quarter of nonlethal HP loss, rounded down.'],
['Jump again in midair for 30% more upward speed than v6.','Land and let five seconds pass between air jumps.','A blue chevron flashes when the cooldown ends.'],
['Twin Sight and Split Lens pass through walls.','Enable the launcher laser to see your aim through walls.'],
['Deal 20% more damage and jump about 20% higher.','Recover 39 bonus HP every five seconds on average.','Dawn Pulse and Supernova fire rings of light through walls.'],
['85 HP. Resist 20% of blast damage. Class weapons hit 20% harder.','Belt drops are 50% more likely than for the first four classes.','Both special belt items can appear in any tier.'],
['Your chests use an exclusive pool. Each tier offers three','primaries and one belt, each with a 25% chance.','Pull and stun reach 12.7 tiles. Moon Cheese reaches nine.']]
for j,role in enumerate([0,1,2,3,5,6]):
 col=(colors+['#ffac68','#ff75ad'])[j];page(j+2,col)
 ids=list(range(j*6,j*6+6))+[24+j] if j<4 else list(range(28,36)) if j==4 else [36,37,38,45,39,40,41,46,42,43,44,47]
 pic(role,423,45,143);label(34,95,rows[ids[0]][0],34,col,'b')
 for q,line in enumerate(bios[j]):label(35,125+q*16,line,10.3,white,'r',380)
 label(35,199,'TIER    /    SLOT',9,col,'m');label(170,199,'WEAPON',9,col,'m');label(451,199,'DELAY     USES',9,col,'m')
 step=528//len(ids)
 for q,i in enumerate(ids):
  a=rows[i];y=210+q*step
  box(34,y,544,step-3,panel if q%2==0 else '#101e2e')
  belt=24<=i<28 or i in [34,35,45,46,47]
  label(44,y+step//2+2,a[1].upper()+' / '+('BELT' if belt else 'MAIN'),9,col,'m')
  icon(i,107,y+step//2-29,54)
  label(170,y+step//2-5,a[3],11.5,white,'b')
  label(170,y+step//2+11,a[9],9,muted,'r',400)
  label(460,y+step//2-5,a[6],10,white,'m');label(520,y+step//2-5,a[7],10,white,'m')
 label(34,769,('Class loot 25% per chest. Tier 2 splits that chance evenly across three items.' if j<4 else 'Belt odds by tier are 40.9%, 44.6% and 28.1%, including regular belts.' if j==4 else 'All miners start with a pickaxe. Gold chests still award gold.'),9,muted)
 label(34,742,'Delay is measured in game ticks. There are 60 ticks per second.',8,muted)
 c.showPage()
c.save()
