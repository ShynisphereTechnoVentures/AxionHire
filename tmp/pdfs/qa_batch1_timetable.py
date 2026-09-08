from pathlib import Path
from PIL import Image, ImageChops
import pdfplumber

root = Path(__file__).resolve().parents[2]
pdf = root / "output/pdf/axionora_batch_1_course_timetable.pdf"
images = root / "tmp/pdfs/batch1-rendered"
issues = []

with pdfplumber.open(pdf) as doc:
    print(f"pages={len(doc.pages)}")
    if len(doc.pages) != 7:
        issues.append(f"unexpected page count: {len(doc.pages)}")
    for number, page in enumerate(doc.pages, 1):
        text = page.extract_text() or ""
        if len(text.strip()) < 40:
            issues.append(f"page {number}: little or no text")
        for char in page.chars:
            if char["x0"] < -0.5 or char["x1"] > page.width + 0.5 or char["top"] < -0.5 or char["bottom"] > page.height + 0.5:
                issues.append(f"page {number}: text outside page bounds")
                break
        print(f"page={number} text_chars={len(text)}")

rendered = sorted(images.glob("page-*.png"))
if len(rendered) != 7:
    issues.append(f"unexpected rendered page count: {len(rendered)}")
for path in rendered:
    im = Image.open(path).convert("RGB")
    diff = ImageChops.difference(im, Image.new("RGB", im.size, "white"))
    bbox = diff.getbbox()
    if not bbox:
        issues.append(f"{path.name}: blank page")
        continue
    l, t, r, b = bbox
    if l == 0 or t == 0 or r == im.width or b == im.height:
        issues.append(f"{path.name}: content touches page edge")
    print(f"{path.name} content_bbox={bbox}")

if issues:
    print("ISSUES")
    print("\n".join(issues))
    raise SystemExit(1)
print("QA_PASS")
