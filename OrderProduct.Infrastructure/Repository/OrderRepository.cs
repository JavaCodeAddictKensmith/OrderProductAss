using Microsoft.EntityFrameworkCore;
using OrderProduct.Domain.Entities;
using OrderProduct.Infrastructure.Data;
using OrderProduct.Infrastructure.Repository.IRepository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OrderProduct.Infrastructure.Repository
{

    public class OrderRepository : Repository<Order>, IOrderRepository
    {
        private readonly ApplicationDbContext _db;
        public OrderRepository(ApplicationDbContext db) : base(db)
        {
            _db = db;
        }

        public async Task<IEnumerable<Order>> GetAllWithItemsAsync(CancellationToken cancellationToken = default)
        {
            // optimized query only includes the necessary navigation once
            return await _db.Orders
                .AsNoTracking()
                .Include(o => o.OrderItems)
                .ToListAsync(cancellationToken);
        }

        public async Task<Order?> GetByIdWithItemsAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _db.Orders
                .AsNoTracking()
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.OrderId == id, cancellationToken);
        }
    }
    //public class OrderRepository : Repository<Order>, IOrderRepository
    //{
    //    private readonly ApplicationDbContext _context;

    //    public OrderRepository(ApplicationDbContext context) : base(context)
    //    {
    //        _context = context;
    //    }

    //    public async Task<IEnumerable<Order>> GetAllWithItemsAsync()
    //    {
    //        return await _context.Orders
    //            .Include(o => o.OrderItems)
    //            .ToListAsync();
    //    }

    //    public async Task<Order?> GetByIdWithItemsAsync(int id)
    //    {
    //        return await _context.Orders
    //            .Include(o => o.OrderItems)
    //            .FirstOrDefaultAsync(o => o.OrderId == id);
    //    }
    //}
}
