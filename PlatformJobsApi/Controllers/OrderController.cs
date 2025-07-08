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
    }
}
