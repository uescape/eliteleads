using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using System.Drawing;

namespace EliteLeads.Web.Controllers
{
    public class DataController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
        public IActionResult Import()
        {
            return View();
        }
        public IActionResult Api()
        {
            return View();
        }
        public IActionResult Webhooks()
        {
            return View();
        }
        public IActionResult Sources()
        {
            return View();
        }

        [HttpGet]
        public IActionResult DownloadTemplate()
        {
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("EliteLeads_Template");

                // Define your combined headers
                string[] headers = {
                "First Name", "Last Name", "Email", "Phone", "Title", // Lead Data
                "Company Name", "Industry", "Website", "Annual Revenue", "City" // Company Data
            };

                // Formatting the Header Row
                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = worksheet.Cell(1, i + 1);
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;

                    // Color code: Blue for Lead, Orange for Company
                    cell.Style.Fill.BackgroundColor = (i < 5) ? XLColor.LightBlue : XLColor.LightSalmon;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();

                    // Efficiently return the file to the browser
                    return File(
                        content,
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        "EliteLeads_Import_Template.xlsx"
                    );
                }
            }
        }
    }
}
