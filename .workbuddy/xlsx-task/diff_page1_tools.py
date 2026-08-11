import json
import re

base = r"C:\Users\KiM\Documents\GitHub\CrestsEvolve\.workbuddy\xlsx-task\dump"
feats = json.load(open(base + r"\crest_features.json", encoding="utf-8"))
tools = json.load(open(base + r"\blue_yellow_tools.json", encoding="utf-8"))

tool_rows = []
for r in tools[1:]:
    if not r or not r[0] or " / " not in str(r[0]):
        continue
    cell_a = str(r[0])
    parts = cell_a.split(" / ")
    tool_id = parts[1].strip()
    name_cell = str(r[1] or "")
    zh = name_cell.split(" / ")[0].strip() if " / " in name_cell else name_cell
    tool_rows.append(
        {
            "id": tool_id,
            "zh": zh,
            "d": r[3] if len(r) > 3 else "",
            "e": r[4] if len(r) > 4 else "",
            "f": r[5] if len(r) > 5 else "",
            "g": r[6] if len(r) > 6 else "",
        }
    )

for row in feats[1:]:
    if len(row) < 6 or row[5] != "待实现":
        continue
    text = " ".join(str(x) for x in row[3:7] if x)
    hits = [t for t in tool_rows if t["zh"] and t["zh"] in text]
    if not hits:
        continue
    print(f"--- {row[0]} | {row[1]} | {row[2]}")
    print("  P1:", (row[3] or "").replace("\n", " "))
    for t in hits:
        print(f"  P3 [{t['id']}] D:", (t["d"] or "").replace("\n", " "))
        print(f"  P3 [{t['id']}] E:", (t["e"] or "").replace("\n", " "))
        print(f"  P3 [{t['id']}] F:", (t["f"] or "").replace("\n", " "))
        print(f"  P3 [{t['id']}] G:", (t["g"] or "").replace("\n", " "))
