

using OrderProduct.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OrderProduct.Infrastructure.Repository.IRepository
{
    public interface IProductRepository : IRepository<Product>
    {
        void Update(Product obj);
        // Try to atomically reserve stock for a product. Returns true if reserved (row updated), false otherwise.
        Task<bool> TryReserveStockAsync(int productId, int quantity, CancellationToken cancellationToken = default);

        // Bulk read of price+name for a set of product ids (efficient, no tracking)
        Task<Dictionary<int, (decimal Price, string Name)>> GetPricesAsync(IEnumerable<int> productIds, CancellationToken cancellationToken = default);
    }
}
