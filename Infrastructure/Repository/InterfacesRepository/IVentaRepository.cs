using Domain.Model;
using Domain.Model.Dto.Venta;
using Utilities.Shared;

namespace Infrastructure.Repository.InterfacesRepository
{
    public interface IVentaRepository
    {
        Task<string> ObtenerNumeroDocumentoAsync();
        Task<Paginacion<Venta>> ListarVentasPaginacionAsync(int pageNumber, int pageSize, string filtro, IReadOnlyCollection<int> idsCliente, DateOnly? desde, DateOnly? hasta);
        Task<VentaSpDto?> ObtenerVentaAsync(string numeroDocumento);
        Task<List<DetalleVentaSpDto>> ObtenerDetallesVentaAsync(int idCompra);
        Task<bool> RegistrarVentaAsync(Ventas ventaDto);
    }
}
