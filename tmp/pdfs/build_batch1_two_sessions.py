from pathlib import Path
from reportlab.lib import colors
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.units import mm
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, PageBreak, Table, TableStyle, HRFlowable

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "output/pdf/axionora_batch_1_course_timetable.pdf"
OUT.parent.mkdir(parents=True, exist_ok=True)
NAVY, BLUE, TEAL = colors.HexColor("#10243E"), colors.HexColor("#176B87"), colors.HexColor("#2AA198")
INK, MUTED, LIGHT = colors.HexColor("#243447"), colors.HexColor("#60758A"), colors.HexColor("#F5F8FA")

ss = getSampleStyleSheet()
ss.add(ParagraphStyle(name="TX", fontName="Helvetica-Bold", fontSize=25, leading=30, textColor=colors.white, spaceAfter=8))
ss.add(ParagraphStyle(name="SX", fontName="Helvetica", fontSize=11, leading=16, textColor=colors.HexColor("#DDEAF1")))
ss.add(ParagraphStyle(name="H1X", fontName="Helvetica-Bold", fontSize=18, leading=22, textColor=NAVY, spaceAfter=8))
ss.add(ParagraphStyle(name="H2X", fontName="Helvetica-Bold", fontSize=12, leading=15, textColor=BLUE, spaceBefore=7, spaceAfter=4))
ss.add(ParagraphStyle(name="BX", fontName="Helvetica", fontSize=9, leading=12.5, textColor=INK, spaceAfter=6))
ss.add(ParagraphStyle(name="THX", fontName="Helvetica-Bold", fontSize=7.4, leading=9, textColor=colors.white))
ss.add(ParagraphStyle(name="TDX", fontName="Helvetica", fontSize=7.1, leading=9, textColor=INK))
ss.add(ParagraphStyle(name="SMX", fontName="Helvetica", fontSize=7.4, leading=9.5, textColor=MUTED))

def P(x, s="BX"): return Paragraph(x, ss[s])
def T(rows, widths, head=NAVY):
    t = Table(rows, colWidths=widths, repeatRows=1)
    t.setStyle(TableStyle([
        ("BACKGROUND",(0,0),(-1,0),head),("GRID",(0,0),(-1,-1),0.35,colors.HexColor("#C8D5DE")),
        ("VALIGN",(0,0),(-1,-1),"TOP"),("ROWBACKGROUNDS",(0,1),(-1,-1),[colors.white,LIGHT]),
        ("LEFTPADDING",(0,0),(-1,-1),4.5),("RIGHTPADDING",(0,0),(-1,-1),4.5),
        ("TOPPADDING",(0,0),(-1,-1),4.5),("BOTTOMPADDING",(0,0),(-1,-1),4.5)]))
    return t
def hf(c,d):
    c.saveState()
    if d.page > 1:
        c.setStrokeColor(colors.HexColor("#D6E0E7")); c.line(18*mm,15*mm,192*mm,15*mm)
        c.setFillColor(MUTED); c.setFont("Helvetica",7.5)
        c.drawString(18*mm,10*mm,"Axionora Full-Stack Career Program | Batch 1")
        c.drawRightString(192*mm,10*mm,f"Page {d.page}")
    c.restoreState()

technical = [
"Learning Launch & Developer Mindset","Computer, Web & Command-Line Essentials","Programming Logic with JavaScript","Git, Collaboration & Communication",
"Semantic HTML & Accessibility","CSS Foundations & Responsive Design","JavaScript for the Browser","APIs & Asynchronous Interfaces","Component-Based Frontend","Frontend Quality & Showcase",
"C# & Object-Oriented Programming","ASP.NET Core Web APIs","SQL & Relational Data Modeling","EF Core & Persistence","Identity, Security & Authorization","Architecture, Testing & Observability","Containers, CI/CD & Cloud","Full-Stack Integration Sprint",
"DSA & Problem-Solving Practice","System Design & Engineering Decisions","Capstone Discovery & Build","Resume, Portfolio & Professional Brand","Interview & Workplace Communication","Readiness Validation & Transition"]
soft = [
"Self-awareness, goals and growth mindset","Time management, learning habits and accountability","Clear speaking, active listening and asking questions","Team norms, collaboration and receiving feedback",
"Professional email, chat and status updates","Presentation structure and audience awareness","Critical thinking and explaining reasoning","Negotiation and handling disagreement","Meeting participation and action ownership","Demo confidence and constructive feedback",
"Professional vocabulary and workplace communication","Requirements clarification and stakeholder questions","Analytical thinking and explaining data","Documentation, handover and knowledge sharing","Ethics, privacy and responsible decisions","Ownership, reliability and escalation",
"Remote-work discipline and cross-functional teamwork","Sprint review, retrospective and team improvement","Aptitude reasoning and explaining steps","Presenting architecture and defending tradeoffs","Leadership, delegation and project communication","Resume stories, networking and personal brand","Behavioral interviews and technical explanation","Workplace readiness, negotiation and 90-day planning"]
tracks = ["Foundations"]*4 + ["Frontend"]*6 + ["Backend, Data & Cloud"]*8 + ["Career & Placement"]*6

