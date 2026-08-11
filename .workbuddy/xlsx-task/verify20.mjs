import { FileBlob, SpreadsheetFile } from "@oai/artifact-tool";

const wb = await SpreadsheetFile.importXlsx(
  await FileBlob.load("C:/Users/KiM/Documents/GitHub/CrestsEvolve/丝之歌纹章进化.已同步.xlsx")
);
const sheet = wb.worksheets.getItem("纹章功能开发");
const values = sheet.getUsedRange().values;
for (const id of ["SHA-031", "SHA-032"]) {
  const row = values.findIndex((r) => r[0] === id) + 1;
  console.log(id, "row", row, "| D:", values[row - 1][3]);
  console.log("  F:", values[row - 1][5], "| G:", values[row - 1][6]);
}
const sheets = await wb.inspect({ kind: "sheet", include: "name,range", maxChars: 1000 });
console.log(sheets.ndjson);
