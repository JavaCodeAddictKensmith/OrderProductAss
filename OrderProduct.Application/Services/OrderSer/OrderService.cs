using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderProduct.Application.Services.IServices.IOrder;
using OrderProduct.Domain.Entities;
using OrderProduct.Infrastructure.Repository.IRepository;
using OrderProduct.Shared.Dtos.OrderDtos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace OrderProduct.Application.Services.OrderSer
{



    public class OrderService : IOrderService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<OrderService> _logger;

        public OrderService(IUnitOfWork unitOfWork, ILogger<OrderService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<OrderDto> CreateOrderAsync(CreateOrderDto dto, string userId, CancellationToken cancellationToken = default)
        {
            if (dto == null || dto.Items == null || dto.Items.Count == 0)
                throw new InvalidOperationException("Order must contain at least one item.");

            if (!Enum.TryParse<PaymentMethod>(dto.PaymentMethod, ignoreCase: true, out var paymentMethod))
                throw new InvalidOperationException("Invalid payment method. Allowed values: 'CreditCard' or 'PayPal'.");

            // Gather distinct product IDs once
            var productIds = dto.Items.Select(i => i.ProductId).Distinct().ToArray();

            // Load prices in one shot (no tracking, efficient)
            var priceMap = await _unitOfWork.Product.GetPricesAsync(productIds, cancellationToken);
            // Basic existence/validation check before we start a transaction
            foreach (var item in dto.Items)
            {
                if (!priceMap.ContainsKey(item.ProductId))
                    throw new InvalidOperationException($"Product {item.ProductId} does not exist.");
                if (item.Quantity <= 0)
                    throw new InvalidOperationException($"Quantity must be positive for Product {item.ProductId}.");
            }

            const int maxRetries = 3;
            var delay = TimeSpan.FromMilliseconds(50); // small backoff

            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                await using var tx = await _unitOfWork.BeginTransactionAsync(cancellationToken);
                try
                {
                    decimal total = 0m;
                    var orderItems = new List<OrderItem>(dto.Items.Count);

                    // 1) Try reserve stock atomically for each item
                    foreach (var item in dto.Items)
                    {
                        var (price, _) = priceMap[item.ProductId];

                        // Atomic reservation prevents overselling under concurrency
                        var reserved = await (_unitOfWork.Product as IProductRepository)!.TryReserveStockAsync(
                            item.ProductId, item.Quantity, cancellationToken);

                        if (!reserved)
                        {
                            // Graceful failure: not enough stock for this specific product now
                            throw new InvalidOperationException($"Insufficient stock for Product {item.ProductId}.");
                        }

                        total += price * item.Quantity;

                        orderItems.Add(new OrderItem
                        {
                            ProductId = item.ProductId,
                            Quantity = item.Quantity,
                            UnitPrice = price,
                            Discount = 0m
                        });
                    }

                    // 2) Discounts
                    var discountRate = total > 200 ? 0.10m : total > 100 ? 0.05m : 0m;
                    var discountAmount = total * discountRate;
                    var finalTotal = total - discountAmount;

                    foreach (var oi in orderItems)
                    {
                        var itemTotal = oi.UnitPrice * oi.Quantity;
                        oi.Discount = total == 0 ? 0 : (itemTotal / total) * discountAmount;
                    }

                    // 3) Create order
                    var order = new Order
                    {
                        CustomerId = userId,        // NOTE: string CustomerId (matches your DTO/entity)
                        OrderDate = DateTime.UtcNow,
                        TotalAmount = finalTotal,
                        PaymentMethod = paymentMethod,
                        Status = OrderStatus.Pending,
                        OrderItems = orderItems
                    };

                    await _unitOfWork.Order.AddAsync(order, cancellationToken);
                    await _unitOfWork.SaveAsync(cancellationToken);

                    await tx.CommitAsync(cancellationToken);
                    return MapToDto(order);
                }
                catch (InvalidOperationException ex) when (ex.Message.StartsWith("Insufficient stock"))
                {
                    // Business failure: we *want* to inform the caller without retrying
                    await tx.RollbackAsync(cancellationToken);
                    throw; // bubble up with friendly message
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    await tx.RollbackAsync(cancellationToken);
                    _logger.LogWarning(ex, "Concurrency conflict on attempt {Attempt}. Retrying.", attempt);
                    if (attempt == maxRetries) throw new InvalidOperationException("Could not place order due to concurrent updates. Please retry.");
                    await Task.Delay(delay, cancellationToken);
                }
                catch (DbUpdateException ex)
                {
                    await tx.RollbackAsync(cancellationToken);
                    // Deadlocks/timeouts etc can arrive here; retry a couple times
                    _logger.LogWarning(ex, "Transient DB error on attempt {Attempt}. Retrying.", attempt);
                    if (attempt == maxRetries) throw;
                    await Task.Delay(delay, cancellationToken);
                }
                catch
                {
                    await tx.RollbackAsync(cancellationToken);
                    throw;
                }
            }

            // Should never reach here
            throw new InvalidOperationException("Failed to create order after retries.");
        }

        public async Task<OrderDto?> GetOrderByIdAsync(int id, string userId, CancellationToken cancellationToken = default)
        {
            var order = await _unitOfWork.Order.GetByIdWithItemsAsync(id, cancellationToken);
            if (order == null || order.CustomerId != userId) return null;
            return MapToDto(order);
        }

        public async Task<List<OrderDto>> GetAllOrdersAsync(string userId, CancellationToken cancellationToken = default)
        {
            var orders = await _unitOfWork.Order.GetAllWithItemsAsync(cancellationToken);
            return orders.Where(o => o.CustomerId == userId).Select(MapToDto).ToList();
        }

        public async Task<bool> UpdateOrderStatusAsync(int id, UpdateOrderStatusDto dto, CancellationToken cancellationToken = default)
        {
            var order = await _unitOfWork.Order.GetAsync(o => o.OrderId == id, tracked: true, cancellationToken: cancellationToken);
            if (order == null) return false;
            order.Status = dto.Status;
            await _unitOfWork.SaveAsync(cancellationToken);
            return true;
        }

        private static OrderDto MapToDto(Order order) => new()
        {
            OrderId = order.OrderId,
            CustomerId = order.CustomerId,
            OrderDate = order.OrderDate,
            TotalAmount = order.TotalAmount,
            PaymentMethod = order.PaymentMethod,
            Status = order.Status,
            Items = order.OrderItems.Select(i => new OrderItemDto
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                Discount = i.Discount
            }).ToList()
        };
    }
    //public class OrderService : IOrderService
    //{
    //    private readonly IUnitOfWork _unitOfWork;
    //    private readonly ILogger<OrderService> _logger;

    //    public OrderService(IUnitOfWork unitOfWork, ILogger<OrderService> logger)
    //    {
    //        _unitOfWork = unitOfWork;
    //        _logger = logger;
    //    }

    //    public async Task<OrderDto> CreateOrderAsync(CreateOrderDto dto, string userId, CancellationToken cancellationToken = default)
    //    {
    //        const int maxRetries = 3;
    //        int retryCount = 0;

    //        while (retryCount < maxRetries)
    //        {
    //            using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

    //            try
    //            {
    //                decimal total = 0;
    //                var orderItems = new List<OrderItem>();

    //                foreach (var itemDto in dto.Items)
    //                {
    //                    var product = await _unitOfWork.Product.GetAsync(
    //                        p => p.ProductId == itemDto.ProductId,
    //                        tracked: true,
    //                        cancellationToken: cancellationToken
    //                    );

    //                    if (product == null || product.StockQuantity < itemDto.Quantity)
    //                        throw new InvalidOperationException($"Insufficient stock for Product {itemDto.ProductId}");

    //                    decimal lineTotal = product.Price * itemDto.Quantity;
    //                    total += lineTotal;

    //                    product.StockQuantity -= itemDto.Quantity;
    //                    orderItems.Add(new OrderItem
    //                    {
    //                        ProductId = itemDto.ProductId,
    //                        Quantity = itemDto.Quantity,
    //                        UnitPrice = product.Price,
    //                        Discount = 0
    //                    });
    //                }

    //                // Apply discount rules
    //                decimal discountRate = total > 200 ? 0.10m : total > 100 ? 0.05m : 0;
    //                decimal discountAmount = total * discountRate;
    //                decimal finalTotal = total - discountAmount;

    //                foreach (var item in orderItems)
    //                {
    //                    var itemTotal = item.UnitPrice * item.Quantity;
    //                    item.Discount = (itemTotal / total) * discountAmount;
    //                }

    //                var order = new Order
    //                {
    //                    CustomerId = userId,
    //                    OrderDate = DateTime.UtcNow,
    //                    TotalAmount = finalTotal,
    //                    PaymentMethod = Enum.Parse<PaymentMethod>(dto.PaymentMethod),
    //                    Status = OrderStatus.Pending,
    //                    OrderItems = orderItems
    //                    // 🔥 CHANGE #2: parse enum from string safely
    //                    //PaymentMethod = Enum.Parse<PaymentMethod>(dto.PaymentMethod, ignoreCase: true),
    //                    //Status = OrderStatus.Pending,
    //                    //OrderItems = orderItems
    //                };

    //                await _unitOfWork.Order.AddAsync(order, cancellationToken);
    //                await _unitOfWork.SaveAsync(cancellationToken);
    //                await transaction.CommitAsync(cancellationToken);

    //                return MapToDto(order);
    //            }
    //            catch (DbUpdateConcurrencyException ex)
    //            {
    //                _logger.LogWarning("Concurrency conflict detected. Retrying... {Retry}", retryCount + 1);
    //                retryCount++;
    //                await transaction.RollbackAsync(cancellationToken);

    //                if (retryCount >= maxRetries)
    //                    throw new InvalidOperationException("Could not place order due to concurrency conflicts.", ex);
    //            }
    //            catch
    //            {
    //                await transaction.RollbackAsync(cancellationToken);
    //                throw;
    //            }
    //        }

    //        throw new InvalidOperationException("Failed to create order after retries.");
    //    }

    //    public async Task<OrderDto?> GetOrderByIdAsync(int id, string userId, CancellationToken cancellationToken = default)
    //    {
    //        var order = await _unitOfWork.Order.GetByIdWithItemsAsync(id, cancellationToken);
    //        if (order == null || order.CustomerId != userId)
    //            return null;

    //        return MapToDto(order);
    //    }

    //    public async Task<List<OrderDto>> GetAllOrdersAsync(string userId, CancellationToken cancellationToken = default)
    //    {
    //        var orders = await _unitOfWork.Order.GetAllWithItemsAsync(cancellationToken);
    //        return orders.Where(o => o.CustomerId == userId).Select(MapToDto).ToList();
    //    }

    //    public async Task<bool> UpdateOrderStatusAsync(int id, UpdateOrderStatusDto dto, CancellationToken cancellationToken = default)
    //    {
    //        var order = await _unitOfWork.Order.GetAsync(o => o.OrderId == id, tracked: true, cancellationToken: cancellationToken);
    //        if (order == null) return false;

    //        order.Status = dto.Status;
    //        await _unitOfWork.SaveAsync(cancellationToken);
    //        return true;
    //    }

    //    private static OrderDto MapToDto(Order order)
    //    {
    //        return new OrderDto
    //        {
    //            OrderId = order.OrderId,
    //            CustomerId = order.CustomerId,
    //            OrderDate = order.OrderDate,
    //            TotalAmount = order.TotalAmount,
    //            PaymentMethod = order.PaymentMethod,
    //            Status = order.Status,
    //            Items = order.OrderItems.Select(i => new OrderItemDto
    //            {
    //                ProductId = i.ProductId,
    //                Quantity = i.Quantity,
    //                UnitPrice = i.UnitPrice,
    //                Discount = i.Discount
    //            }).ToList()
    //        };
    //    }
    //}
}
