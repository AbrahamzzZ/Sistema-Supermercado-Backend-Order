using Domain.Model.Dto.Compra;
using Utilities.Shared;

namespace Infrastructure.Repository.InterfacesServices
{
    public interface ICompraService
    {
        Task<ApiResponse<string>> ObtenerNumeroDocumentoAsync();
        Task<ApiResponse<Paginacion<CompraHistorialRespuesta>>> ListarComprasPaginacionAsync(int pageNumber, int pageSize, string? filtro = "", DateOnly? desde = null, DateOnly? hasta = null);
        Task<ApiResponse<CompraRespuesta>> ObtenerCompraAsync(string numeroDocumento);
        Task<ApiResponse<List<DetalleComprasRepuesta>>> ObtenerDetallesCompraAsync(int idCompra);
        Task<ApiResponse<object>> RegistrarCompraAsync(Compras compraDto);
    }
}