story=[]
cover=Table([[P("AXIONORA","SX")],[P("Batch 1 Course Timetable","TX")],[P("Two sessions per live teaching day: Technical + Soft Skills","SX")],[Spacer(1,28*mm)],[P("Session 1: 60 minutes technical | Session 2: 60 minutes soft skills","SX")],[Spacer(1,72*mm)],[P("Revised operating version | August 2026","SX")]],colWidths=[174*mm])
cover.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,-1),NAVY),("LEFTPADDING",(0,0),(-1,-1),14*mm),("RIGHTPADDING",(0,0),(-1,-1),14*mm),("TOPPADDING",(0,0),(-1,-1),8*mm),("BOTTOMPADDING",(0,0),(-1,-1),8*mm)]))
story += [Spacer(1,8*mm),cover,PageBreak()]

story += [P("1. Batch Configuration","H1X"),HRFlowable(width="100%",thickness=2,color=TEAL,spaceAfter=8)]
summary=[[P("Batch field","THX"),P("Approved structure","THX"),P("Operating note","THX")],
[P("Batch","TDX"),P("Full-Stack Career Program - Batch 1","TDX"),P("First pilot cohort","TDX")],
[P("Duration","TDX"),P("24 teaching weeks","TDX"),P("One technical module and one soft-skill focus each week","TDX")],
[P("Live days","TDX"),P("Monday, Wednesday and Friday","TDX"),P("Two sessions on every live day","TDX")],
[P("Session 1","TDX"),P("6:30 PM - 7:30 PM IST","TDX"),P("60-minute technical session","TDX")],
[P("Session 2","TDX"),P("7:30 PM - 8:30 PM IST","TDX"),P("60-minute soft-skill session","TDX")],
[P("Assignment deadline","TDX"),P("Sunday, 8:00 PM IST","TDX"),P("Technical artifact plus short professional reflection","TDX")],
[P("Recommended size","TDX"),P("20-25 learners","TDX"),P("Supports practice, role-play and feedback","TDX")]]
story += [T(summary,[40*mm,62*mm,72*mm]),P("2. Weekly Live-Class Timetable","H1X"),HRFlowable(width="100%",thickness=2,color=TEAL,spaceAfter=8)]
weekly=[[P("Day","THX"),P("Session 1 - Technical<br/>6:30-7:30 PM","THX"),P("Session 2 - Soft Skills<br/>7:30-8:30 PM","THX"),P("Evidence","THX")],
[P("Monday","TDX"),P("Concept, demonstration and guided technical lab","TDX"),P("Soft-skill concept, model and guided activity","TDX"),P("Technical exit ticket + communication activity","TDX")],
[P("Wednesday","TDX"),P("Technical practice, debugging and mentor coaching","TDX"),P("Role-play, discussion, writing or speaking practice","TDX"),P("Corrected solution + observed skill practice","TDX")],
[P("Friday","TDX"),P("Technical build, integration and demonstration","TDX"),P("Presentation, peer feedback and professional reflection","TDX"),P("Project increment + presentation evidence","TDX")]]
story += [T(weekly,[23*mm,57*mm,57*mm,37*mm],BLUE),P("Independent work timetable","H2X")]
ind=[[P("Day","THX"),P("Time","THX"),P("Activity","THX"),P("Output","THX")],
[P("Tuesday","TDX"),P("30-45 min","TDX"),P("AxiForge retrieval and technical practice","TDX"),P("Practice attempts","TDX")],
[P("Thursday","TDX"),P("30-45 min","TDX"),P("Technical retry plus soft-skill reflection","TDX"),P("Corrected solution + reflection","TDX")],
[P("Saturday","TDX"),P("60-90 min","TDX"),P("Assignment build and optional clinic","TDX"),P("Assignment draft","TDX")],
[P("Sunday","TDX"),P("Due 8:00 PM","TDX"),P("Final submission and weekly reflection","TDX"),P("Reviewed evidence","TDX")]]
story += [T(ind,[27*mm,32*mm,76*mm,39*mm],TEAL),P("This is one batch timetable. Additional batches may follow the same two-session pattern at different times.","SMX")]

