from pathlib import Path
from PIL import Image, ImageChops
import pdfplumber

root = Path(__file__).resolve().parents[2]
pdf = root / "output/pdf/axionora_batch_1_course_timetable.pdf"
renders = root / "tmp/pdfs/batch1-two-rendered"
issues = []

with pdfplumber.open(pdf) as doc:
    print(f"pages={len(doc.pages)}")
    if len(doc.pages) != 6:
        issues.append(f"unexpected page count: {len(doc.pages)}")
    all_text = ""
    for n, page in enumerate(doc.pages, 1):
        text = page.extract_text() or ""
        all_text += text
        if len(text.strip()) < 40:
            issues.append(f"page {n}: insufficient text")
        for char in page.chars:
            if char["x0"] < -0.5 or char["x1"] > page.width + 0.5 or char["top"] < -0.5 or char["bottom"] > page.height + 0.5:
                issues.append(f"page {n}: text outside page bounds")
                break
        print(f"page={n} text_chars={len(text)}")
    for required in ["6:30 PM - 7:30 PM IST", "7:30 PM - 8:30 PM IST", "Session 1 - Technical", "Session 2 - Soft Skills", "Week 24"]:
        if required not in all_text:
            issues.append(f"missing required text: {required}")

images = sorted(renders.glob("page-*.png"))
if len(images) != 6:
    issues.append(f"unexpected render count: {len(images)}")
for path in images:
    im = Image.open(path).convert("RGB")
    bbox = ImageChops.difference(im, Image.new("RGB", im.size, "white")).getbbox()
    if not bbox:
        issues.append(f"{path.name}: blank")
        continue
    l,t,r,b = bbox
    if l == 0 or t == 0 or r == im.width or b == im.height:
        issues.append(f"{path.name}: content touches edge")
    print(f"{path.name} content_bbox={bbox}")

if issues:
    print("ISSUES")
    print("\n".join(issues))
    raise SystemExit(1)
print("QA_PASS")
