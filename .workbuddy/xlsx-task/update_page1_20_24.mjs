import fs from "node:fs/promises";
import { FileBlob, SpreadsheetFile } from "@oai/artifact-tool";

const inputPath = "C:/Users/KiM/Documents/GitHub/CrestsEvolve/丝之歌纹章进化.已同步.xlsx";
const input = await FileBlob.load(inputPath);
const wb = await SpreadsheetFile.importXlsx(input);
const sheet = wb.worksheets.getItem("纹章功能开发");

const updates = {
  "SHA-031": {
    d: "蚤母卵（Flea Charm）白槽特殊功能：无需满血释放技能也减少丝线消耗；等级2：丝技能消耗降为2缕；等级3：降为1缕（蓝黄工具第3页）",
    f: "已接线",
    g: "Flea Charm 等级与白槽效果已实现（PlayerData.SilkSkillCost Postfix，待本机验证）",
  },
  "SHA-032": {
    d: "灵火提灯（Wisp Lantern）白槽特殊功能：召唤无丝线消耗；等级2：每2秒召唤一个；等级3：每1秒召唤一个（蓝黄工具第3页）",
    f: "已接线",
    g: "Wisp Lantern 等级与白槽效果已实现（HeroWispLantern 补丁，待本机验证）",
  },
};

const values = sheet.getUsedRange().values;
const rowByFeature = new Map();
for (let i = 1; i < values.length; i++) {
  if (values[i][0]) rowByFeature.set(String(values[i][0]), i + 1);
}

for (const [id, u] of Object.entries(updates)) {
  const row = rowByFeature.get(id);
  if (!row) {
    console.error(`missing row for ${id}`);
    process.exitCode = 1;
    continue;
  }
  sheet.getCell(row - 1, 3).values = [[u.d]];
  sheet.getCell(row - 1, 5).values = [[u.f]];
  sheet.getCell(row - 1, 6).values = [[u.g]];
  console.log(`updated ${id} @ row ${row}`);
}

// 扫描是否还有其他“待实现”行提到这 5 个工具（只报告，不猜测改写）。
const toolNames = ["长爪", "灵火提灯", "蚤母卵", "针徽", "罗盘", "Longneedle", "Wisp Lantern", "Flea Charm", "Pinstress", "Compass"];
for (let i = 1; i < values.length; i++) {
  const row = values[i];
  if (!row[0] || row[5] !== "待实现") continue;
  const text = row.slice(3).join(" ");
  const hit = toolNames.find((n) => text.includes(n));
  if (hit) console.log(`extra match ${row[0]} (${hit}) @ row ${i + 1}: ${String(row[3]).slice(0, 60)}`);
}

const threadId = "019fed12-b0d9-7fc1-a5d9-147bf840fd2e";
const outputDir = `outputs/${threadId}`;
await fs.mkdir(outputDir, { recursive: true });
const output = await SpreadsheetFile.exportXlsx(wb);
await output.save(`${outputDir}/丝之歌纹章进化.已同步-20-24.xlsx`);
await output.save("C:/Users/KiM/Documents/GitHub/CrestsEvolve/丝之歌纹章进化.已同步.xlsx");
console.log("saved 已同步-20-24 + overwrote 已同步");
