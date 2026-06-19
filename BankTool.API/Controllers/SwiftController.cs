using BankTool.Application.Swift;
using BankTool.Domain;
using Microsoft.AspNetCore.Mvc;

namespace BankTool.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SwiftController : ControllerBase
    {
        private readonly ISwiftService _service;

        public SwiftController(ISwiftService service)
        {
            _service = service;
        }

        [HttpPost("parse")]
        public async Task<IActionResult> Parse()
        {
            using var reader = new StreamReader(Request.Body);
            var xml = await reader.ReadToEndAsync();

            var result = _service.Process(xml);

            if (!result.Success)
            {
                return BadRequest(new
                {
                    success = false,
                    error = result.ErrorMessage
                });
            }

            var correlationId = HttpContext.Items["CorrelationId"]?.ToString();

            return Ok(new ApiResponse<SwiftMessage>
            {
                Success = true,
                Data = result.Data,
                Error = null,
                CorrelationId = correlationId
            });
        }
    }
}