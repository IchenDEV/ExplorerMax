using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Windows.Storage;

namespace Explorer.Helper
{
    class ExcelSheet
    {
        public string Name { get; set; }

    }

    static class ExcelHelper
    {
        // Retrieve the value of a cell, given a file name, sheet name, 
        // and address name.

        public async static Task<List<ExcelSheet>> GetSheetInfo(StorageFile file)
        {
            string value = null;
            var strc = await file.OpenStreamForReadAsync();
            // Open the presentation as read-only.
            // Open the spreadsheet document for read-only access.
            List<ExcelSheet> p = new List<ExcelSheet>();
            // Open file as read-only.
            using (SpreadsheetDocument mySpreadsheet = SpreadsheetDocument.Open(strc, false))
            {
                var sheets = mySpreadsheet.WorkbookPart.Workbook.Sheets;
                // For each sheet, display the sheet information.
                foreach (var sheet in sheets)
                {

                    var attr = sheet.GetAttributes()[0];
                    ExcelSheet s = new ExcelSheet() { Name = attr.Value };
                    p.Add(s);
                }
            }
            return p;
        }

        public async static Task<List<Cell>> GetCellValue(StorageFile file,
            string sheetName
          )
        {
            string value = null;
            var strc = await file.OpenStreamForReadAsync();
            // Open the presentation as read-only.
            // Open the spreadsheet document for read-only access.
            using (SpreadsheetDocument document =
                SpreadsheetDocument.Open(strc, false))
            {
                // Retrieve a reference to the workbook part.
                WorkbookPart wbPart = document.WorkbookPart;

                // Find the sheet with the supplied name, and then use that 
                // Sheet object to retrieve a reference to the first worksheet.
                Sheet theSheet = wbPart.Workbook.Descendants<Sheet>().
                  Where(s => s.Name == sheetName).FirstOrDefault();

                // Throw an exception if there is no sheet.
                if (theSheet == null)
                {
                    throw new ArgumentException("sheetName");
                }

                // Retrieve a reference to the worksheet part.
                WorksheetPart wsPart =
                    (WorksheetPart)(wbPart.GetPartById(theSheet.Id));

                // Use its Worksheet property to get a reference to the cell 
                // whose address matches the address you supplied.
               List<Cell> theCell = wsPart.Worksheet.Descendants<Cell>().
                  Where(c => c.CellReference != null).ToList<Cell>();

        

                // If the cell does not exist, return an empty string.
                if (theCell != null)
                {
                    return theCell;
                }
            }
            return null;
        }
    }
}
