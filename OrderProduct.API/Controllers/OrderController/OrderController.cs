using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderProduct.Application.Services.IServices.IOrder;
using OrderProduct.Shared.Dtos.OrderDtos;

namespace OrderProduct.API.Controllers.OrderController
{
    //public class OrderController
    //{

        [Route("api/order")]
        [ApiController]
        //[Authorize(Roles = "Customer")]
        public class OrderController : ControllerBase
        {
            private readonly IOrderService _orderService;

            public OrderController(IOrderService orderService)
            {
                _orderService = orderService;
            }


            private string GetUserId() =>
                User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? throw new UnauthorizedAccessException();

        [Authorize(Roles = "Customer")]

        [HttpPost]
            public async Task<IActionResult> Create([FromBody] CreateOrderDto dto, CancellationToken cancellationToken)
            {
                if (!ModelState.IsValid) return BadRequest(ModelState);

                try
                {
                    var result = await _orderService.CreateOrderAsync(dto, GetUserId(), cancellationToken);
                    return CreatedAtAction(nameof(GetById), new { id = result.OrderId }, result);
                }
                catch (Exception ex)
                {
                    return BadRequest(new { message = ex.Message });
                }
            }
        
        [Authorize(Roles = "Admin,Customer")]

        [HttpGet("{id}")]
            public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
            {
                var order = await _orderService.GetOrderByIdAsync(id, GetUserId(), cancellationToken);
                return order == null ? NotFound() : Ok(order);
            }
        [Authorize(Roles = "Admin,Customer")]

        [HttpGet]
            public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
            {
                var orders = await _orderService.GetAllOrdersAsync(GetUserId(), cancellationToken);
                return Ok(orders);
            }

        [Authorize(Roles = "Admin")]

        [HttpPut("{id}/status")]
            public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateOrderStatusDto dto, CancellationToken cancellationToken)
            {
                var updated = await _orderService.UpdateOrderStatusAsync(id, dto, cancellationToken);
                return !updated ? NotFound() : Ok("Order status updated successfully.");
            }
        }

    //}
}
