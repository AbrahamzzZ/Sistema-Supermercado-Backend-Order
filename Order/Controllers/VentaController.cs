using Domain.Model.Dto.Venta;
using Infrastructure.Repository.InterfacesServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Utilities.Shared;

namespace Order.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class VentaController : ControllerBase
    {
        private readonly IVentaService _ventaService;

        public VentaController(IVentaService ventaService)
        {
            _ventaService = ventaService;
        }

        // GET: api/venta/numero-documento
        [HttpGet("numero-documento")]
        public async Task<ActionResult> GetObtenerNumeroDocumento()
        {
            var response = await _ventaService.ObtenerNumeroDocumentoAsync();
            return Ok(response);
        }

        // GET: api/venta/paginacion?pageNumber=1&pageSize=10&filtro=&desde=yyyy-MM-dd&hasta=yyyy-MM-dd
        [HttpGet("paginacion")]
        public async Task<ActionResult<ApiResponse<Paginacion<VentaHistorialRespuesta>>>> GetVentasPaginacion(int pageNumber = 1, int pageSize = 10, string filtro = "", DateOnly? desde = null, DateOnly? hasta = null)
        {
            var response = await _ventaService.ListarVentasPaginacionAsync(pageNumber, pageSize, filtro, desde, hasta);
            return response.IsSuccess ? Ok(response) : BadRequest(response);
        }

        // GET: api/venta/{numeroDocumento}
        [HttpGet("{numeroDocumento}")]
        public async Task<ActionResult<VentaRespuesta>> GetObtenerVenta(string numeroDocumento)
        {
            var venta = await _ventaService.ObtenerVentaAsync(numeroDocumento);
            return Ok(venta);
        }

        // GET: api/venta/detalles/{idVenta}
        [HttpGet("detalles/{idVenta}")]
        public async Task<ActionResult<List<DetalleVentas>>> GetObtenerDetallesVenta(int idVenta)
        {
            var detalles = await _ventaService.ObtenerDetallesVentaAsync(idVenta);
            return Ok(detalles);
        }

        // POST: api/venta
        [HttpPost]
        public async Task<IActionResult> PostRegistrarVenta([FromBody] Ventas ventaDto)
        {
            var response = await _ventaService.RegistrarVentaAsync(ventaDto);
            if (!response.IsSuccess)
                return BadRequest(response);

            return Ok(response);
        }
    }
}
