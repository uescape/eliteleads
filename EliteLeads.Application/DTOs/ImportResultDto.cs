using System;
using System.Collections.Generic;
using System.Text;

namespace EliteLeads.Application.DTOs
{
    public class ImportResultDto
    {
        public int SuccessCount { get; internal set; }
        public List<string> Errors { get; internal set; } = new List<string>();
    }
}
