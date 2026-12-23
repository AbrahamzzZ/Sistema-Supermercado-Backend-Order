using Domain.Model.Dto.Admin;
using Infrastructure.Services.Interface;
using System.Net.Http.Json;
using Utilities.Shared;

namespace Infrastructure.Services
{
    public class AdminApiClient : IAdminCompraApiClient, IAdminVentaApiClient
    {
        private readonly HttpClient _client;

        public AdminApiClient(IHttpClientFactory factory)
        {
            _client = factory.CreateClient("AdminApi");
        }

        public async Task<ProveedorAdmin?> ObtenerProveedorAsync(int id) => await GetAsync<ProveedorAdmin>($"/admin/Proveedor/{id}");

        public async Task<TransportistaAdmin?> ObtenerTransportistaAsync(int id) => await GetAsync<TransportistaAdmin>($"/admin/Transportista/{id}");

        public async Task<ClienteAdmin?> ObtenerClienteAsync(int id) => await GetAsync<ClienteAdmin>($"/admin/Cliente/{id}");

        public async Task<SucursalAdmin?> ObtenerSucursalAsync(int id) => await GetAsync<SucursalAdmin>($"/admin/Sucursal/{id}");

        public async Task<ProductoAdmin?> ObtenerProductoAsync(int id) => await GetAsync<ProductoAdmin>($"/admin/Producto/{id}");

        public async Task<List<ClienteAdmin>> ListarClientesAsync() => await GetAsync<List<ClienteAdmin>>("/admin/Cliente") ?? new List<ClienteAdmin>();

        public async Task<List<ProveedorAdmin>> ListarProveedoresAsync() => await GetAsync<List<ProveedorAdmin>>("/admin/Proveedor") ?? new List<ProveedorAdmin>();

        private async Task<T?> GetAsync<T>(string url)
        {
            var response = await _client.GetAsync(url);

            if (!response.IsSuccessStatusCode)
                return default;

            var apiResponse = await response.Content
                .ReadFromJsonAsync<ApiResponse<T>>();

            if (apiResponse is null || !apiResponse.IsSuccess)
                return default;

            return apiResponse.Data;
        }
    }
}
