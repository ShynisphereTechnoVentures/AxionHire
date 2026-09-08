from pathlib import Path
from PIL import Image, ImageChops
import pdfplumber

root = Path(__file__).resolve().parents[2]
pdf = root / "output/pdf/axionora_batch_1_course_timetable.pdf"
renders = root / "tmp/pdfs/batch1-two-rendered"
issues = []
with pdfplumber.open(pdf) as doc:
    text_all = "\n".join((p.extract_text() or "") for p in doc.pages)
    if len(doc.pages) != 6: issues.append("unexpected page count")
    for n, page in enumerate(doc.pages, 1):
        text = page.extract_text() or ""
        if len(text.strip()) < 40: issues.append(f"page {n}: insufficient text")
        if any(c["x0"] < -0.5 or c["x1"] > page.width + 0.5 or c["top"] < -0.5 or c["bottom"] > page.height + 0.5 for c in page.chars):
            issues.append(f"page {n}: text outside page")
    for required in ["6:30 PM - 7:30 PM IST", "7:30 PM - 8:30 PM IST", "Session 1 - Technical", "Session 2 - Soft Skills", "Readiness Validation & Transition"]:
        if required not in text_all: issues.append(f"missing: {required}")
images = sorted(renders.glob("page-*.png"))
if len(images) != 6: issues.append("unexpected render count")
for path in images:
    im = Image.open(path).convert("RGB")
    bbox = ImageChops.difference(im, Image.new("RGB", im.size, "white")).getbbox()
    if not bbox: issues.append(f"{path.name}: blank")
    elif bbox[0] == 0 or bbox[1] == 0 or bbox[2] == im.width or bbox[3] == im.height: issues.append(f"{path.name}: edge contact")
if issues:
    print("\n".join(issues)); raise SystemExit(1)
print("QA_PASS: 6 pages; required session times, both session types, final module, page bounds, and raster margins verified")
