import fs from "node:fs/promises";
import { FileBlob, SpreadsheetFile } from "@oai/artifact-tool";

const xlsxPath = "C:/Users/KiM/Documents/GitHub/CrestsEvolve/丝之歌纹章进化.xlsx";
const input = await FileBlob.load(xlsxPath);
const wb = await SpreadsheetFile.importXlsx(input);
const sheet = wb.worksheets.getItem("纹章功能开发");

const updates = {
  "HUN-031": {
    d: "窃贼印记（Thief's Mark）白槽特殊功能：不会因受伤丢钱；等级2：敌人掉落念珠+80%（普通）、壳念珠+60%、珍珠+40%；等级3：+160%/+120%/+80%（蓝黄工具第3页）",
    f: "待实现",
    g: "对应蓝黄工具表 Thief Charm；白槽特殊功能与等级效果待接线",
  },
  "HUN-032": {
    d: "磁石胸针（Rosary Magnet）白槽特殊功能：可以吸引碎片；等级2：每个获取的念珠价值×2；等级3：×4（蓝黄工具第3页）",
    f: "待实现",
    g: "对应蓝黄工具表 Rosary Magnet",
  },
  "HUN-033": {
    d: "蛛丝弦（Musician Charm）白槽特殊功能：弹琴时不会消耗丝线；等级2：影响范围+50%、敌人/NPC唱歌时间+2.5~5秒；等级3：影响范围+100%、唱歌时间+5~10秒（蓝黄工具第3页）",
    f: "待实现",
    g: "对应蓝黄工具表 Musician Charm",
  },
  "HUN-034": {
    d: "丝速脚环（Sprintmaster）白槽特殊功能：在冲刺时不会消耗丝线；等级2：地面冲刺/疾跑速度+68%（搭配迅捷脊锁爬行+54%）；等级3：+102%（爬行+81%）（蓝黄工具第3页）",
    f: "待实现",
    g: "对应蓝黄工具表 Sprintmaster",
  },
  "HUN-036": {
    d: "熔岩钟（Lava Charm）白槽特殊功能：能抵御寒冷 debuff；等级2：触发保护后进入1秒冷却（热地板/热墙安全时间额外+7秒）；等级3：火焰/岩浆类伤害为0、热地板/热墙上不会受到伤害。护佑钟（Bell Bind）白槽特殊功能：治疗时不可选中、不能被打断；等级2/3：护盾范围伤害×2/×3（蓝黄工具第3页）",
    f: "已接线",
    g: "前5蓝工具等级/白槽效果已实现（BlueToolEffectPatches，待本机验证）；热地板安全时间部分待实测",
  },
  "HUN-037": {
    d: "亡虫囊（Dead Bug's Purse）：死亡时保留一半念珠（四舍五入），其余留在茧中；等级2：保留75%；等级3：保留99%（最少给茧内留下1颗）；白槽特殊功能：工具消耗后自动补充修复（蓝黄工具第3页）",
    f: "待实现",
    g: "对应蓝黄工具表 Dead Mans Purse；原描述90%与第3页不一致，已按第3页修正",
  },
  "HUN-038": {
    d: "储备缚丝（Reserve Bind）白槽特殊功能：可以在击败敌人后修复；等级2：免费治疗2次；等级3：免费治疗3次（蓝黄工具第3页）",
    f: "待实现",
    g: "对应蓝黄工具表 Reserve Bind",
  },
  "HUN-039": {
    d: "德鲁伊之眼/双瞳（Mosscreep Tool 1/2）：每次受击生成1/2个绿色丝球，累计2次受击转化为1/2缕完整丝线；等级2：2/4个；等级3：4/8个；白槽特殊功能：受击直接产生丝线。织光仪（White Ring）白槽特殊功能：丝线数量变化不会重置再生计时（蓝黄工具第3页）",
    f: "已接线",
    g: "Mosscreep Tool 1/2 等级与白槽效果已实现（BlueToolEffectPatches，待本机验证）",
  },
  "HUN-040": {
    d: "登极握爪（Wallcling）白槽特殊功能：在爬墙时飞针按上方向键改变释放角度为45度；等级2：使用一瞬间获得0.2s无敌；等级3：0.5s无敌（蓝黄工具第3页）",
    f: "待实现",
    g: "对应蓝黄工具表 Wallcling",
  },
  "BEA-031": {
    d: "裂痕面具（Fractured Mask）白槽特殊功能：碎面甲在击败敌人后修复；等级2：抵挡2次致死攻击、面具破碎后恢复一次；等级3：恢复2次（蓝黄工具第3页）",
    f: "待实现",
    g: "对应蓝黄工具表 Fractured Mask",
  },
  "BEA-032": {
    d: "爪镜/双生爪镜（Dazzle Bind / Dazzle Bind Upgraded）白槽特殊功能：爪镜效果会在受伤时触发；等级2/3：治疗闪光范围伤害×2/×3（蓝黄工具第3页）",
    f: "待实现",
    g: "对应蓝黄工具表 Dazzle Bind；原描述限定“强化状态”，第3页为受伤时触发",
  },
  "WIT-031": {
    d: "锯齿环（Brolly Spike）白槽特殊功能：锯齿环触发的攻击可以回丝线；等级2/3：旋转斩击伤害×2/×3（蓝黄工具第3页）",
    f: "待实现",
    g: "对应蓝黄工具表 Brolly Spike",
  },
  "WIT-033": {
    d: "记忆晶石（Revenge Crystal）白槽特殊功能：记忆晶石效果会在回血时触发；等级2/3：受击生成2/3个冰像（蓝黄工具第3页）",
    f: "待实现",
    g: "对应蓝黄工具表 Revenge Crystal",
  },
  "SHA-031": {
    d: "蚤母卵（Flea Charm）白槽特殊功能：无需满血释放技能也减少丝线消耗；等级2：丝技能消耗降为2缕；等级3：降为1缕（蓝黄工具第3页）",
    f: "待实现",
    g: "对应蓝黄工具表 Flea Charm",
  },
  "SHA-032": {
    d: "灵火提灯（Wisp Lantern）白槽特殊功能：召唤无丝线消耗；等级2：每2秒召唤一个；等级3：每1秒召唤一个（蓝黄工具第3页）",
    f: "待实现",
    g: "对应蓝黄工具表 Wisp Lantern",
  },
  "SHA-033": {
    d: "迅捷脊锁（Scuttlebrace）白槽特殊功能：可以在治疗时移动；等级2：使用一瞬间获得0.2s无敌；等级3：0.5s无敌（蓝黄工具第3页）",
    f: "待实现",
    g: "对应蓝黄工具表 Scuttlebrace",
  },
};

const values = sheet.getUsedRange().values;
const rowByFeature = new Map();
for (let i = 1; i < values.length; i++) {
  const id = values[i][0];
  if (id) rowByFeature.set(String(id), i + 1);
}

for (const [id, u] of Object.entries(updates)) {
  const row = rowByFeature.get(id);
  if (!row) {
    console.error(`missing row for ${id}`);
    process.exitCode = 1;
    continue;
  }
  sheet.getCell(row - 1, 3).values = [[u.d]]; // D 功能描述
  sheet.getCell(row - 1, 5).values = [[u.f]]; // F 实现状态
  sheet.getCell(row - 1, 6).values = [[u.g]]; // G 备注
  console.log(`updated ${id} @ row ${row}`);
}

const threadId = "019fed12-b0d9-7fc1-a5d9-147bf840fd2e";
const outputDir = `outputs/${threadId}`;
await fs.mkdir(outputDir, { recursive: true });
const output = await SpreadsheetFile.exportXlsx(wb);
await output.save(`${outputDir}/丝之歌纹章进化.xlsx`);
console.log(`saved ${outputDir}/丝之歌纹章进化.xlsx`);
