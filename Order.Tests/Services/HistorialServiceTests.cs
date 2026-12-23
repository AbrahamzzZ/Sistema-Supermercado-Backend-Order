using Domain.Model;
using Domain.Model.Dto.Admin;
using Domain.Model.Dto.Compra;
using Domain.Model.Dto.Venta;
using Infrastructure.Kafka;
using Infrastructure.Repository.InterfacesRepository;
using Infrastructure.Security;
using Infrastructure.Services;
using Infrastructure.Services.Interface;
using Infrastructure.Services.Validators;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Utilities.Shared;

namespace Order.Tests.Services
{
    [TestClass]
    public class HistorialServiceTests
    {
        private Mock<IVentaRepository> _ventas = null!;
        private Mock<ICompraRepository> _compras = null!;
        private Mock<IAdminVentaApiClient> _adminVenta = null!;
        private Mock<IAdminCompraApiClient> _adminCompra = null!;
        private Mock<IAuthApiClient> _auth = null!;
        private VentaService _ventaService = null!;
        private CompraService _compraService = null!;

        [TestInitialize]
        public void Inicializar()
        {
            _ventas = new Mock<IVentaRepository>();
            _compras = new Mock<ICompraRepository>();
            _adminVenta = new Mock<IAdminVentaApiClient>();
            _adminCompra = new Mock<IAdminCompraApiClient>();
            _auth = new Mock<IAuthApiClient>();

            _ventaService = new VentaService(_ventas.Object, new VentaValidator(), Mock.Of<IMasterData>(), Mock.Of<IInventoryClient>(),
                _adminVenta.Object, _auth.Object, Mock.Of<IKafkaProducer>(), Mock.Of<ICurrentUserService>(), NullLogger<VentaService>.Instance);
            _compraService = new CompraService(_compras.Object, new CompraValidator(), Mock.Of<IMasterData>(), Mock.Of<IInventoryClient>(),
                _adminCompra.Object, _auth.Object, Mock.Of<IKafkaProducer>(), Mock.Of<ICurrentUserService>(), NullLogger<CompraService>.Instance);
        }

        [TestMethod]
        public async Task ListarVentas_FiltroPorNombre_DebeEnviarLosIdsDeLosClientesQueCoinciden()
        {
            _adminVenta.Setup(a => a.ListarClientesAsync()).ReturnsAsync(new List<ClienteAdmin>
            {
                new() { Id_Cliente = 1, Nombres = "Ana", Apellidos = "Torres", Cedula = "0911111111" },
                new() { Id_Cliente = 2, Nombres = "Luis", Apellidos = "Pérez", Cedula = "0922222222" }
            });
            IReadOnlyCollection<int>? idsEnviados = null;
            _ventas.Setup(r => r.ListarVentasPaginacionAsync(1, 10, "ana torres", It.IsAny<IReadOnlyCollection<int>>(), null, null))
                .Callback<int, int, string, IReadOnlyCollection<int>, DateOnly?, DateOnly?>((_, _, _, ids, _, _) => idsEnviados = ids)
                .ReturnsAsync(new Paginacion<Venta>());

            var resultado = await _ventaService.ListarVentasPaginacionAsync(1, 10, "  ana torres ");

            Assert.IsTrue(resultado.IsSuccess);
            CollectionAssert.AreEqual(new[] { 1 }, idsEnviados!.ToArray());
        }

        [TestMethod]
        public async Task ListarVentas_DebeCompletarLosNombresDeCadaFila()
        {
            var venta = new Venta { IdVenta = 5, IdCliente = 1, IdSucursal = 3, IdUsuario = 7, NumeroDocumento = "00005", MontoTotal = 12.5m };
            _ventas.Setup(r => r.ListarVentasPaginacionAsync(1, 10, "", It.IsAny<IReadOnlyCollection<int>>(), null, null))
                .ReturnsAsync(new Paginacion<Venta> { Items = [venta], TotalCount = 1, PageNumber = 1, PageSize = 10 });
            _adminVenta.Setup(a => a.ObtenerClienteAsync(1)).ReturnsAsync(new ClienteAdmin { Nombres = "Ana", Apellidos = "Torres", Cedula = "0911111111" });
            _adminVenta.Setup(a => a.ObtenerSucursalAsync(3)).ReturnsAsync(new SucursalAdmin { Nombre_Sucursal = "Centro" });
            _auth.Setup(a => a.ObtenerUsuarioAsync(7)).ReturnsAsync(new UsuarioAdmin { Nombre_Completo = "Cajero Uno" });

            var resultado = await _ventaService.ListarVentasPaginacionAsync(1, 10, "");

            var fila = resultado.Data!.Items.Single();
            Assert.AreEqual("Ana Torres", fila.Nombre_Cliente);
            Assert.AreEqual("0911111111", fila.Cedula_Cliente);
            Assert.AreEqual("Centro", fila.Nombre_Sucursal);
            Assert.AreEqual("Cajero Uno", fila.Nombre_Usuario);
            Assert.AreEqual(12.5m, fila.Monto_Total);
            Assert.AreEqual(1, resultado.Data.TotalCount);
            _adminVenta.Verify(a => a.ListarClientesAsync(), Times.Never);
        }

        [TestMethod]
        public async Task ListarVentas_SiAdminFallaAlCompletarNombres_NoDebeFallarElHistorial()
        {
            _ventas.Setup(r => r.ListarVentasPaginacionAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<IReadOnlyCollection<int>>(), null, null))
                .ReturnsAsync(new Paginacion<Venta> { Items = [new Venta { IdVenta = 1, IdCliente = 9 }], TotalCount = 1 });
            _adminVenta.Setup(a => a.ObtenerClienteAsync(9)).ThrowsAsync(new HttpRequestException("Admin caído"));

            var resultado = await _ventaService.ListarVentasPaginacionAsync(1, 10, "");

            Assert.IsTrue(resultado.IsSuccess);
            Assert.IsNull(resultado.Data!.Items.Single().Nombre_Cliente);
        }

        [TestMethod]
        public async Task ListarCompras_RangoDeFechasInvalido_DebeRetornarError()
        {
            var resultado = await _compraService.ListarComprasPaginacionAsync(1, 10, "", new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 1));

            Assert.IsFalse(resultado.IsSuccess);
            Assert.AreEqual(Mensajes.MESSAGE_RANGO_FECHAS_INVALIDO, resultado.Message);
            _compras.Verify(r => r.ListarComprasPaginacionAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>()), Times.Never);
        }

        [TestMethod]
        public async Task ListarCompras_SinResultados_DebeRetornarPaginaVaciaSinError()
        {
            _compras.Setup(r => r.ListarComprasPaginacionAsync(1, 100, "", It.IsAny<IReadOnlyCollection<int>>(), null, null))
                .ReturnsAsync(new Paginacion<Compra>());

            var resultado = await _compraService.ListarComprasPaginacionAsync(0, 500, null);

            Assert.IsTrue(resultado.IsSuccess);
            Assert.AreEqual(Mensajes.MESSAGE_QUERY_EMPTY, resultado.Message);
            Assert.AreEqual(0, resultado.Data!.Items.Count);
        }
    }
}
