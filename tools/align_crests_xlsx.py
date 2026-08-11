#!/usr/bin/env python3
"""把 丝之歌纹章进化.xlsx 第2页（纹章相关）的亡怒规则对齐到 docs/03。

用法:
    python tools/align_crests_xlsx.py <源.xlsx> <目标.xlsx>

只做两件事：
1. 把猎手“亡怒plus”里的“中断清零。”替换为“受击不清空，时间归0才清空。”；
2. 追加“手动上+治疗且血量为1时把血量上限变为1后进入；自动进入只在上限变化时检测，上限为1即激活”。
3. 从野兽“亡怒之怒”单元格移除“血量上限为1时双状态叠加/持续时间”从句（该效果属亡怒plus）。
第3页（蓝黄工具）不修改（工具等级数据与亡怒无关，保持原样）。
"""

from __future__ import annotations

import re
import sys

import openpyxl


def main() -> int:
    if len(sys.argv) != 3:
        print(__doc__)
        return 2

    src, dst = sys.argv[1], sys.argv[2]
    wb = openpyxl.load_workbook(src)
    ws = wb[wb.sheetnames[0]]

    old = "中断清零。"
    new = "受击不清空，时间归0才清空。"
    changed = False
    for row in ws.iter_rows():
        for cell in row:
            if isinstance(cell.value, str) and old in cell.value:
                cell.value = cell.value.replace(old, new)
                changed = True

    hunter_cell = None
    for r in range(2, ws.max_row + 1):
        head = ws.cell(r, 1).value
        if head and str(head).startswith("亡怒plus"):
            hunter_cell = ws.cell(r, 2)
            break
    if hunter_cell is not None:
        extra = "；手动上+治疗且血量为1时把血量上限变为1后进入；自动进入只在上限变化时检测，上限为1即激活"
        if extra not in str(hunter_cell.value):
            hunter_cell.value = str(hunter_cell.value).rstrip() + extra
            changed = True

    for r in range(2, ws.max_row + 1):
        head = ws.cell(r, 1).value
        if head and str(head).startswith("亡怒之怒"):
            beast_cell = ws.cell(r, 5)
            if beast_cell.value and "双状态可以叠加" in str(beast_cell.value):
                beast_cell.value = re.sub(r"（血量上限为1时[^）]*）", "", str(beast_cell.value))
                changed = True
            break

    wb.save(dst)
    print(f"aligned {dst}; changed={changed}; sheets={wb.sheetnames}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
