namespace EliteLeads.Web.Models.Import
{
    public class LeadImportViewModel
    {
        public IFormFile ImportFile { get; set; }
        public long? TargetAgencyId { get; set; } // Optional: Import directly to an agency
        public bool OverwriteDuplicates { get; set; } = false;
        public string SelectedMappingProfile { get; set; }

        // Summary data for the post-import view
        public int TotalRows { get; set; }
        public int SuccessCount { get; set; }
        public List<ImportError> Errors { get; set; } = new();
    }
    public class ImportError
    {
        public int RowNumber { get; set; }
        public string Column { get; set; }
        public string Message { get; set; }
    }
}
