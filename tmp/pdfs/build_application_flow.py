from reportlab.pdfgen import canvas
from reportlab.lib.pagesizes import A3, landscape
from reportlab.lib.colors import HexColor, white
from reportlab.pdfbase.pdfmetrics import stringWidth
from pathlib import Path

OUT = Path(r"D:\Products\Axionora\AxionoraEnv\AxiCore\output\pdf\AxiCore-Application-Flow.pdf")
OUT.parent.mkdir(parents=True, exist_ok=True)
W, H = landscape(A3)
c = canvas.Canvas(str(OUT), pagesize=(W, H))

INK = HexColor('#111827'); MUTED = HexColor('#566273'); LINE = HexColor('#AAB3C1')
BLUE = HexColor('#2563EB'); BLUE_BG = HexColor('#EAF2FF')
GREEN = HexColor('#07865C'); GREEN_BG = HexColor('#EAF8F2')
ORANGE = HexColor('#D66B12'); ORANGE_BG = HexColor('#FFF3E8')
PURPLE = HexColor('#7C3AED'); PURPLE_BG = HexColor('#F3ECFF')
GRAY_BG = HexColor('#F3F5F7'); DARK = HexColor('#172033')

def text(txt, x, y, size=10, color=INK, bold=False, align='left'):
    font = 'Helvetica-Bold' if bold else 'Helvetica'
    c.setFont(font, size); c.setFillColor(color)
    if align == 'center': c.drawCentredString(x, y, txt)
    elif align == 'right': c.drawRightString(x, y, txt)
    else: c.drawString(x, y, txt)

def wrap(txt, width, size=10, bold=False):
    font = 'Helvetica-Bold' if bold else 'Helvetica'; words = txt.split(); lines=[]; cur=''
    for w in words:
        trial = (cur + ' ' + w).strip()
        if stringWidth(trial, font, size) <= width: cur=trial
        else:
            if cur: lines.append(cur)
            cur=w
    if cur: lines.append(cur)
    return lines

def box(x, y, w, h, title, subtitle='', fill=GRAY_BG, stroke=LINE, number=None):
    c.setFillColor(fill); c.setStrokeColor(stroke); c.setLineWidth(1.2)
    c.roundRect(x, y, w, h, 8, fill=1, stroke=1)
    if number is not None:
        c.setFillColor(stroke); c.circle(x+18, y+h-18, 11, fill=1, stroke=0)
        text(str(number), x+18, y+h-22, 9, white, True, 'center')
        title_x=x+36; title_w=w-46
    else: title_x=x+12; title_w=w-24
    title_lines=wrap(title,title_w,10.5,True)
    ty=y+h-18
    for ln in title_lines[:2]: text(ln,title_x,ty,10.5,INK,True);ty-=12
    if subtitle:
        ty-=4
        for ln in wrap(subtitle,w-24,8.5)[:3]: text(ln,x+12,ty,8.5,MUTED);ty-=10

def arrow(x1,y1,x2,y2,color=LINE,dashed=False):
    c.setStrokeColor(color); c.setFillColor(color); c.setLineWidth(1.5)
    if dashed: c.setDash(4,3)
    else: c.setDash()
    c.line(x1,y1,x2,y2)
    import math
    a=math.atan2(y2-y1,x2-x1); l=7
    pts=[(x2,y2),(x2-l*math.cos(a-0.45),y2-l*math.sin(a-0.45)),(x2-l*math.cos(a+0.45),y2-l*math.sin(a+0.45))]
    p=c.beginPath();p.moveTo(*pts[0]);p.lineTo(*pts[1]);p.lineTo(*pts[2]);p.close();c.drawPath(p,fill=1,stroke=0);c.setDash()

# Header
c.setFillColor(DARK); c.rect(0,H-72,W,72,fill=1,stroke=0)
text('AXICORE APPLICATION FLOW',42,H-34,22,white,True)
text('Learning -> practice -> verified evidence -> hiring',42,H-55,11,HexColor('#C7D2E3'))
text('END-TO-END BUSINESS AND SYSTEM FLOW',W-42,H-45,9,HexColor('#7DD3FC'),True,'right')

left=42; right=W-42; lane_w=118; content_x=left+lane_w+18; content_w=right-content_x
lanes=[('ACCESS & TRUST',H-164,BLUE,BLUE_BG),('AXIPLUS - LEARNING',H-292,GREEN,GREEN_BG),('AXIFORGE - PRACTICE',H-452,ORANGE,ORANGE_BG),('AXIHIRE - CAREER',H-612,PURPLE,PURPLE_BG)]
for name, top, col, bg in lanes:
    y=top-86 if name=='ACCESS & TRUST' else top-116
    h=86 if name=='ACCESS & TRUST' else 116
    c.setFillColor(bg);c.setStrokeColor(col);c.setLineWidth(1);c.roundRect(left,y,lane_w,h,7,fill=1,stroke=1)
    words=name.split(' - ')
    text(words[0],left+lane_w/2,y+h/2+5,10,col,True,'center')
    if len(words)>1:text(words[1],left+lane_w/2,y+h/2-10,9,col,True,'center')

