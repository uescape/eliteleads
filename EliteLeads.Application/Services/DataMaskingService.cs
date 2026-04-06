using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace EliteLeads.Application.Services;

public class DataMaskingService : IDataMaskingService
{
    private readonly EliteLeadsDbContext _context;
    private readonly IPlanResolverService _planResolver;
    private readonly IMemoryCache _cache;
    private const string CacheKey = "FieldMaskingConfigs";

    public DataMaskingService(
        EliteLeadsDbContext context,
        IPlanResolverService planResolver,
        IMemoryCache cache)
    {
        _context = context;
        _planResolver = planResolver;
        _cache = cache;
    }

    public async Task ApplyMasksAsync(LeadResponseDto dto, long userId)
    {
        var plan = await _planResolver.ResolveAsync(userId);
        if (plan == null) return; // SuperAdmin or no plan — no masking

        var planName = plan.PlanName;
        var configs = await GetActiveMaskingConfigsAsync();

        foreach (var config in configs)
        {
            if (config.EntityName != "Lead") continue;

            var plans = config.AppliesToPlans.Split(',', StringSplitOptions.TrimEntries);
            if (!plans.Contains(planName, StringComparer.OrdinalIgnoreCase)) continue;

            switch (config.FieldName)
            {
                case "Email":
                    dto.Email = ApplyMask(dto.Email, config.MaskingFormat, config.MaskPattern);
                    break;
                case "Phone":
                    dto.Phone = ApplyMask(dto.Phone, config.MaskingFormat, config.MaskPattern);
                    break;
            }
        }
    }

    private async Task<List<FieldMaskingConfig>> GetActiveMaskingConfigsAsync()
    {
        return await _cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            return await _context.FieldMaskingConfigs
                .Where(c => c.IsActive)
                .AsNoTracking()
                .ToListAsync();
        }) ?? new List<FieldMaskingConfig>();
    }

    private static string? ApplyMask(string? value, string format, string? pattern)
    {
        if (string.IsNullOrEmpty(value)) return value;
        return format switch
        {
            "Full" => "***",
            "Custom" when pattern != null => pattern,
            "Partial" => value.Length <= 2 ? "***" : value[..2] + new string('*', value.Length - 2),
            _ => value
        };
    }

    public async Task<ApiResponse<List<FieldMaskingConfigDto>>> GetAllConfigsAsync()
    {
        var configs = await _context.FieldMaskingConfigs
            .OrderBy(c => c.EntityName).ThenBy(c => c.FieldName)
            .AsNoTracking()
            .ToListAsync();

        return ApiResponse<List<FieldMaskingConfigDto>>.Ok(configs.Select(MapToDto).ToList());
    }

    public async Task<ApiResponse<FieldMaskingConfigDto>> CreateConfigAsync(UpsertFieldMaskingConfigDto dto, long adminUserId)
    {
        var config = new FieldMaskingConfig
        {
            EntityName = dto.EntityName,
            FieldName = dto.FieldName,
            MaskingFormat = dto.MaskingFormat,
            MaskPattern = dto.MaskPattern,
            AppliesToPlans = dto.AppliesToPlans,
            IsActive = dto.IsActive,
            UpdatedBy = adminUserId,
            UpdatedAt = DateTime.UtcNow
        };
        _context.FieldMaskingConfigs.Add(config);
        await _context.SaveChangesAsync();
        _cache.Remove(CacheKey);
        return ApiResponse<FieldMaskingConfigDto>.Ok(MapToDto(config));
    }

    public async Task<ApiResponse<FieldMaskingConfigDto>> UpdateConfigAsync(long configId, UpsertFieldMaskingConfigDto dto, long adminUserId)
    {
        var config = await _context.FieldMaskingConfigs.FindAsync(configId);
        if (config == null)
            return ApiResponse<FieldMaskingConfigDto>.Fail("Masking config not found.");

        config.EntityName = dto.EntityName;
        config.FieldName = dto.FieldName;
        config.MaskingFormat = dto.MaskingFormat;
        config.MaskPattern = dto.MaskPattern;
        config.AppliesToPlans = dto.AppliesToPlans;
        config.IsActive = dto.IsActive;
        config.UpdatedBy = adminUserId;
        config.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        _cache.Remove(CacheKey);
        return ApiResponse<FieldMaskingConfigDto>.Ok(MapToDto(config));
    }

    public async Task<ApiResponse<bool>> DeleteConfigAsync(long configId)
    {
        var config = await _context.FieldMaskingConfigs.FindAsync(configId);
        if (config == null)
            return ApiResponse<bool>.Fail("Masking config not found.");

        _context.FieldMaskingConfigs.Remove(config);
        await _context.SaveChangesAsync();
        _cache.Remove(CacheKey);
        return ApiResponse<bool>.Ok(true);
    }

    private static FieldMaskingConfigDto MapToDto(FieldMaskingConfig c) => new()
    {
        ConfigId = c.ConfigId,
        EntityName = c.EntityName,
        FieldName = c.FieldName,
        MaskingFormat = c.MaskingFormat,
        MaskPattern = c.MaskPattern,
        AppliesToPlans = c.AppliesToPlans,
        IsActive = c.IsActive
    };
}
