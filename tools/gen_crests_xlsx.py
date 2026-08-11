# -*- coding: utf-8 -*-
"""从 docs/03_功能整合.md 生成 丝之歌纹章进化.xlsx。

- 数据源：docs/03_功能整合.md（唯一需求源），逐条提取 Feature ID / 分类 / 描述 / UI / 状态。
- 样式参照 丝之歌工具进化.xlsx：微软雅黑 Light 14、深蓝表头 FF1F4E79、细边框、居中换行。
- 状态列以 md 为准，备注列补充代码实际进展（依据 CHANGELOG 与 src/ 现状）。
- 重新生成会覆盖 丝之歌纹章进化.xlsx；md 更新后重跑本脚本即可。

用法: python tools/gen_crests_xlsx.py
"""
import math
import re
import sys
from collections import defaultdict
from copy import copy
from pathlib import Path

import openpyxl
from openpyxl.styles import Alignment, Border, Font, PatternFill, Side
from openpyxl.utils import get_column_letter

ROOT = Path(__file__).resolve().parent.parent
MD = ROOT / "docs" / "03_功能整合.md"
OUT = ROOT / "丝之歌纹章进化.xlsx"

# 表头
HEADERS = ["Feature ID", "纹章", "功能分类", "功能描述", "UI 参考", "实现状态", "备注"]
WIDTHS = {"A": 14, "B": 11, "C": 16, "D": 90, "E": 12, "F": 12, "G": 44}

# 状态 -> 底色（与工具 xlsx 的浅蓝/浅黄底同风格，按状态区分）
STATUS_FILL = {
    "已实现":      PatternFill("solid", fgColor="C6EFCE"),  # 绿
    "已接线":      PatternFill("solid", fgColor="C6EFCE"),  # 绿
    "部分实现":    PatternFill("solid", fgColor="FFF2CC"),  # 黄
    "开发中":      PatternFill("solid", fgColor="FCE4D6"),  # 橙
    "待探针":      PatternFill("solid", fgColor="F8CBAD"),  # 浅红
    "待用户确认":  PatternFill("solid", fgColor="F8CBAD"),  # 浅红
    "待确认":      PatternFill("solid", fgColor="F8CBAD"),  # 浅红
    "规划":        PatternFill("solid", fgColor="E4DFEC"),  # 浅紫
    "待实现":      PatternFill("solid", fgColor="F2F2F2"),  # 浅灰
    "备选需求":    PatternFill("solid", fgColor="E4DFEC"),  # 浅紫
}

# 代码实际进展备注（仅保留需要说明“有代码但不算完成/口径冲突”的条目；
# md 状态已同步的条目不重复写，避免 xlsx 与 docs/03 双份维护）
CODE_NOTES = {
    "HUN-005": "未实现；代码注释要求用攻击形状修饰 + 无敌租约实现，不永久修改原版冲刺攻击 prefab",
    "HUN-020": "亡怒共享框架 + 猎手策略已接线（0.25.2+），游戏内未验证",
    "HUN-022": "手动 上+治疗 且血量为 1 时把血量上限投影为 1（0.34.0，U：直写 PlayerData.maxHealth，未走 Prepatcher）",
    "HUN-024": "受击不清空，时间归 0 才清空（0.34.0）",
    "HUN-030": "0.11.0 样例 DiceCharmEnhancement 挂在未接入游戏的 DamagePipeline（死代码），需接入原版暴击判定",
    "MOT-001": "进强化阶段已实现；收割者加攻击/掉丝线球效果未实现",
    "MOT-002": "护盾结算已实现，但 shieldState.IsActive 无生产调用方置位，伤害取消未真正接线",
    "MOT-003": "随 MOT-002 实现；不足时退出强化的完整结算顺序待游戏内验证",
    "MOT-005": "未实现：丝线上限 99 逻辑未接入",
    "ARC-034": "0.11.0 Magazine 从未接入工具使用链（生产 0 引用），需 SYS-TOOL-011 探针后重新接线",
    "SYS-TOOL-010": "绑定候选已写入 config/game-bindings.json，需运行探针升级为 E1",
}

