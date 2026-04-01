using ClosedXML.Excel;
using DocumentFormat.OpenXml.ExtendedProperties;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Company = EliteLeads.Domain.Entities.Company;

namespace EliteLeads.Application.Services
{
    public class LeadService : ILeadService
    {
        private readonly EliteLeadsDbContext _context;
        public LeadService(EliteLeadsDbContext context) 
        {
            _context = context;
        }
        public async Task<byte[]> GenerateImportTemplate()
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Lead_Import_Template");

            // Combined headers from Lead and Company classes
            string[] headers = {  "First Name", "Last Name", "Email", "Phone", "Title", // Lead Data
                "Company Name", "Industry", "Website", "Annual Revenue", "City" // Company Data
            };

            // Header Formatting
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = worksheet.Cell(1, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                // Branding: Blue for Lead, Orange for Company
                cell.Style.Fill.BackgroundColor =
                    (i < 5) ? XLColor.AliceBlue : XLColor.Bisque;

                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            }

            worksheet.Columns().AdjustToContents();

            await using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            return stream.ToArray();
        }



        public async Task<ImportResultDto> ImportLeadsFromExcelAsync(Stream fileStream, long currentUserId, long? agencyId)
        {
            var result = new ImportResultDto();
            using var workbook = new XLWorkbook(fileStream);
            var worksheet = workbook.Worksheet(1);
            var rows = worksheet.RangeUsed().RowsUsed().Skip(1); // Skip Header

            foreach (var row in rows)
            {
                try
                {
                    string companyName = row.Cell(6).GetValue<string>();
                    if (string.IsNullOrWhiteSpace(companyName)) continue;

                    // 1. ASYNC Company Lookup/Create
                    var company = await _context.Companies.FirstOrDefaultAsync(c => c.CompanyName == companyName && !c.IsDeleted == true);

                    if (company == null)
                    {
                        company = new Company
                        {
                            CompanyName = companyName,
                            Industry = row.Cell(7).GetValue<string>(),
                            Website = row.Cell(8).GetValue<string>(),
                            AnnualRevenue = row.Cell(9).GetValue<decimal?>(),
                            City = row.Cell(10).GetValue<string>(),
                            CreatedBy = currentUserId,
                            CreatedAt = DateTime.UtcNow
                        };
                        _context.Companies.Add(company);
                        // We save here to get the CompanyId for the Lead
                        await _context.SaveChangesAsync();
                    }

                    // 2. Map Lead Data
                    var lead = new Lead
                    {
                        FirstName = row.Cell(1).GetValue<string>(),
                        LastName = row.Cell(2).GetValue<string>(),
                        Email = row.Cell(3).GetValue<string>(),
                        Phone = row.Cell(4).GetValue<string>(),
                        Title = row.Cell(5).GetValue<string>(),
                        CompanyId = company.CompanyId,
                        StatusId = 1, // Default "New"
                        OwnerId = currentUserId,
                        CreatedBy = currentUserId,
                        CreatedAt = DateTime.UtcNow,
                        IsPublic = false // Private upload
                    };
                    _context.Leads.Add(lead);

                    // 3. Auto-Acquire for the Agency/User
                    var acquisition = new LeadAcquisition
                    {
                        LeadId = lead.LeadId,
                        FirstName = lead.FirstName,
                        LastName = lead.LastName,
                        Email = lead.Email,
                        CompanyId = lead.CompanyId,
                        Phone = lead.Phone,
                        Title = lead.Title,
                        OwnerId = currentUserId,
                        CreatedAt= DateTime.UtcNow,
                    };
                    _context.LeadAcuisitions.Add(acquisition);

                    result.SuccessCount++;
                }
                catch (Exception ex)
                {
                    result.Errors.Add($"Row {row.RowNumber()}: {ex.Message}");
                }
            }

            await _context.SaveChangesAsync();
            return result;
        }
    }
}
