import fs from "node:fs/promises";
import { FileBlob, SpreadsheetFile } from "@oai/artifact-tool";

const inputPath = "C:/Users/KiM/Documents/GitHub/CrestsEvolve/丝之歌纹章进化.xlsx";
const wb = await SpreadsheetFile.importXlsx(await FileBlob.load(inputPath));
const sheet = wb.worksheets.getItem("纹章功能开发");
const values = sheet.getUsedRange().values;

const row = values.findIndex((r) => r[0] === "HUN-035") + 1;
if (!row) {
  console.error("HUN-035 not found");
  process.exit(1);
}

sheet.getCell(row - 1, 3).values = [[
  "撬赃钩（Thief Claw）白槽特殊功能：在使用 Clawline（丝线爪击/飞针）时不消耗丝线；等级2：第三段伤害=基础针刺伤害的0.5倍；等级3：=基础针刺伤害（蓝黄工具第3页）",
]];
sheet.getCell(row - 1, 5).values = [["已接线"]];
sheet.getCell(row - 1, 6).values = [[
  "Thief Claw 等级/白槽效果已接线：Clawline 伤害倍率走 RepresentingTool 缩放回退，白槽 Clawline 免丝按 cState.whipLashing 实现；FSM 直接修改待本机验证",
]];
console.log("updated HUN-035 @ row", row);

const threadId = "019fed12-b0d9-7fc1-a5d9-147bf840fd2e";
const outputDir = `outputs/${threadId}`;
await fs.mkdir(outputDir, { recursive: true });
const output = await SpreadsheetFile.exportXlsx(wb);
await output.save(`${outputDir}/丝之歌纹章进化.已同步-16-17.xlsx`);
await output.save("C:/Users/KiM/Documents/GitHub/CrestsEvolve/丝之歌纹章进化.已同步-16-17.xlsx");
console.log("saved 已同步-16-17");
