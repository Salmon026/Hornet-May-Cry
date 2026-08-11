import fs from "node:fs/promises";
import { FileBlob, SpreadsheetFile } from "@oai/artifact-tool";

const path = "outputs/019fed12-b0d9-7fc1-a5d9-147bf840fd2e/丝之歌纹章进化.xlsx";
const wb = await SpreadsheetFile.importXlsx(await FileBlob.load(path));

const sheets = await wb.inspect({ kind: "sheet", include: "id,name,range", maxChars: 2000 });
console.log(sheets.ndjson);

const sheet = wb.worksheets.getItem("纹章功能开发");
for (const id of ["HUN-036", "HUN-039", "HUN-037", "BEA-032"]) {
  const values = sheet.getUsedRange().values;
  const row = values.findIndex((r) => r[0] === id) + 1;
  console.log(`--- ${id} row ${row}`);
  console.log("D:", values[row - 1][3]);
  console.log("F:", values[row - 1][5]);
  console.log("G:", values[row - 1][6]);
}

const errors = await wb.inspect({
  kind: "match",
  searchTerm: "#REF!|#DIV/0!|#VALUE!|#NAME\\?|#N/A",
  options: { useRegex: true, maxResults: 50 },
  summary: "final formula error scan",
});
console.log(errors.ndjson);

const preview1 = await wb.render({ sheetName: "纹章功能开发", range: "A1:G30", scale: 2, format: "png" });
await fs.writeFile("preview_page1.png", new Uint8Array(await preview1.arrayBuffer()));
const preview2 = await wb.render({ sheetName: "蓝黄工具", range: "A1:G12", scale: 2, format: "png" });
await fs.writeFile("preview_tools.png", new Uint8Array(await preview2.arrayBuffer()));
console.log("previews written");
