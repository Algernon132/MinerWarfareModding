from reportlab.pdfgen.canvas import Canvas
from reportlab.pdfbase import pdfmetrics as fm
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.colors import HexColor
import csv,math
for t,n in [('b','Sans-Bold'),('r','Sans'),('m','SansMono-Bold')]:fm.registerFont(TTFont(t,'/usr/share/fonts/truetype/dejavu/DejaVu'+n+'.ttf'))
c=Canvas('MinerWarfare-Field-Guide-v6.pdf',pagesize=(612,792))
c.setTitle('Miner Warfare Legacy  /  Class Pack 6 field guide')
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
 label(34,33,'MINER WARFARE   /   LEGACY',9,col,'m');label(439,33,'CLASS PACK 6    0%d / 05'%i,9,muted,'m')
 box(34,747,544,1,panel)
def pic(i,x,y,s):c.drawImage('art/class%d.png'%i,x,792-y-s,s,s)
page(1,gold)
label(34,91,'Choose your miner',37,white,'b')
label(35,121,'Ready up in the lobby, then choose a class before the countdown.',12)
for i,lines in enumerate([['Break rock and','absorb hits.'],['Change direction','above a gap.'],['Shoot through cover','from a safe ledge.'],['Heal between fights','and radiate light.']]):
 x=34+278*(i%2);y=145+129*(i//2)
 box(x,y,266,119,panel);box(x,y,4,119,colors[i]);pic(i,x+9,y+10,99)
 label(x+116,y+42,rows[i*6][0],19,colors[i],'b')
 for j,l in enumerate(lines):label(x+116,y+67+17*j,l,10.5)
box(34,403,544,61,panel)
label(48,439,'Default',18,white,'b')
label(161,428,'Keep the original miner, movement, health and pickaxe.',11)
label(161,447,'Every weapon comes from the regular pool.',11,muted)
label(34,504,'Chest odds for the four specialist classes',18,white,'b')
box(34,523,408,11,muted);box(442,523,136,11,gold)
label(34,556,'75% regular weapons',12,muted,'b');label(406,556,'25% class weapons',12,gold,'b')
label(34,583,'Tiers 1 and 3 each offer two class weapons at 12.5% apiece.',11)
label(34,602,'Tier 2 offers two primary weapons and one belt explosive at 1 in 12 each.',11)
label(34,621,'Gold chests always give gold. Class gear stays visible during the tally.',11)
for i,(a,b) in enumerate([('Keyboard','A / D to cycle, Space to confirm, Esc to go back.'),('DualSense','Left / right to cycle, Cross to confirm, Circle to go back.'),('Shared input','Choose each miner in turn. Both can use the same class.')]):
 label(34,661+i*25,a,11,gold,'b');label(159,661+i*25,b,11)
label(34,736,'Launcher options include health bars and two fullscreen modes that preserve 16:9.',10,muted)
label(34,770,'If the controller moves the mouse, exit Steam before launching.',10,muted)
c.showPage()
bio=[
['150 HP and a slower stride. Your pickaxe deals 40%','more damage to blocks and players. Armor returns a','quarter of nonlethal HP loss, rounded down.'],
['Press jump again for half the usual upward speed.','Land and wait until five seconds have passed','since the last air jump. A blue chevron marks recharge.'],
['Take the high ground. Twin Sight and Split Lens pass','through walls without damaging them. Aim at the','tunnel behind the wall to catch a retreating miner.'],
['Self-healing adds 39 HP every five seconds on average,','up 30% from v4. Dawn Pulse and Supernova send rings','of golden shots through walls in every direction.']]
belt=['A wide blast deals up to 70 damage to terrain and 35 to miners.','Fast, straight throws stick after a short delay and explode in a small area.','Throw once. Press again to detonate, even in flight. Swapping it out cancels it.','A short fuse leads to a blast with double damage against players.']
for i in range(4):
 col=colors[i];page(i+2,col);pic(i,410,49,154)
 label(34,94,rows[6*i][0],35,col,'b')
 for j,t in enumerate(bio[i]):label(35,128+j*17,t,10.7,white,'r',368)
 label(34,203,'PRIMARY WEAPONS',10,col,'m')
 label(325,203,'SHOTS     SPREAD    DELAY    CLIP',10,muted,'m')
 for k in range(3):
  y=217+132*k
  box(34,y,544,122,panel);box(34,y,4,122,col)
  label(49,y+19,'TIER %d'%(k+1),9,col,'m')
  for j in range(2):
   a=rows[i*6+2*k+j]; yy=y+41+46*j
   label(49,yy,a[3],12,white,'b')
   label(49,yy+16,a[9],9.4,muted,'r',500)
   for l,n in enumerate([a[4],'360°' if a[5]=='180' else '±'+a[5]+'°',a[6],a[7]]):label([333,388,454,507][l],yy,n,10,white,'m')
   for angle in (range(0,360,30) if a[5]=='180' else [-int(a[5]),0,int(a[5])]):
    t=math.radians(angle)
    c.setStrokeColor(HexColor(col));c.setLineWidth(1);c.line(552,795-yy,552+12*math.cos(t),795-yy+12*math.sin(t))
 a=rows[24+i]
 box(34,617,544,98,panel);box(34,617,4,98,col)
 label(49,637,'TIER 2   /   BELT EXPLOSIVE',9,col,'m')
 label(49,661,a[3],14,white,'b');label(410,661,a[7]+' THROW'+('S' if a[7]!='1' else ''),11,col,'m')
 label(49,682,belt[i],10,white,'r',510)
 label(49,701,'Use R1 or right-click. Picking up a new belt item replaces the previous one.',9,muted)
 label(34,736,'Shots per trigger pull   /   Spread around aim   /   Delay in ticks   /   Clip capacity',9,muted)
 label(34,770,['Bore Charge deals up to 90 damage to blocks and 17 to miners.','Save the second jump to recover after a knockback.','The Sticky Bomb has one charge per pickup.','The rings contain 16 rays for Dawn Pulse and 32 for Supernova.'][i],10,col)
 c.showPage()
c.save()
