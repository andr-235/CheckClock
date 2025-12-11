using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Data
{
    public class UnitOfWorkFactory : IUnitOfWorkFactory
    {
        private readonly IDbContextFactory<CheckClockDbContext> _contextFactory;
        private readonly ILogger<UnitOfWork>? _logger;

        public UnitOfWorkFactory(
            IDbContextFactory<CheckClockDbContext> contextFactory,
            ILogger<UnitOfWork>? logger = null)
        {
            _contextFactory = contextFactory;
            _logger = logger;
        }

        public async Task<IUnitOfWork> CreateAsync(CancellationToken cancellationToken = default)
        {
            var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            return new UnitOfWork(context, _logger);
        }
    }
}

