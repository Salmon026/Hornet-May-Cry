import json, os
from openpyxl import load_workbook
from docx import Document

BASE = r"C:\Users\KiM\Documents\GitHub\CrestsEvolve"
OUT = os.path.join(BASE, r".workbuddy\xlsx-task\fresh")
os.makedirs(OUT, exist_ok=True)

xlsx = os.path.join(BASE, "丝之歌纹章进化.xlsx")
wb = load_workbook(xlsx, data_only=True, read_only=True)
print("SHEETS:", wb.sheetnames)
for ws in wb.worksheets:
    print(f"  {ws.title}: max_row={ws.max_row} max_col={ws.max_column}")

# Dump every sheet fully to JSON
for ws in wb.worksheets:
    rows = []
    for row in ws.iter_rows(values_only=True):
        rows.append(list(row))
    # trim trailing all-None rows
    while rows and all(c is None for c in rows[-1]):
        rows.pop()
    path = os.path.join(OUT, f"sheet_{ws.title}.json")
    with open(path, "w", encoding="utf-8") as f:
        json.dump(rows, f, ensure_ascii=False, indent=1)
    print(f"wrote {path}: {len(rows)} rows")

# Docx extraction
docx = os.path.join(BASE, "丝之歌纹章进化功能开发.docx")
doc = Document(docx)
lines = []
for p in doc.paragraphs:
    if p.text.strip():
        lines.append(p.text)
for ti, table in enumerate(doc.tables):
    lines.append(f"\n=== TABLE {ti} ({len(table.rows)}x{len(table.columns)}) ===")
    for r in table.rows:
        cells = [c.text.strip().replace("\n", " ") for c in r.cells]
        lines.append(" | ".join(cells))
text = "\n".join(lines)
with open(os.path.join(OUT, "docx_text.txt"), "w", encoding="utf-8") as f:
    f.write(text)
print("docx paragraphs(tables):", len(doc.paragraphs), len(doc.tables), "chars:", len(text))
