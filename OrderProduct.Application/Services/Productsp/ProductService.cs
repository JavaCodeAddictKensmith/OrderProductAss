using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OrderProduct.Application.Services.IServices.IProduct;
using OrderProduct.Domain.Entities;
using OrderProduct.Infrastructure.Data;
using OrderProduct.Infrastructure.Repository.IRepository;
using OrderProduct.Shared.Dtos.ProductDtos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OrderProduct.Application.Services.Productsp
{


    public class ProductService : IProductService
    {
        private readonly IUnitOfWork _unitOfWork;
        //private readonly ApplicationDbContext _context;

        public ProductService(IUnitOfWork unitOfWork
            //ApplicationDbContext context
            )
        {
            _unitOfWork = unitOfWork;
            //_context = context;
        }

        public async Task<ProductResponseDto> CreateProductAsync(CreateProductDto dto, CancellationToken cancellationToken = default)
        {
            var product = new Product { Name = dto.Name,Description= dto.Description, Price = dto.Price,StockQuantity=dto.StockQuantity };

            await _unitOfWork.Product.AddAsync(product, cancellationToken);

            try
            {
                await _unitOfWork.SaveAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                throw new InvalidOperationException("Concurrency conflict while creating product", ex);
            }

            return MapToResponseDto(product);
        }

        public async Task<ProductResponseDto?> GetProductAsync(int id, CancellationToken cancellationToken = default)
        {
            var product = await _unitOfWork.Product.GetAsync(
       p => p.ProductId == id,
       includeProperties: null, // optional if you want related data
       tracked: false,
       cancellationToken: cancellationToken
   );

            return product == null ? null : MapToResponseDto(product);
        }

        public async Task<List<ProductResponseDto>> GetAllProductsAsync(CancellationToken cancellationToken = default)
        {

            var products = await _unitOfWork.Product.GetAllAsync(
                includeProperties: null,
                cancellationToken: cancellationToken
            );

            return products.Select(MapToResponseDto).ToList();
        }



        public async Task<bool> UpdateProductAsync(int id, UpdateProductDto dto, CancellationToken cancellationToken = default)
        {
            // Get product without tracking first
            var product = await _unitOfWork.Product.GetAsync(
                p => p.ProductId == id,
                includeProperties: null,
                tracked: true, // we want EF tracking here since we’ll modify the entity
                cancellationToken: cancellationToken
            );

            if (product == null)
                return false;

            // Update fields
            product.Name = dto.Name;
            product.Price = dto.Price;
            product.Description = dto.Description;
            product.StockQuantity = dto.StockQuantity;

            // Save changes
            await _unitOfWork.SaveAsync(cancellationToken);
            return true;
        }

        public async Task<bool> DeleteProductAsync(int id, CancellationToken cancellationToken = default)
        {
            var product = await _unitOfWork.Product.GetAsync(
                p => p.ProductId == id,
                includeProperties: null,
                tracked: true, // must be tracked for removal
                cancellationToken: cancellationToken
            );

            if (product == null)
                return false;

            _unitOfWork.Product.Remove(product);
            await _unitOfWork.SaveAsync(cancellationToken);

            return true;
        }


       
        private ProductResponseDto MapToResponseDto(Product product) =>
            new ProductResponseDto { ProductId = product.ProductId,Description=product.Description, Name = product.Name, Price = product.Price, StockQuantity=product.StockQuantity };
    }

   
}
