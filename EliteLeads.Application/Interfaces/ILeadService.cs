using System;
using System.Collections.Generic;
using System.Text;

namespace EliteLeads.Application.Interfaces
{
    public interface ILeadService
    {
        Task<byte[]> GenerateImportTemplate();
    }
}
