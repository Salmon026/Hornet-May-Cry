from docx import Document

PATH = r"C:\Users\KiM\Documents\GitHub\CrestsEvolve\丝之歌纹章进化功能开发.docx"
BAD = "上限是6次（碎面甲破损或没装备则无法进入）；缚丝治疗技能除了进入强化模式还使碎面甲恢复次数+1；碎面甲hud显示恢复次数6/6，红色"
GOOD = ("1滴血且有9格红血且有碎面甲时按（下＋治疗）可以进入超级亡怒状态，血量上限变成只有一格白色面具，"
        "任何回血效果都能直接转换成碎面甲恢复次数（累计3点血增加一次），上限是6次"
        "（碎面甲破损或没装备则无法进入；缚丝治疗技能除了进入强化模式还使碎面甲恢复次数+1；"
        "碎面甲hud显示恢复次数6/6，红色）（坐椅子或死亡才能退出该状态，切换纹章不退出）（ui图标表示）")

doc = Document(PATH)
n = 0
for p in doc.paragraphs:
    if p.text.strip() == BAD:
        p.text = GOOD
        n += 1
        print("fixed L78")
doc.save(PATH)
print("fixed", n)