# 系统/拓展章节映射：章节名 -> 纹章列显示值
SECTION_MAP = {
    "2": "猎手", "3": "收割者", "4": "漫游者", "5": "野兽", "6": "女巫",
    "7": "建筑师", "8": "萨满", "9": "丝母纹章", "10": "诅咒纹章", "11": "无用之人",
    "12": "系统", "12.1": "系统", "13": "后续拓展", "14": "后续拓展", "15": "后续拓展", "16": "长期拓展",
}

STATUS_WORDS = ["已实现", "已接线", "部分实现", "开发中", "待探针", "待用户确认", "待确认", "规划", "备选需求", "待实现"]
ENTRY_RE = re.compile(r"^\*\s*`([A-Za-z-]+-\d+)`\s*([^：]+)：(.*)$")
SECTION_RE = re.compile(r"^##\s+([0-9.]+)\\?\.\s*(.*)$")
SUBSECTION_RE = re.compile(r"^###\s+(.*)$")


def split_status(text: str) -> str:
    """从状态文本里挑出状态词（如 '已实现（约束）' -> '已实现'）。"""
    for w in STATUS_WORDS:
        if text.startswith(w):
            return w
    return text.strip()


def extract_ui(desc: str) -> tuple[str, str]:
    """提取 'UI 参考X' 与 '（Xui）' 形式的 UI 参考，返回 (描述, UI参考)。"""
    ui = ""
    m = re.search(r"UI 参考([^；。，]+)", desc)
    if m:
        ui = m.group(1).strip()
        desc = desc.replace(m.group(0), "")
    m = re.search(r"（([^（）]*?)ui）", desc, re.IGNORECASE)
    if m:
        ui = ui or m.group(1).strip()
        desc = desc.replace(m.group(0), "")
    desc = desc.replace("；。", "。").replace("；.", ".")
    desc = re.sub(r"[；;。\s]+$", "", desc).strip()
    return desc, ui


def parse() -> list[dict]:
    rows = []
    section = ""
    subsection = ""
    for raw in MD.read_text(encoding="utf-8").splitlines():
        line = raw.strip()
        if not line:
            continue
        m = SECTION_RE.match(line)
        if m:
            section = m.group(1)
            subsection = ""
            continue
        m = SUBSECTION_RE.match(line)
        if m:
            subsection = m.group(1).strip()
            continue
        m = ENTRY_RE.match(line)
        if not m:
            continue
        fid, status_raw, desc = m.group(1), m.group(2), m.group(3).strip()
        crest = SECTION_MAP.get(section, section)
        desc = desc.replace("`", "").strip()
        desc, ui = extract_ui(desc)
        status = split_status(status_raw)
        note = CODE_NOTES.get(fid, "")
        rows.append({
            "fid": fid, "crest": crest, "subsection": subsection,
            "desc": desc, "ui": ui, "status": status, "note": note,
        })
    return rows


def est_height(desc: str, ui: str, note: str, width_desc: float) -> float:
    """估算行高：按全角字符折行数 * 行高。"""
    full = desc + ui + note
    chars_per_line = max(int(width_desc / 2), 8)  # 列宽单位≈半角字符，全角占 2
    lines = math.ceil(len(full) / chars_per_line)
    return max(30, min(lines * 20 + 10, 160))


