using Domain.Model.Dto.Venta;
using Utilities.Shared;

namespace Infrastructure.Repository.InterfacesServices
{
    public interface IVentaService
    {
        Task<ApiResponse<string>> ObtenerNumeroDocumentoAsync();
        Task<ApiResponse<Paginacion<VentaHistorialRespuesta>>> ListarVentasPaginacionAsync(int pageNumber, int pageSize, string? filtro = "", DateOnly? desde = null, DateOnly? hasta = null);
        Task<ApiResponse<VentaRespuesta>> ObtenerVentaAsync(string numeroDocumento);
        Task<ApiResponse<List<DetalleVentasRepuesta>>> ObtenerDetallesVentaAsync(int idCompra);
        Task<ApiResponse<object>> RegistrarVentaAsync(Ventas ventaDto);
    }
}
