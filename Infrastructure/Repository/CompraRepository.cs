using Domain.Context;
using Domain.Model;
using Domain.Model.Dto.Compra;
using Infrastructure.Repository.InterfacesRepository;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using Utilities.Shared;

namespace Infrastructure.Repository
{
    public class CompraRepository : ICompraRepository
    {
        private readonly OrderSistemaSupermercadoContext _context;

        public CompraRepository(OrderSistemaSupermercadoContext context)
        {
            _context = context;
        }

        public async Task<string> ObtenerNumeroDocumentoAsync()
        {
            string nuevoNumero = "00001";

            var ultimaCompra = await _context.Compras
                .OrderByDescending(c => c.IdCompra)
                .FirstOrDefaultAsync();

            if (ultimaCompra != null && !string.IsNullOrEmpty(ultimaCompra.NumeroDocumento))
            {
                if (int.TryParse(ultimaCompra.NumeroDocumento, out int numero))
                {
                    numero++;
                    nuevoNumero = numero.ToString("D5");
                }
            }

            return nuevoNumero;
        }

        public async Task<Paginacion<Compra>> ListarComprasPaginacionAsync(int pageNumber, int pageSize, string filtro, IReadOnlyCollection<int> idsProveedor, DateOnly? desde, DateOnly? hasta)
        {
            var consulta = _context.Compras.AsNoTracking();

            if (desde.HasValue)
            {
                var inicio = desde.Value.ToDateTime(TimeOnly.MinValue);
                consulta = consulta.Where(x => x.FechaCompra >= inicio);
            }

            if (hasta.HasValue)
            {
                var finExclusivo = hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
                consulta = consulta.Where(x => x.FechaCompra < finExclusivo);
            }

            if (!string.IsNullOrWhiteSpace(filtro))
            {
                var ids = idsProveedor.ToList();
                consulta = consulta.Where(x => (x.NumeroDocumento != null && x.NumeroDocumento.Contains(filtro))
                    || (x.IdProveedor != null && ids.Contains(x.IdProveedor.Value)));
            }

            var total = await consulta.CountAsync();
            var items = await consulta
                .OrderByDescending(x => x.FechaCompra)
                .ThenByDescending(x => x.IdCompra)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new Paginacion<Compra> { Items = items, TotalCount = total, PageNumber = pageNumber, PageSize = pageSize };
        }

        public async Task<CompraSpDto?> ObtenerCompraAsync(string numeroDocumento)
        {
            var resultado = await _context.Set<CompraSpDto>()
                .FromSqlRaw("EXEC PA_OBTENER_COMPRA @Numero_Documento", new SqlParameter("@Numero_Documento", numeroDocumento))
                .AsNoTracking()
                .ToListAsync();

            return resultado.FirstOrDefault();
        }

        public async Task<List<DetalleCompraSpDto>> ObtenerDetallesCompraAsync(int idCompra)
        {
            return await _context.Set<DetalleCompraSpDto>()
                .FromSqlRaw("EXEC PA_OBTENER_DETALLES_COMPRA @Id_Compra", new SqlParameter("@Id_Compra", idCompra))
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<bool> RegistrarCompraAsync(Compras compraDto)
        {
            string nuevoNumeroDocumento = await ObtenerNumeroDocumentoAsync();

            var tablaDetalle = new DataTable();
            tablaDetalle.Columns.Add("Id_Producto", typeof(int));
            tablaDetalle.Columns.Add("Precio_Compra", typeof(decimal));
            tablaDetalle.Columns.Add("Precio_Venta", typeof(decimal));
            tablaDetalle.Columns.Add("Cantidad", typeof(int));
            tablaDetalle.Columns.Add("SubTotal", typeof(decimal));

            foreach (var item in compraDto.Detalles)
            {
                tablaDetalle.Rows.Add(item.Id_Producto, item.Precio_Compra, item.Precio_Venta, item.Cantidad, item.SubTotal);
            }

            var resultadoParam = new SqlParameter("@RESULTADO", SqlDbType.Bit)
            {
                Direction = ParameterDirection.Output
            };

            var parametros = new[]
            {
                new SqlParameter("@ID_USUARIO", compraDto.Id_Usuario),
                new SqlParameter("@ID_SUCURSAL", compraDto.Id_Sucursal),
                new SqlParameter("@ID_PROVEEDOR", compraDto.Id_Proveedor),
                new SqlParameter("@ID_TRANSPORTISTA", compraDto.Id_Transportista),
                new SqlParameter("@TIPO_DOCUMENTO", compraDto.Tipo_Documento),
                new SqlParameter("@NUMERO_DOCUMENTO", compraDto.Numero_Documento),
                //new SqlParameter("@NUMERO_DOCUMENTO",nuevoNumeroDocumento),
                new SqlParameter("@DETALLE_COMPRA", SqlDbType.Structured)
                {
                    TypeName = "TI_Detalle_Compra",
                    Value = tablaDetalle
                },
                resultadoParam
            };

            await _context.Database.ExecuteSqlRawAsync("EXEC PA_REGISTRAR_COMPRA @ID_USUARIO, @ID_SUCURSAL, @ID_PROVEEDOR, @ID_TRANSPORTISTA, @TIPO_DOCUMENTO, @NUMERO_DOCUMENTO, @DETALLE_COMPRA, @RESULTADO OUT", parametros);

            return (bool)resultadoParam.Value;
        }
    }
}
