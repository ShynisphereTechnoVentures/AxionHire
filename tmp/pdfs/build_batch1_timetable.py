from pathlib import Path
from reportlab.lib import colors
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.units import mm
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, PageBreak, Table, TableStyle, HRFlowable

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "output/pdf/axionora_batch_1_course_timetable.pdf"
OUT.parent.mkdir(parents=True, exist_ok=True)

NAVY = colors.HexColor("#10243E")
BLUE = colors.HexColor("#176B87")
TEAL = colors.HexColor("#2AA198")
INK = colors.HexColor("#243447")
MUTED = colors.HexColor("#60758A")
LIGHT = colors.HexColor("#F5F8FA")
WHITE = colors.white

ss = getSampleStyleSheet()
ss.add(ParagraphStyle(name="TitleX", fontName="Helvetica-Bold", fontSize=25, leading=30, textColor=WHITE, spaceAfter=8))
ss.add(ParagraphStyle(name="SubX", fontName="Helvetica", fontSize=11, leading=16, textColor=colors.HexColor("#DDEAF1")))
ss.add(ParagraphStyle(name="H1X", fontName="Helvetica-Bold", fontSize=19, leading=23, textColor=NAVY, spaceAfter=8))
ss.add(ParagraphStyle(name="H2X", fontName="Helvetica-Bold", fontSize=12.5, leading=16, textColor=BLUE, spaceBefore=8, spaceAfter=5))
ss.add(ParagraphStyle(name="BodyX", fontName="Helvetica", fontSize=9.2, leading=13, textColor=INK, spaceAfter=6))
ss.add(ParagraphStyle(name="TH", fontName="Helvetica-Bold", fontSize=7.7, leading=9.5, textColor=WHITE))
ss.add(ParagraphStyle(name="TD", fontName="Helvetica", fontSize=7.4, leading=9.5, textColor=INK))
ss.add(ParagraphStyle(name="SmallX", fontName="Helvetica", fontSize=7.5, leading=10, textColor=MUTED))

def P(text, style="BodyX"):
    return Paragraph(text, ss[style])

def table(rows, widths, header=NAVY):
    t = Table(rows, colWidths=widths, repeatRows=1)
    t.setStyle(TableStyle([
        ("BACKGROUND", (0,0), (-1,0), header),
        ("GRID", (0,0), (-1,-1), 0.35, colors.HexColor("#C8D5DE")),
        ("VALIGN", (0,0), (-1,-1), "TOP"),
        ("ROWBACKGROUNDS", (0,1), (-1,-1), [WHITE, LIGHT]),
        ("LEFTPADDING", (0,0), (-1,-1), 5),
        ("RIGHTPADDING", (0,0), (-1,-1), 5),
        ("TOPPADDING", (0,0), (-1,-1), 5),
        ("BOTTOMPADDING", (0,0), (-1,-1), 5),
    ]))
    return t

def hf(canvas, doc):
    canvas.saveState()
    if doc.page > 1:
        canvas.setStrokeColor(colors.HexColor("#D6E0E7"))
        canvas.line(18*mm, 15*mm, 192*mm, 15*mm)
        canvas.setFillColor(MUTED)
        canvas.setFont("Helvetica", 7.5)
        canvas.drawString(18*mm, 10*mm, "Axionora Full-Stack Career Program | Batch 1")
        canvas.drawRightString(192*mm, 10*mm, f"Page {doc.page}")
    canvas.restoreState()

modules = [
    (1,"Professional & Digital Foundations","Learning Launch & Developer Mindset"),
    (2,"Professional & Digital Foundations","Computer, Web & Command-Line Essentials"),
    (3,"Professional & Digital Foundations","Programming Logic with JavaScript"),
    (4,"Professional & Digital Foundations","Git, Collaboration & Communication"),
    (5,"Frontend Web Engineering","Semantic HTML & Accessibility"),
    (6,"Frontend Web Engineering","CSS Foundations & Responsive Design"),
    (7,"Frontend Web Engineering","JavaScript for the Browser"),
    (8,"Frontend Web Engineering","APIs & Asynchronous Interfaces"),
    (9,"Frontend Web Engineering","Component-Based Frontend"),
    (10,"Frontend Web Engineering","Frontend Quality & Showcase"),
    (11,"Backend, Data & Cloud Engineering","C# & Object-Oriented Programming"),
    (12,"Backend, Data & Cloud Engineering","ASP.NET Core Web APIs"),
    (13,"Backend, Data & Cloud Engineering","SQL & Relational Data Modeling"),
    (14,"Backend, Data & Cloud Engineering","EF Core & Persistence"),
    (15,"Backend, Data & Cloud Engineering","Identity, Security & Authorization"),
    (16,"Backend, Data & Cloud Engineering","Architecture, Testing & Observability"),
    (17,"Backend, Data & Cloud Engineering","Containers, CI/CD & Cloud"),
    (18,"Backend, Data & Cloud Engineering","Full-Stack Integration Sprint"),
    (19,"Career Readiness, Capstone & Placement","DSA & Problem-Solving Practice"),
    (20,"Career Readiness, Capstone & Placement","System Design & Engineering Decisions"),
    (21,"Career Readiness, Capstone & Placement","Capstone Discovery & Build"),
    (22,"Career Readiness, Capstone & Placement","Resume, Portfolio & Professional Brand"),
    (23,"Career Readiness, Capstone & Placement","Interview & Workplace Communication"),
    (24,"Career Readiness, Capstone & Placement","Readiness Validation & Transition"),
]

