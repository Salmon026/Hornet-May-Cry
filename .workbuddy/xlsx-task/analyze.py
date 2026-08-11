import json
import collections

base = r"C:\Users\KiM\Documents\GitHub\CrestsEvolve\.workbuddy\xlsx-task\dump"
feats = json.load(open(base + r"\crest_features.json", encoding="utf-8"))
related = json.load(open(base + r"\crest_related.json", encoding="utf-8"))
tools = json.load(open(base + r"\blue_yellow_tools.json", encoding="utf-8"))

STATUS = 5
print("page1 status counts:", collections.Counter(r[STATUS] for r in feats[1:] if len(r) > STATUS))
print("page1 rows:", len(feats) - 1)

print("\n=== 待实现 rows ===")
for i, r in enumerate(feats[1:], start=2):
    if len(r) > STATUS and r[STATUS] == "待实现":
        print(
            f"{r[0]} | {r[1]} | {r[2]} | {r[3]} | UI={r[4]} | 备注={r[6] if len(r) > 6 else ''}"
        )

print("\n=== 蓝黄工具 sheet rows (A/B/D/E/F/G) ===")
for r in tools[1:]:
    if not r or not r[0]:
        continue
    print(f"{r[0]} | {r[1]} | D={r[3] if len(r)>3 else ''} | E={r[4] if len(r)>4 else ''} | F={r[5] if len(r)>5 else ''} | G={r[6] if len(r)>6 else ''}")