# Access lane
y1=H-244; bw=126; gap=26; xs=[content_x+i*(bw+gap) for i in range(6)]
access=[('Visit platform','Student, mentor, admin or recruiter'),('Register / log in','Email confirmation and password recovery'),('Shared identity','Authenticate and load product access'),('Resolve role','Student, mentor, admin or recruiter'),('Open portal','Route to the authorized product'),('Audit access','Trace user, tenant and product context')]
for i,(a,b) in enumerate(access):
    box(xs[i],y1,bw,64,a,b,BLUE_BG,BLUE,i+1)
    if i<5:arrow(xs[i]+bw,y1+32,xs[i+1],y1+32,BLUE)

# Learning lane
y2=H-402; xs2=[content_x+i*(145+34) for i in range(5)]
learn=[('Onboard student','Profile, plan, billing and learning goals'),('Follow learning plan','Tracks, modules, lessons and mentor sessions'),('Record activity','Attendance, assignments, payments and progress'),('Request practice','AxiPlus checks entitlement and signs launch token'),('Update dashboard','Combine learning and returned practice progress')]
for i,(a,b) in enumerate(learn):
    box(xs2[i],y2,145,82,a,b,GREEN_BG,GREEN,i+1)
    if i<4:arrow(xs2[i]+145,y2+41,xs2[i+1],y2+41,GREEN)

# Practice lane
y3=H-562; xs3=[content_x+i*(126+26) for i in range(6)]
practice=[('Validate launch','Verify signed token and entitlement'),('Choose activity','Coding problem, roadmap or assessment'),('Submit work','Code submission or assessment answers'),('Execute / score','Judge0 tests code; assessment service scores answers'),('Store history','Verdict, runtime, attempts and results'),('Recommend next step','Dashboard, roadmap and weak-topic guidance')]
for i,(a,b) in enumerate(practice):
    box(xs3[i],y3,126,84,a,b,ORANGE_BG,ORANGE,i+1)
    if i<5:arrow(xs3[i]+126,y3+42,xs3[i+1],y3+42,ORANGE)

# Career lane
y4=H-722; xs4=[content_x+i*(145+34) for i in range(5)]
career=[('Aggregate evidence','Learning, coding and assessment achievements'),('Update AxiPassport','Profile, documents and analytics snapshot'),('Expose safe summary','Recruiter sees verified evidence, not raw product data'),('Recruiter decision','Verify, add notes, invite or shortlist'),('Hiring workflow','Job application and candidate progression')]
for i,(a,b) in enumerate(career):
    box(xs4[i],y4,145,84,a,b,PURPLE_BG,PURPLE,i+1)
    if i<4:arrow(xs4[i]+145,y4+42,xs4[i+1],y4+42,PURPLE)

# Cross-lane arrows
arrow(xs[4]+bw/2,y1,xs2[0]+72,y2+82,BLUE)
arrow(xs2[3]+72,y2,xs3[0]+63,y3+84,GREEN)
arrow(xs3[5]+63,y3,xs2[4]+72,y2,ORANGE)
arrow(xs3[4]+63,y3,xs4[0]+72,y4+84,PURPLE)

# Data ownership rail
rail_y=34
c.setFillColor(DARK);c.roundRect(left,rail_y,right-left,58,7,fill=1,stroke=0)
text('DATA OWNERSHIP',left+18,rail_y+36,9,HexColor('#7DD3FC'),True)
data=[('AxiCoreDb','identity • access • tokens • audit'),('AxiPlusDb','learning • billing • mentoring'),('AxiForgeDb','practice • submissions • assessments'),('AxiHireDb','passport • jobs • recruiter workflow')]
dx=left+146
for i,(name,desc) in enumerate(data):
    text(name,dx+i*230,rail_y+37,9,white,True)
    text(desc,dx+i*230,rail_y+20,7.5,HexColor('#C7D2E3'))

text('Rule: each product writes to its own database; cross-product movement uses APIs, contracts, events or signed tokens.',W/2,12,8,MUTED,False,'center')
c.setTitle('AxiCore Application Flow'); c.setAuthor('Axionora'); c.showPage(); c.save()
print(OUT)
