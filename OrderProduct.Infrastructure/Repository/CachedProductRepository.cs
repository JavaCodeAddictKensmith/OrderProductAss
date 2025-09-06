using Microsoft.Extensions.Caching.Distributed;
using OrderProduct.Domain.Entities;
using OrderProduct.Infrastructure.Repository.IRepository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace OrderProduct.Infrastructure.Repository
{
    public class CachedProductRepository : IProductRepository
    {
        private readonly IProductRepository _repository;
        private readonly IDistributedCache _cache;
        private readonly JsonSerializerOptions _serializerOptions;
        private readonly DistributedCacheEntryOptions _cacheOptions;
        private const string AllProductsCacheKey = "products:all";

        public CachedProductRepository(IProductRepository repository, IDistributedCache cache)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _cache = cache ?? throw new ArgumentNullException(nameof(cache));
            _serializerOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = false
            };

            // Optional: change TTL as you like
            _cacheOptions = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
            };
        }

        private string GetProductCacheKey(int id) => $"product:{id}";

        // Unwrap convert/convertChecked nodes
        private static Expression Unwrap(Expression expr)
        {
            while (expr is UnaryExpression ue && (ue.NodeType == ExpressionType.Convert || ue.NodeType == ExpressionType.ConvertChecked))
                expr = ue.Operand;
            return expr;
        }

        // Try to extract "productId" when the filter is something like: p => p.ProductId == 123
        private static bool TryExtractProductId(Expression<Func<Product, bool>> filter, out int id)
        {
            id = default;
            if (filter == null) return false;

            var body = Unwrap(filter.Body);

            if (body is BinaryExpression be && be.NodeType == ExpressionType.Equal)
            {
                var left = Unwrap(be.Left);
                var right = Unwrap(be.Right);

                if (left is MemberExpression lm && lm.Member.Name == nameof(Product.ProductId)
                    && right is ConstantExpression rc && rc.Value is int rv)
                {
                    id = rv;
                    return true;
                }

                if (right is MemberExpression rm && rm.Member.Name == nameof(Product.ProductId)
                    && left is ConstantExpression lc && lc.Value is int lv)
                {
                    id = lv;
                    return true;
                }
            }

            return false;
        }

        // IRepository<Product>.AddAsync
        public async Task AddAsync(Product entity, CancellationToken cancellationToken = default)
        {
            await _repository.AddAsync(entity, cancellationToken);
            // Can't rely on entity.ProductId being set until SaveChanges, so just invalidate list cache
            await _cache.RemoveAsync(AllProductsCacheKey, cancellationToken);
        }

        // IRepository<Product>.GetAsync
        public async Task<Product?> GetAsync(Expression<Func<Product, bool>> filter, string? includeProperties = null, bool tracked = false, CancellationToken cancellationToken = default)
        {
            if (TryExtractProductId(filter, out var id))
            {
                var key = GetProductCacheKey(id);
                var cached = await _cache.GetStringAsync(key, cancellationToken);
                if (!string.IsNullOrEmpty(cached))
                    return JsonSerializer.Deserialize<Product>(cached, _serializerOptions);

                var product = await _repository.GetAsync(filter, includeProperties, tracked, cancellationToken);
                if (product != null)
                {
                    await _cache.SetStringAsync(key, JsonSerializer.Serialize(product, _serializerOptions), _cacheOptions, cancellationToken);
                }
                return product;
            }

            // Complex query — let underlying repo handle it
            return await _repository.GetAsync(filter, includeProperties, tracked, cancellationToken);
        }

        // IRepository<Product>.GetAllAsync (matches your signature returning Task<List<T>>)
        public async Task<List<Product>> GetAllAsync(Expression<Func<Product, bool>>? filter = null, string? includeProperties = null, CancellationToken cancellationToken = default)
        {
            if (filter == null && string.IsNullOrEmpty(includeProperties))
            {
                var cached = await _cache.GetStringAsync(AllProductsCacheKey, cancellationToken);
                if (!string.IsNullOrEmpty(cached))
                    return JsonSerializer.Deserialize<List<Product>>(cached, _serializerOptions)!;

                var products = await _repository.GetAllAsync(filter, includeProperties, cancellationToken);
                await _cache.SetStringAsync(AllProductsCacheKey, JsonSerializer.Serialize(products, _serializerOptions), _cacheOptions, cancellationToken);
                return products;
            }

            // Filtered queries -> delegate to DB
            return await _repository.GetAllAsync(filter, includeProperties, cancellationToken);
        }

        // IRepository<Product>.Remove
        public void Remove(Product entity)
        {
            _repository.Remove(entity);
            _cache.Remove(GetProductCacheKey(entity.ProductId));
            _cache.Remove(AllProductsCacheKey);
        }

        // IRepository<Product>.RemoveRange
        public void RemoveRange(IEnumerable<Product> entities)
        {
            _repository.RemoveRange(entities);
            foreach (var e in entities)
            {
                _cache.Remove(GetProductCacheKey(e.ProductId));
            }
            _cache.Remove(AllProductsCacheKey);
        }

        // IProductRepository.Update
        public void Update(Product obj)
        {
            _repository.Update(obj);
            _cache.Remove(GetProductCacheKey(obj.ProductId));
            _cache.Remove(AllProductsCacheKey);
        }

        // IProductRepository.TryReserveStockAsync
        public async Task<bool> TryReserveStockAsync(int productId, int quantity, CancellationToken cancellationToken = default)
        {
            var result = await _repository.TryReserveStockAsync(productId, quantity, cancellationToken);
            if (result)
            {
                // Stock changed => invalidate caches
                await _cache.RemoveAsync(GetProductCacheKey(productId), cancellationToken);
                await _cache.RemoveAsync(AllProductsCacheKey, cancellationToken);
            }
            return result;
        }

        // IProductRepository.GetPricesAsync
        public async Task<Dictionary<int, (decimal Price, string Name)>> GetPricesAsync(IEnumerable<int> productIds, CancellationToken cancellationToken = default)
        {
            // Keep it simple: delegate to inner repo (you may cache individual prices later)
            return await _repository.GetPricesAsync(productIds, cancellationToken);
        }
    }
}