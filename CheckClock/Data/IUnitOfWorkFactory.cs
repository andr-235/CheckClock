using System.Threading;
using System.Threading.Tasks;

namespace CheckClock.Data
{
    public interface IUnitOfWorkFactory
    {
        Task<IUnitOfWork> CreateAsync(CancellationToken cancellationToken = default);
    }
}

