using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrderController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrderController(IOrderService orderService)
        {
            _orderService = orderService;
        }
        // POST: api/orders
        [HttpPost]
        public async Task<IActionResult> SubmitOrder(int userId, [FromBody] CreateOrderRequestDto dto)
        {
            var result = await _orderService.SubmitOrderAsync(userId, dto);
            return Ok(result);
        }

        // GET: api/orders/job/5
        [HttpGet("job/{jobId}")]
        public async Task<IActionResult> GetOrdersByJobId(int jobId)
        {
            var result = await _orderService.GetOrdersByJobIdAsync(jobId);
            return Ok(result);
        }

        // GET: api/orders/company/3
        [HttpGet("company/{companyId}")]
        public async Task<IActionResult> GetOrdersByCompanyId(int companyId)
        {
            var result = await _orderService.GetOrdersByCompanyIdAsync(companyId);
            return Ok(result);
        }

        // GET: api/orders/user/7
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetOrdersByUserId(int userId)
        {
            var result = await _orderService.GetOrdersByUserIdAsync(userId);
            return Ok(result);
        }

        // PUT: api/orders/10/status
        [HttpPut("{orderId}/status")]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, [FromBody] UpdateOrderStatusRequestDto dto)
        {
            var success = await _orderService.UpdateOrderStatusAsync(orderId, dto);
            if (!success)
                return NotFound();
            return NoContent();
        }
    }
}

