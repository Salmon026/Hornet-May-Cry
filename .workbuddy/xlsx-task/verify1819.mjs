import { FileBlob, SpreadsheetFile } from "@oai/artifact-tool";

const wb = await SpreadsheetFile.importXlsx(
  await FileBlob.load("C:/Users/KiM/Documents/GitHub/CrestsEvolve/丝之歌纹章进化.已同步.xlsx")
);
const sheet = wb.worksheets.getItem("纹章功能开发");
const values = sheet.getUsedRange().values;
const row = values.findIndex((r) => r[0] === "WIT-032") + 1;
console.log("WIT-032 row", row);
console.log("D:", values[row - 1][3]);
console.log("F:", values[row - 1][5]);
console.log("G:", values[row - 1][6]);
