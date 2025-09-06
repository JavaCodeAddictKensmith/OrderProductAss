using Microsoft.AspNetCore.Http;
using OrderProduct.Shared.Dtos.ProductDtos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OrderProduct.Application.Services.IServices.IProduct
{
    public interface IProductService
    {
        Task<ProductResponseDto> CreateProductAsync(CreateProductDto dto, CancellationToken cancellationToken = default);
        Task<ProductResponseDto?> GetProductAsync(int id, CancellationToken cancellationToken = default);
        Task<List<ProductResponseDto>> GetAllProductsAsync(CancellationToken cancellationToken = default);
        Task<bool> UpdateProductAsync(int id, UpdateProductDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteProductAsync(int id, CancellationToken cancellationToken = default);
    }
}