def calendar(title,start,end):
    rows=[[P("Week","THX"),P("Track","THX"),P("Session 1: Technical focus","THX"),P("Session 2: Soft-skill focus","THX"),P("Gate","THX")]]
    for i in range(start-1,end):
        gate="Weekly checkpoint"
        if i+1 in (4,10,18,24): gate="Track gate"
        rows.append([P(str(i+1),"TDX"),P(tracks[i],"TDX"),P(technical[i],"TDX"),P(soft[i],"TDX"),P(gate,"TDX")])
    return [P(title,"H1X"),HRFlowable(width="100%",thickness=2,color=TEAL,spaceAfter=8),T(rows,[12*mm,30*mm,52*mm,56*mm,24*mm])]
story += [PageBreak()] + calendar("3. Batch Calendar - Weeks 1-12",1,12)
story += [PageBreak()] + calendar("4. Batch Calendar - Weeks 13-24",13,24)

story += [PageBreak(),P("5. Standard 60-Minute Session Plans","H1X"),HRFlowable(width="100%",thickness=2,color=TEAL,spaceAfter=8)]
techplan=[[P("Minutes","THX"),P("Technical activity","THX"),P("Purpose","THX")],
[P("0-5","TDX"),P("Retrieval question and outcome","TDX"),P("Activate prior learning and set the technical goal","TDX")],
[P("5-18","TDX"),P("Concept model and mentor demonstration","TDX"),P("Show the method and expert thinking","TDX")],
[P("18-38","TDX"),P("Guided technical practice","TDX"),P("Practise with prompts and immediate correction","TDX")],
[P("38-55","TDX"),P("Independent task, debugging or build increment","TDX"),P("Transfer the skill with reduced support","TDX")],
[P("55-60","TDX"),P("Exit ticket and next practice","TDX"),P("Check understanding and assign next action","TDX")]]
softplan=[[P("Minutes","THX"),P("Soft-skill activity","THX"),P("Purpose","THX")],
[P("0-5","TDX"),P("Professional scenario and objective","TDX"),P("Connect the skill to work situations","TDX")],
[P("5-15","TDX"),P("Mentor model and quality criteria","TDX"),P("Make effective behavior visible","TDX")],
[P("15-40","TDX"),P("Role-play, discussion, writing or presentation","TDX"),P("Create observable performance evidence","TDX")],
[P("40-55","TDX"),P("Feedback and immediate retry","TDX"),P("Use feedback to improve performance","TDX")],
[P("55-60","TDX"),P("Reflection and workplace action","TDX"),P("Record improvement and next application","TDX")]]
story += [P("Session 1 - Technical","H2X"),T(techplan,[22*mm,91*mm,61*mm],BLUE),P("Session 2 - Soft Skills","H2X"),T(softplan,[22*mm,91*mm,61*mm],TEAL)]

story += [PageBreak(),P("6. Attendance, Assessment and Scheduling Rules","H1X"),HRFlowable(width="100%",thickness=2,color=TEAL,spaceAfter=8)]
att=[[P("Rule","THX"),P("Technical session","THX"),P("Soft-skill session","THX")],
[P("Attendance","TDX"),P("Recorded separately for Session 1","TDX"),P("Recorded separately for Session 2","TDX")],
[P("Weekly evidence","TDX"),P("Lab, practice, project or assessment","TDX"),P("Role-play, writing, presentation or reflection","TDX")],
[P("Missed session","TDX"),P("Complete recording/material and technical catch-up task","TDX"),P("Complete scenario task and mentor-observed retry","TDX")],
[P("At-risk trigger","TDX"),P("Two missed technical sessions or submissions","TDX"),P("Two missed soft-skill sessions or evidence tasks","TDX")],
[P("Mastery review","TDX"),P("Correctness, quality, testing and explanation","TDX"),P("Clarity, listening, professionalism, collaboration and improvement","TDX")]]
story += [T(att,[38*mm,68*mm,68*mm]),P("Scheduling rules","H2X")]
for rule in [
"A public-holiday replacement class keeps both sessions together: 6:30-7:30 PM technical and 7:30-8:30 PM soft skills.",
"If only one trainer is unavailable, reschedule that 60-minute session without cancelling the other session.",
"Do not merge the technical and soft-skill assessments into one score; report both dimensions and then calculate overall readiness.",
"Allow a 5-minute operational handover inside the boundary between sessions, but preserve 60 minutes of planned learning for each session through punctual starts and prepared materials."]:
    story.append(P("- "+rule))

doc=SimpleDocTemplate(str(OUT),pagesize=A4,leftMargin=18*mm,rightMargin=18*mm,topMargin=17*mm,bottomMargin=20*mm,title="Axionora Batch 1 Course Timetable - Two Sessions",author="Axionora")
doc.build(story,onFirstPage=hf,onLaterPages=hf)
print(OUT)
