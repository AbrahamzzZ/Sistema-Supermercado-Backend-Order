using Infrastructure.Repository.InterfacesServices;
using Microsoft.AspNetCore.Mvc;
using Utilities.Shared;
using Microsoft.AspNetCore.Authorization;
using Domain.Model.Dto.Compra;

namespace Order.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class CompraController : ControllerBase
    {
        private readonly ICompraService _compraService;

        public CompraController(ICompraService compraService)
        {
            _compraService = compraService;
        }

        // GET: api/compra/numero-documento
        [HttpGet("numero-documento")]
        public async Task<ActionResult> GetObtenerNumeroDocumento()
        {
            var response = await _compraService.ObtenerNumeroDocumentoAsync();
            return Ok(response);
        }

        // GET: api/compra/paginacion?pageNumber=1&pageSize=10&filtro=&desde=yyyy-MM-dd&hasta=yyyy-MM-dd
        [HttpGet("paginacion")]
        public async Task<ActionResult<ApiResponse<Paginacion<CompraHistorialRespuesta>>>> GetComprasPaginacion(int pageNumber = 1, int pageSize = 10, string filtro = "", DateOnly? desde = null, DateOnly? hasta = null)
        {
            var response = await _compraService.ListarComprasPaginacionAsync(pageNumber, pageSize, filtro, desde, hasta);
            return response.IsSuccess ? Ok(response) : BadRequest(response);
        }

        // GET: api/compra/{numeroDocumento}
        [HttpGet("{numeroDocumento}")]
        public async Task<ActionResult<CompraRespuesta>> GetObtenerCompra(string numeroDocumento)
        {
            var compra = await _compraService.ObtenerCompraAsync(numeroDocumento);
            return Ok(compra);
        }

        // GET: api/compra/detalles/{idCompra}
        [HttpGet("detalles/{idCompra}")]
        public async Task<ActionResult<List<DetalleCompras>>> GetObtenerDetallesCompra(int idCompra)
        {
            var detalles = await _compraService.ObtenerDetallesCompraAsync(idCompra);
            return Ok(detalles);
        }

        // POST: api/compra
        [HttpPost]
        public async Task<IActionResult> PostRegistrarCompra([FromBody] Compras compraDto)
        {
            var response = await _compraService.RegistrarCompraAsync(compraDto);
            if (!response.IsSuccess)
                return BadRequest(response);

            return Ok(response);
        }
    }
}