def build(rows: list[dict]) -> None:
    wb = openpyxl.Workbook()
    ws = wb.active
    ws.title = "纹章功能开发"

    thin = Side(style="thin", color="BFBFBF")
    border = Border(left=thin, right=thin, top=thin, bottom=thin)
    center = Alignment(horizontal="center", vertical="center", wrap_text=True)
    left = Alignment(horizontal="left", vertical="center", wrap_text=True)

    # 表头
    head_font = Font(name="微软雅黑 Light", size=14, bold=True, color="FFFFFF")
    head_fill = PatternFill("solid", fgColor="1F4E79")
    for c, h in enumerate(HEADERS, 1):
        cell = ws.cell(1, c, h)
        cell.font = head_font
        cell.fill = head_fill
        cell.alignment = center
        cell.border = border
    ws.row_dimensions[1].height = 28

    body_font = Font(name="微软雅黑 Light", size=14)
    for col, w in WIDTHS.items():
        ws.column_dimensions[col].width = w

    for i, r in enumerate(rows, start=2):
        fill = STATUS_FILL.get(r["status"], PatternFill())
        values = [r["fid"], r["crest"], r["subsection"], r["desc"], r["ui"], r["status"], r["note"]]
        for c, v in enumerate(values, 1):
            cell = ws.cell(i, c, v)
            cell.font = body_font
            cell.border = border
            cell.alignment = center if c in (1, 2, 5, 6) else left
            if c == 6:
                cell.fill = fill
        ws.row_dimensions[i].height = est_height(r["desc"], r["ui"], r["note"], WIDTHS["D"])

    ws.freeze_panes = "A2"
    ws.auto_filter.ref = f"A1:{get_column_letter(len(HEADERS))}{len(rows) + 1}"
    wb.save(OUT)
    print(f"已生成 {OUT}：{len(rows)} 条功能条目")


def merge_build(path: Path, rows: list[dict]) -> None:
    """原位更新已有工作簿的“纹章功能开发”表，保留 Sheet1/蓝黄工具等其他 sheet。
    按 FID 顺序匹配旧行（同 FID 多行按文档顺序一一对应），新条目追加在末尾。"""
    wb = openpyxl.load_workbook(path)
    name = "纹章功能开发"
    if name not in wb.sheetnames:
        raise SystemExit(f"merge target missing {name} sheet")
    ws = wb[name]

    slots_by_fid: dict[str, list[int]] = defaultdict(list)
    for i in range(2, ws.max_row + 1):
        fid = ws.cell(i, 1).value
        if fid:
            slots_by_fid[str(fid)].append(i)
    consumed: dict[str, int] = defaultdict(int)
    template = [copy(ws.cell(2, c)._style) for c in range(1, 8)]
    next_row = ws.max_row + 1

    for r in rows:
        fid = r["fid"]
        if consumed[fid] < len(slots_by_fid[fid]):
            row_idx = slots_by_fid[fid][consumed[fid]]
            consumed[fid] += 1
        else:
            row_idx = next_row
            next_row += 1
            for c in range(1, 8):
                ws.cell(row_idx, c)._style = copy(template[c - 1])

        ws.cell(row_idx, 1, r["fid"])
        ws.cell(row_idx, 2, r["crest"])
        ws.cell(row_idx, 3, r["subsection"])
        ws.cell(row_idx, 4, r["desc"])
        ws.cell(row_idx, 5, r["ui"])
        ws.cell(row_idx, 6, r["status"])
        ws.cell(row_idx, 7, r["note"])
        fill = STATUS_FILL.get(r["status"])
        if fill:
            ws.cell(row_idx, 6).fill = fill
        ws.cell(row_idx, 6).alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
        ws.cell(row_idx, 6).border = Border(
            left=Side(style="thin", color="BFBFBF"), right=Side(style="thin", color="BFBFBF"),
            top=Side(style="thin", color="BFBFBF"), bottom=Side(style="thin", color="BFBFBF"))
        ws.row_dimensions[row_idx].height = est_height(r["desc"], r["ui"], r["note"], WIDTHS["D"])

    wb.save(path)
    print(f"已合并更新 {path}：{len(rows)} 条功能条目（保留其他 sheet）")


if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1] == "--merge":
        target = Path(sys.argv[2]).resolve() if len(sys.argv) > 2 else OUT
        merge_build(target, parse())
    elif len(sys.argv) > 1:
        OUT = Path(sys.argv[1]).resolve()
        build(parse())
    else:
        build(parse())
