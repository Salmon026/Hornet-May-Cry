import { FileBlob, SpreadsheetFile } from "@oai/artifact-tool";

const xlsxPath = "C:/Users/KiM/Documents/GitHub/CrestsEvolve/丝之歌纹章进化.xlsx";
const input = await FileBlob.load(xlsxPath);
const wb = await SpreadsheetFile.importXlsx(input);

const wbSummary = await wb.inspect({ kind: "workbook", maxChars: 3000 });
console.log("=== WORKBOOK ===");
console.log(wbSummary.ndjson);

const sheetSummary = await wb.inspect({ kind: "sheet", include: "id,name", maxChars: 3000 });
console.log("=== SHEETS ===");
console.log(sheetSummary.ndjson);

const names = sheetSummary.ndjson
  .trim()
  .split(/\r?\n/)
  .filter(Boolean)
  .map((line) => JSON.parse(line).name)
  .filter(Boolean);

for (const name of names) {
  const used = wb.worksheets.getItem(name).getUsedRange();
  console.log(`=== ${name} used=${used.address} ===`);
  const region = await wb.inspect({
    kind: "region",
    sheetId: name,
    range: "A1:H30",
    maxChars: 9000,
    tableMaxRows: 30,
    tableMaxCols: 10,
    tableMaxCellChars: 120,
  });
  console.log(region.ndjson);
}
