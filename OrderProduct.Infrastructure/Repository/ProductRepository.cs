
//using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using OrderProduct.Domain.Entities;
using OrderProduct.Infrastructure.Data;
using OrderProduct.Infrastructure.Repository.IRepository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace OrderProduct.Infrastructure.Repository
{
    public class ProductRepository : Repository<Product>, IProductRepository
    {
        private ApplicationDbContext _db;
        public ProductRepository(ApplicationDbContext db) : base(db)
        {
            _db = db;
        }

      





        public void Update(Product obj)
        {
            var objFromDb = _db.Products.FirstOrDefault(u => u.ProductId == obj.ProductId);
            if (objFromDb != null)
            {
                objFromDb.Name = obj.Name;
                objFromDb.Description = obj.Description;
                objFromDb.Price = obj.Price;
              
                objFromDb.StockQuantity = obj.StockQuantity;
                objFromDb.OrderItems = obj.OrderItems;
               
            }
        }


        // New: atomic stock reservation
        // ---------------------------
        public async Task<bool> TryReserveStockAsync(int productId, int quantity, CancellationToken cancellationToken = default)
        {
            if (quantity <= 0) return false;

            // Use parameterized, interpolated SQL to avoid SQL injection and to be efficient.
            // This performs one atomic update: only succeeds when StockQuantity >= quantity.
            // Returns number of rows updated (0 or 1).
            var rowsAffected = await _db.Database.ExecuteSqlInterpolatedAsync($@"
                UPDATE Products
                SET StockQuantity = StockQuantity - {quantity}
                WHERE ProductId = {productId} AND StockQuantity >= {quantity};
            ", cancellationToken);

            return rowsAffected == 1;
        }

        // ---------------------------
        // New: bulk price/name lookup
        // ---------------------------
        public async Task<Dictionary<int, (decimal Price, string Name)>> GetPricesAsync(IEnumerable<int> productIds, CancellationToken cancellationToken = default)
        {
            var ids = productIds?.Where(id => id > 0).Distinct().ToArray() ?? Array.Empty<int>();

            if (ids.Length == 0)
                return new Dictionary<int, (decimal, string)>();

            // AsNoTracking for performance
            var rows = await _db.Products
                .AsNoTracking()
                .Where(p => ids.Contains(p.ProductId))
                .Select(p => new { p.ProductId, p.Price, p.Name })
                .ToListAsync(cancellationToken);

            return rows.ToDictionary(r => r.ProductId, r => (r.Price, r.Name));
        }
    }
}
