import { FileBlob, SpreadsheetFile } from "@oai/artifact-tool";

const wb = await SpreadsheetFile.importXlsx(
  await FileBlob.load("C:/Users/KiM/Documents/GitHub/CrestsEvolve/丝之歌纹章进化.xlsx")
);
console.log("sheets:", wb.worksheets.items.map((s) => s.name).join(", "));
const sheet = wb.worksheets.getItem("蓝黄工具");
const values = sheet.getUsedRange().values;
for (let i = 1; i < values.length; i++) {
  if (String(values[i][0]).startsWith("6 /")) {
    console.log("row", i + 1, "| A:", values[i][0], "| B:", values[i][1]);
    console.log("D:", values[i][3]);
    console.log("E:", values[i][4]);
    console.log("F:", values[i][5]);
    console.log("G:", values[i][6]);
  }
}