story = []
cover = Table([
    [P("AXIONORA", "SubX")],
    [P("Batch 1 Course Timetable", "TitleX")],
    [P("24-week full-stack career program | Proposed evening schedule", "SubX")],
    [Spacer(1, 25*mm)],
    [P("This timetable turns the curriculum's weekly rhythm into a practical schedule for the first learner batch.", "SubX")],
    [Spacer(1, 75*mm)],
    [P("Proposed operating version | August 2026", "SubX")],
], colWidths=[174*mm])
cover.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,-1),NAVY),("LEFTPADDING",(0,0),(-1,-1),14*mm),("RIGHTPADDING",(0,0),(-1,-1),14*mm),("TOPPADDING",(0,0),(-1,-1),8*mm),("BOTTOMPADDING",(0,0),(-1,-1),8*mm)]))
story += [Spacer(1,8*mm), cover, PageBreak()]

story += [P("1. Batch Setup", "H1X"), HRFlowable(width="100%", thickness=2, color=TEAL, spaceAfter=8)]
story.append(P("The following values are a proposed first-batch configuration. The fixed class days and times should be confirmed before learner enrollment and mentor allocation."))
summary = [
    [P("Batch field","TH"), P("Proposed value","TH"), P("Note","TH")],
    [P("Batch name","TD"), P("Full-Stack Career Program - Batch 1","TD"), P("First pilot cohort","TD")],
    [P("Program duration","TD"), P("24 teaching weeks","TD"), P("Four tracks; one module per week","TD")],
    [P("Live class days","TD"), P("Monday, Wednesday, Friday","TD"), P("Three mentor-led sessions per week","TD")],
    [P("Live class time","TD"), P("6:30 PM - 8:00 PM IST","TD"), P("90-minute evening sessions","TD")],
    [P("Independent practice","TD"), P("Tuesday, Thursday, Saturday","TD"), P("30-45 minutes; Saturday may be longer","TD")],
    [P("Assignment deadline","TD"), P("Sunday, 8:00 PM IST","TD"), P("One reviewed artifact each week","TD")],
    [P("Recommended size","TD"), P("20-25 learners","TD"), P("Allows practical coaching and code review","TD")],
]
story.append(table(summary,[42*mm,60*mm,72*mm]))
story += [P("2. Recurring Weekly Timetable", "H1X"), HRFlowable(width="100%", thickness=2, color=TEAL, spaceAfter=8)]
weekly = [
    [P("Day","TH"), P("Time","TH"), P("Session","TH"), P("Expected output","TH")],
    [P("Monday","TD"), P("6:30-8:00 PM","TD"), P("Class A - Learn: retrieval, concept model, worked example, guided lab","TD"), P("Guided lab + exit ticket","TD")],
    [P("Tuesday","TD"), P("30-45 min flexible","TD"), P("AxiForge retrieval and independent practice","TD"), P("Practice attempts","TD")],
    [P("Wednesday","TD"), P("6:30-8:00 PM","TD"), P("Class B - Practise: paired task, debugging, review, mentor coaching","TD"), P("Corrected practice submission","TD")],
    [P("Thursday","TD"), P("30-45 min flexible","TD"), P("Targeted practice from mentor feedback","TD"), P("Retry or weak-skill exercise","TD")],
    [P("Friday","TD"), P("6:30-8:00 PM","TD"), P("Class C - Build: project integration, demo, feedback, planning","TD"), P("Project increment + demo","TD")],
    [P("Saturday","TD"), P("60-90 min flexible","TD"), P("Assignment build; optional mentor clinic","TD"), P("Assignment draft","TD")],
    [P("Sunday","TD"), P("By 8:00 PM","TD"), P("Final submission and weekly reflection","TD"), P("Reviewed artifact + reflection","TD")],
]
story.append(table(weekly,[24*mm,34*mm,78*mm,38*mm],BLUE))
story.append(P("Important: 'weekly rhythm' means this repeating timetable pattern. It does not mean a separate batch. Additional batches may use the same pattern at different clock times.", "SmallX"))

