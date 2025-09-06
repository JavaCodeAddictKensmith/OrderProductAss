using OrderProduct.Shared.Dtos.OrderDtos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace OrderProduct.Application.Services.IServices.IOrder
{
 
        public interface IOrderService
        {
            Task<OrderDto> CreateOrderAsync(CreateOrderDto dto, string userId, CancellationToken cancellationToken = default);
            Task<OrderDto?> GetOrderByIdAsync(int id, string userId, CancellationToken cancellationToken = default);
            Task<List<OrderDto>> GetAllOrdersAsync(string userId, CancellationToken cancellationToken = default);
            Task<bool> UpdateOrderStatusAsync(int id, UpdateOrderStatusDto dto, CancellationToken cancellationToken = default);
        }
    
}
