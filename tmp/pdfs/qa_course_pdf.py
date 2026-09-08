from pathlib import Path
from PIL import Image, ImageChops
import pdfplumber

root = Path(__file__).resolve().parents[2]
pdf = root / "output/pdf/axionora_full_stack_course_curriculum_and_teaching_strategy.pdf"
renders = root / "tmp/pdfs/rendered"

issues = []
with pdfplumber.open(pdf) as doc:
    print(f"pages={len(doc.pages)}")
    for n, page in enumerate(doc.pages, 1):
        text = page.extract_text() or ""
        chars = page.chars
        if len(text.strip()) < 30:
            issues.append(f"page {n}: suspiciously little text")
        for c in chars:
            if c["x0"] < -0.5 or c["x1"] > page.width + 0.5 or c["top"] < -0.5 or c["bottom"] > page.height + 0.5:
                issues.append(f"page {n}: character outside page bounds")
                break
        print(f"page={n:02d} text_chars={len(text)} objects={len(chars)}")

for image_path in sorted(renders.glob("page-*.png")):
    im = Image.open(image_path).convert("RGB")
    bg = Image.new("RGB", im.size, "white")
    diff = ImageChops.difference(im, bg)
    bbox = diff.getbbox()
    if bbox is None:
        issues.append(f"{image_path.name}: blank raster")
        continue
    left, top, right, bottom = bbox
    edge = min(left, top, im.width-right, im.height-bottom)
    print(f"{image_path.name} size={im.width}x{im.height} content_bbox={bbox} min_edge={edge}")
    if left == 0 or top == 0 or right == im.width or bottom == im.height:
        issues.append(f"{image_path.name}: rendered content touches page edge")

if issues:
    print("ISSUES")
    for issue in issues:
        print(issue)
    raise SystemExit(1)
print("QA_PASS")
