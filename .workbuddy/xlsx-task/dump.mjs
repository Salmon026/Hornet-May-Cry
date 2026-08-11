import fs from "node:fs/promises";
import { FileBlob, SpreadsheetFile } from "@oai/artifact-tool";

const xlsxPath = "C:/Users/KiM/Documents/GitHub/CrestsEvolve/丝之歌纹章进化.xlsx";
const input = await FileBlob.load(xlsxPath);
const wb = await SpreadsheetFile.importXlsx(input);

const targets = [
  { name: "纹章功能开发", range: "A1:G218", file: "crest_features.json" },
  { name: "纹章相关", range: "A1:K18", file: "crest_related.json" },
  { name: "蓝黄工具", range: "A1:G39", file: "blue_yellow_tools.json" },
];

await fs.mkdir("dump", { recursive: true });
for (const t of targets) {
  const sheet = wb.worksheets.getItem(t.name);
  const values = sheet.getRange(t.range).values;
  await fs.writeFile(`dump/${t.file}`, JSON.stringify(values, null, 1), "utf8");
  console.log(`${t.file}: ${values.length} rows x ${values[0]?.length ?? 0} cols`);
}
