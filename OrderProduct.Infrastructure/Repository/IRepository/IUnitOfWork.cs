using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OrderProduct.Infrastructure.Repository.IRepository
{
    public interface IUnitOfWork:IDisposable
    {
        IProductRepository Product { get; }
        IApplicationUserRepository ApplicationUser { get; }
        IOrderRepository Order { get; }
        Task SaveAsync(CancellationToken cancellationToken = default);

        // Expose the EF DbContext to allow reloading entries during concurrency retry loops
        DbContext Context { get; }

        // 👇 Add this
        Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

        //IProductRepository Product { get; }

        //IApplicationUserRepository ApplicationUser { get; }
        ////IOrderDetailRepository OrderDetail { get; }
        ////IOrderHeaderRepository OrderHeader { get; }
        //IOrderRepository order {  get; }

        //void Save();
    }
}
