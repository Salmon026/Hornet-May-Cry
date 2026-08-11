import fs from "node:fs/promises";
import { FileBlob, SpreadsheetFile } from "@oai/artifact-tool";

const inputPath = "C:/Users/KiM/Documents/GitHub/CrestsEvolve/丝之歌纹章进化.已同步.xlsx";
const wb = await SpreadsheetFile.importXlsx(await FileBlob.load(inputPath));
const sheet = wb.worksheets.getItem("纹章功能开发");
const values = sheet.getUsedRange().values;

const row = values.findIndex((r) => r[0] === "WIT-032") + 1;
if (!row) {
  console.error("WIT-032 not found");
  process.exit(1);
}

sheet.getCell(row - 1, 3).values = [[
  "纯净花环（Maggot Charm）白槽特殊功能：可以在击败敌人后修复；等级2：花环在治疗后修复；等级3：花环不会损坏（完全免疫泥虫感染）（蓝黄工具第3页）",
]];
sheet.getCell(row - 1, 5).values = [["已接线"]];
sheet.getCell(row - 1, 6).values = [[
  "Maggot Charm 等级与白槽效果已实现（AddToMaggotCharmTimer/DidMaggotCharmHit Prefix + HealResolved/EnemyKilled 修复，待本机验证）",
]];
console.log("updated WIT-032 @ row", row);

const threadId = "019fed12-b0d9-7fc1-a5d9-147bf840fd2e";
const outputDir = `outputs/${threadId}`;
await fs.mkdir(outputDir, { recursive: true });
const output = await SpreadsheetFile.exportXlsx(wb);
await output.save(`${outputDir}/丝之歌纹章进化.已同步-18-19.xlsx`);
await output.save("C:/Users/KiM/Documents/GitHub/CrestsEvolve/丝之歌纹章进化.已同步.xlsx");
console.log("saved 已同步-18-19 + overwrote 已同步");
