using CheckClock.Data;
using CheckClock.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Services
{
    public interface IShiftTemplateService
    {
        Task<List<ShiftTemplate>> GetAllTemplatesAsync(CancellationToken cancellationToken = default);
        Task<ShiftTemplate?> GetTemplateByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task SaveTemplateAsync(ShiftTemplate template, CancellationToken cancellationToken = default);
        Task DeleteTemplateAsync(Guid id, CancellationToken cancellationToken = default);
    }

    public class ShiftTemplateService : IShiftTemplateService
    {
        private readonly IDbContextFactory<CheckClockDbContext> _contextFactory;
        private readonly ILogger<ShiftTemplateService>? _logger;

        public ShiftTemplateService(
            IDbContextFactory<CheckClockDbContext> contextFactory,
            ILogger<ShiftTemplateService>? logger = null)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
            _logger = logger;
        }

        public async Task<List<ShiftTemplate>> GetAllTemplatesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();
                return await context.ShiftTemplates
                    .OrderBy(t => t.Name)
                    .ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при загрузке шаблонов смен");
                throw;
            }
        }

        public async Task<ShiftTemplate?> GetTemplateByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();
                return await context.ShiftTemplates.FindAsync(new object[] { id }, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при загрузке шаблона смены");
                throw;
            }
        }

        public async Task SaveTemplateAsync(ShiftTemplate template, CancellationToken cancellationToken = default)
        {
            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();
                
                var existing = await context.ShiftTemplates.FindAsync(new object[] { template.Id }, cancellationToken);
                if (existing != null)
                {
                    existing.Name = template.Name;
                    existing.Start = template.Start;
                    existing.End = template.End;
                    existing.Category = template.Category;
                    context.ShiftTemplates.Update(existing);
                }
                else
                {
                    await context.ShiftTemplates.AddAsync(template, cancellationToken);
                }

                await context.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при сохранении шаблона смены");
                throw;
            }
        }

        public async Task DeleteTemplateAsync(Guid id, CancellationToken cancellationToken = default)
        {
            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();
                var template = await context.ShiftTemplates.FindAsync(new object[] { id }, cancellationToken);
                if (template != null)
                {
                    context.ShiftTemplates.Remove(template);
                    await context.SaveChangesAsync(cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при удалении шаблона смены");
                throw;
            }
        }
    }
}