def calendar_page(title, rows):
    result = [P(title,"H1X"), HRFlowable(width="100%", thickness=2, color=TEAL, spaceAfter=8)]
    data = [[P("Week","TH"),P("Track","TH"),P("Module","TH"),P("Weekly milestone","TH")]]
    for week, track_name, module in rows:
        milestone = "Module checkpoint + reviewed artifact"
        if week in (4,10,18,24): milestone = "Track gate + mentor review"
        data.append([P(str(week),"TD"),P(track_name,"TD"),P(module,"TD"),P(milestone,"TD")])
    result.append(table(data,[14*mm,48*mm,72*mm,40*mm]))
    return result

story += [PageBreak()] + calendar_page("3. Batch Calendar - Weeks 1-12", modules[:12])
story += [PageBreak()] + calendar_page("4. Batch Calendar - Weeks 13-24", modules[12:])

story += [PageBreak(), P("5. Session and Attendance Tables", "H1X"), HRFlowable(width="100%", thickness=2, color=TEAL, spaceAfter=8)]
session = [
    [P("Minutes","TH"),P("Monday - Learn","TH"),P("Wednesday - Practise","TH"),P("Friday - Build","TH")],
    [P("0-10","TD"),P("Retrieval + objective","TD"),P("Retrieval + blocker check","TD"),P("Progress check + demo goal","TD")],
    [P("10-25","TD"),P("Concept and think-aloud","TD"),P("Worked correction","TD"),P("Integration briefing","TD")],
    [P("25-45","TD"),P("Guided lab","TD"),P("Paired practice","TD"),P("Project build","TD")],
    [P("45-70","TD"),P("Independent transfer task","TD"),P("Debugging + code review","TD"),P("Project build + coaching","TD")],
    [P("70-82","TD"),P("Compare solutions","TD"),P("Review quality and tradeoffs","TD"),P("Demo + peer feedback","TD")],
    [P("82-90","TD"),P("Exit ticket + practice","TD"),P("Targeted retry assigned","TD"),P("Weekly plan + submission check","TD")],
]
story += [P("Standard 90-minute session plan","H2X"), table(session,[20*mm,51*mm,51*mm,52*mm],BLUE)]
attendance = [
    [P("Attendance status","TH"),P("Definition","TH"),P("Required follow-up","TH")],
    [P("Present","TD"),P("Attends and participates in the session","TD"),P("No follow-up","TD")],
    [P("Late","TD"),P("Joins after the session start","TD"),P("Complete missed retrieval or setup task","TD")],
    [P("Absent - informed","TD"),P("Learner informs mentor before class","TD"),P("Watch/read lesson material and submit catch-up task","TD")],
    [P("Absent - uninformed","TD"),P("No notice and no attendance","TD"),P("Mentor check-in and recovery deadline","TD")],
    [P("At risk","TD"),P("Below 80% participation or two missed submissions","TD"),P("Documented recovery plan and weekly follow-up","TD")],
]
story += [P("Attendance and recovery rules","H2X"), table(attendance,[40*mm,64*mm,70*mm])]

story += [PageBreak(), P("6. Milestones and Scheduling Rules", "H1X"), HRFlowable(width="100%", thickness=2, color=TEAL, spaceAfter=8)]
milestones = [
    [P("Week","TH"),P("Gate","TH"),P("Evidence reviewed","TH"),P("Decision","TH")],
    [P("4","TD"),P("Foundation gate","TD"),P("Logic task, Git workflow, communication demo, attendance","TD"),P("Proceed or focused remediation","TD")],
    [P("10","TD"),P("Frontend gate","TD"),P("Responsive application, API use, accessibility and code review","TD"),P("Frontend proficiency status","TD")],
    [P("18","TD"),P("Backend/full-stack gate","TD"),P("Secure API, PostgreSQL, tests, deployment and integration sprint","TD"),P("Full-stack build readiness","TD")],
    [P("24","TD"),P("Final readiness gate","TD"),P("Capstone, assessments, interview, portfolio and improvement history","TD"),P("Graduate readiness profile","TD")],
]
story.append(table(milestones,[20*mm,42*mm,80*mm,32*mm]))
story.append(P("Holiday and cancellation rule","H2X"))
story.append(P("If a public holiday affects a live class, move the class to Saturday at 6:30 PM or the next agreed mentor slot. Do not combine two assessed modules into one week. If a mentor cancels, a replacement session must be scheduled before the Sunday assignment deadline."))
story.append(P("Batch creation rule","H2X"))
story.append(P("Batch 1 identifies the learner group. The timetable identifies when that group attends. Future morning, afternoon, or weekend batches can reuse the same 24-week curriculum while using different class times."))

doc = SimpleDocTemplate(str(OUT), pagesize=A4, leftMargin=18*mm, rightMargin=18*mm, topMargin=17*mm, bottomMargin=20*mm,
                        title="Axionora Batch 1 Course Timetable", author="Axionora")
doc.build(story, onFirstPage=hf, onLaterPages=hf)
print(OUT)
