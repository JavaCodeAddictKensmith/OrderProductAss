
using OrderProduct.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OrderProduct.Infrastructure.Repository.IRepository
{
    public interface IOrderRepository : IRepository<Order>
    {
        Task<Order?> GetByIdWithItemsAsync(int id, CancellationToken cancellationToken = default);
        Task<IEnumerable<Order>> GetAllWithItemsAsync(CancellationToken cancellationToken = default);
    }
    //public interface IOrderRepository : IRepository<Order>
    //{
    //    Task<Order?> GetByIdWithItemsAsync(int id);
    //    Task<IEnumerable<Order>> GetAllWithItemsAsync();
    //}
}
