using AcerosApp.Models;
using AcerosApp.Models.Ventas;
using AcerosApp.Views;
using Microsoft.Data.SqlClient;
using Syncfusion.Maui.Toolkit.Popup;
using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Net.Mime;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
//using Windows.Web.Http;

namespace AcerosApp.Services
{
    public class ApiServices
    {
        private readonly HttpClient _http;

        public ApiServices()
        {
            _http = new HttpClient
            {
                BaseAddress = new Uri("http://192.168.100.122:5000")
            };
            // Añade esta línea para que el servidor no cierre el socket por "desconocido"
            _http.DefaultRequestHeaders.Add("User-Agent", "HttpClient-Android");
            _http.Timeout = TimeSpan.FromSeconds(30);
        }

        public async Task<Usuario?> LoginAsync(string user, string pass)
        {
            var response = await _http.PostAsJsonAsync("api/auth/login", new
            {
                UserName = user, // 👈 nombre igual al del record LoginDto
                Password = pass
            });
            //Console.WriteLine(_http.BaseAddress + "api/auth/login");
            //Console.WriteLine($"Response: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadFromJsonAsync<JsonElement>();
                return new Usuario
                {
                    Id = json.GetProperty("id").GetInt32(),
                    UsuarioNombre = json.GetProperty("usuario").GetString(),
                    Puesto = json.GetProperty("puesto").GetString(),
                    SucursalUsuario = json.GetProperty("sucursal").GetString(),
                    NombreGafete = json.GetProperty("gafete").GetString(),
                    FotoUsuario = json.TryGetProperty("foto", out var fotoprop) && fotoprop.ValueKind != JsonValueKind.Null ? fotoprop.GetString() : null
                };
            }

            return null;
        }

        public async Task<List<Sucursal>> ObtenerSucursalesAsync()
        {
            var response = await _http.GetAsync("api/catalogos/sucursales");

            if (!response.IsSuccessStatusCode)
            {
                return new List<Sucursal>();
            }
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<Sucursal>>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task<List<Sucursal>> ObtenerSucursalesUsuarioAsync(int idEmpleado)
        {
            var response = await _http.GetAsync($"api/catalogos/sucursales-empleado/{idEmpleado}");

            if (!response.IsSuccessStatusCode)
            {
                return new List<Sucursal>();
            }
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<Sucursal>>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task<List<Producto>> BuscarProductosAsync(string nombre, int idSucursal, string Sucursal, int idCliente)
        {
            var url = $"api/productos?nombreProducto={nombre}&idSucursal={idSucursal}&nombreSucursal={Sucursal}&idCliente={idCliente}";
            try
            {
                var response = await _http.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    return new List<Producto>();
                }

                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<List<Producto>>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                    ?? new List<Producto>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error en BuscarProductosAsync: {ex.Message}");
                return new List<Producto>();
            }
        }

        public async Task<List<Producto>> BuscarProductosPopularesAsync(int IdSucursal, string Sucursal, int idCliente)
        {
            try
            {
                var url = $"api/productos/populares?idSucursal={IdSucursal}&nombreSucursal={Sucursal}&idCliente={idCliente}";
                var response = await _http.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync();
                    System.Diagnostics.Debug.WriteLine($"Error API: {response.StatusCode} - {error}");
                    return new List<Producto>();
                }
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<List<Producto>>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                    ?? new List<Producto>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Excepción: {ex.Message}");
                return new List<Producto>();
            }
        }

        public async Task<Producto> ObtenerProductoIdAsync(int id, int idSucursal, string nombreSucursal, int idCliente)
        {
            var url = $"api/productos/{id}?idSucursal={idSucursal}&nombreSucursal={nombreSucursal}&idCliente={idCliente}";
            try
            {
                var response = await _http.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    return null; // El producto no existe o hubo un error.
                }

                var json = await response.Content.ReadAsStringAsync();

                //Deserializamos un objeto unico de tipo producto.
                return JsonSerializer.Deserialize<Producto>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error en ApiServices: {ex.Message}");
                return null;
            }
        }

        public async Task<List<ProductoBusqueda>> ObtenerProductosLigeros(string nombre)
        {
            var url = $"api/productos/busqueda?nombre={nombre}";
            var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                return new List<ProductoBusqueda>();
            }
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<ProductoBusqueda>>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task<int> CrearCarritoAsync(int idEmpleado, int idCliente, int idSucursal)
        {
            var dto = new
            {
                IdEmpleado = idEmpleado,
                IdCliente = idCliente,
                IdSucursal = idSucursal
            };

            var json = JsonSerializer.Serialize(dto);

            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _http.PostAsync("api/carrito/crear", content);

            if (!response.IsSuccessStatusCode)
                return 0;

            var result = await response.Content.ReadAsStringAsync();

            return int.Parse(result);
        }

        public async Task<bool> AgregarProductoCarritoAsync(
            int idEmpleado,
            int idSucursal,
            int idProducto,
            string nombreProducto,
            int cantidad,
            decimal precio)
        {
            var dto = new
            {
                IdEmpleado = idEmpleado,
                IdSucursal = idSucursal,
                IdProducto = idProducto,
                NombreProducto = nombreProducto,
                Cantidad = cantidad,
                Precio = precio
            };

            var json = JsonSerializer.Serialize(dto);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _http.PostAsync("api/carrito/agregar-producto", content);

            if (!response.IsSuccessStatusCode)
            {
                string errorJson = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(errorJson);
                string mensaje = doc.RootElement.TryGetProperty("message", out var prop)
                    ? prop.GetString()
                    : "No se pudo procesar la solicitud en el servidor.";
                throw new Exception(mensaje);
            }
            return response.IsSuccessStatusCode; // Devuelve true si la API respondio bien
        }

        public async Task<(int idCarrito, int conteo, int idCliente, string nombreCliente, string formaEntrega)> ObtenerResumenCarritoAsync(int idEmpleado, int idSucursal)
        {
            try
            {
                var response = await _http.GetAsync($"api/carrito/conteo/{idEmpleado}/{idSucursal}");
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var resultado = JsonSerializer.Deserialize<JsonElement>(content);
                    return (
                        resultado.GetProperty("idCarrito").GetInt32(),
                        resultado.GetProperty("conteo").GetInt32(),
                        resultado.GetProperty("idCliente").GetInt32(),
                        resultado.GetProperty("nombreCliente").GetString(),
                        resultado.GetProperty("formaEntrega").GetString()
                        );
                }
                // Agregamos este return por si la respuesta no es 200 OK
                return (0, 0, 1, "PUBLICO GENERAL", "RECOGIDO");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error en ApiService: {ex.Message}");
                return (0, 0, 1, "PUBLICO GENERAL", "RECOGIDO");
            }
        }

        public async Task<CarritoRespuesta> DetalleCarritoAsync(int idCarrito)
        {
            try
            {
                var response = await _http.GetAsync($"api/carrito/detalle/{idCarrito}");
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var opciones = new JsonSerializerOptions {
                        PropertyNameCaseInsensitive = true
                    };
                    var resultado = JsonSerializer.Deserialize<CarritoRespuesta>(content, opciones);
                    return resultado;
                }
                // Si la respuesta no es exitosa (ej. 404 o 500)
                return new CarritoRespuesta { existe = false };
            }
            catch (Exception ex)
            {
                // Esto te dirá exactamente qué propiedad está causando el fallo
                Debug.WriteLine($"ERROR DE DESERIALIZACIÓN: {ex.Message}");
                return new CarritoRespuesta { existe = false };
            }
        }

        public async Task<bool> ActualizarCarritoAsync(int idCarrito, int idCliente, int idSucursal, string entrega = null, string pago = null, string inventario = null, DateTime? fechaEnvio = null)
        {
            try
            {
                var url = $"api/carrito/actualizar";

                var datosRequestBody = new
                {
                    IDCarrito = idCarrito,
                    IDCliente = idCliente,
                    IDSucursal = idSucursal,
                    FormaEntrega = entrega,
                    TipoPago = pago,
                    TipoInventario = inventario,
                    FechaEnvio = fechaEnvio
                };

                var response = await _http.PutAsJsonAsync(url, datosRequestBody);
                if (!response.IsSuccessStatusCode)
                {
                    string jsonString = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(jsonString);

                    string mensajeServidor = doc.RootElement.TryGetProperty("message", out var prop)
                        ? prop.GetString()
                        : $"Error en el servidor. Código: {response.StatusCode}";

                    throw new Exception(mensajeServidor);
                }
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error en ActualizarCarritoAsync: {ex.Message}");
                throw;
            }
        }

        public async Task<bool> EliminarProductoCarritoAsync(int idDetalle)
        {
            try
            {
                var response = await _http.DeleteAsync($"api/carrito/eliminar-producto/{idDetalle}");
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error API: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> VaciarCarritoAsync(int idCarrito)
        {
            try
            {
                var response = await _http.DeleteAsync($"api/carrito/vaciar/{idCarrito}");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<ClienteModel>> BuscarClientesAsync(string filtro)
        {
            try
            {
                string url = $"api/Clientes/buscar?filtro={Uri.EscapeDataString(filtro)}";

                var response = await _http.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var opciones = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    return JsonSerializer.Deserialize<List<ClienteModel>>(content, opciones);
                }
                return new List<ClienteModel>();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al buscar clientes: {ex.Message}");
                return new List<ClienteModel>();
            }
        }

        public async Task<ValidarVentaResponse> ValidarVentaAsync(ValidarVentaRequest request)
        {
            try
            {
                string url = $"api/Ventas/validar";

                var json = JsonSerializer.Serialize(request);

                var content = new StringContent(
                    json,
                    Encoding.UTF8,
                    "application/json");

                var response = await _http.PostAsync(url, content);
                var responseContent = await response.Content.ReadAsStringAsync();
                // DEBUG
                Debug.WriteLine($"STATUS: {response.StatusCode}");
                Debug.WriteLine($"RESPUESTA: {responseContent}");
                if (string.IsNullOrWhiteSpace(responseContent))
                {
                    return new ValidarVentaResponse
                    {
                        EsValido = false,
                        Mensaje = "La API devolvió una respuesta vacía"
                    };
                }
                var opciones = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                return JsonSerializer.Deserialize<ValidarVentaResponse>
                    (responseContent, opciones);

                ////Aunque sea BadRequest(400) intentamos leer el mensaje del backend
                //return JsonSerializer.Deserialize<ValidarVentaResponse>(
                //    responseContent,
                //    opciones)
                //    ?? new ValidarVentaResponse
                //    {
                //        EsValido = false,
                //        Mensaje = "Error al validar venta"
                //    };
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al validar venta: {ex}");

                return new ValidarVentaResponse
                {
                    EsValido = false,
                    Mensaje = ex.Message
                };
            }
        }

        public async Task<GenerarVentaResponse> GenerarVentaAsync(GenerarVentaRequest request)
        {
            try
            {
                string url = $"api/Ventas/GenerarVenta";

                var response = await _http.PostAsJsonAsync(url, request);

                if (!response.IsSuccessStatusCode)
                {
                    var error =
                        await response.Content.ReadAsStringAsync();

                    return new GenerarVentaResponse
                    {
                        EsCorrecto = false,
                        Mensaje = error
                    };
                }

                var result = await response.Content
                    .ReadFromJsonAsync<GenerarVentaResponse>();

                return result ?? new GenerarVentaResponse
                {
                    EsCorrecto = false,
                    Mensaje = "Sin respuesta del servidor"
                };
            }
            catch (Exception ex)
            {
                return new GenerarVentaResponse
                {
                    EsCorrecto = false,
                    Mensaje = ex.Message
                };
            }
        }

        public async Task<(bool EsValido, string Mensaje)> VerificarCreditoClienteAsync(int idCliente, decimal totalVenta, string tipoVenta)
        {
            try
            {
                string totalFormateado = totalVenta.ToString(System.Globalization.CultureInfo.InvariantCulture);
                string url = $"api/carrito/validar-credito?idCliente={idCliente}&totalVenta={totalFormateado}&tipoVenta={Uri.EscapeDataString(tipoVenta)}";

                var response = await _http.GetAsync(url);
                string jsonString = await response.Content.ReadAsStringAsync();
                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(jsonString);
                    string mensajeExito = doc.RootElement.TryGetProperty("message", out var prop) ? prop.GetString() : "Crédito aprobado.";
                    return (true, mensajeExito);
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    using var doc = JsonDocument.Parse(jsonString);
                    string mensajeError = doc.RootElement.TryGetProperty("message", out var prop) ? prop.GetString() : "El cliente no cuenta con credito disponible.";
                    return (false, mensajeError);
                }
                return (false, "Servidor no disponible. No se pudo verificar el estado crediticio.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error en VerificarCreditoClienteAsync: {ex.Message}");
                return (false, "Error interno de red al validar el crédito.");
            }
        }

        public async Task<EncabezadoCarrito> ObtenerEncabezadoCarritoAsync(int idCarrito)
        {
            try
            {
                var response = await _http.GetAsync($"api/carrito/encabezado/{idCarrito}");

                if (!response.IsSuccessStatusCode)
                    return null;

                var json = await response.Content.ReadAsStringAsync();

                return JsonSerializer.Deserialize<EncabezadoCarrito>(
                    json,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
            }
            catch
            {
                return null;
            }
        }

        public async Task<List<BusquedaVentasRecogidas>> ObtenerVentasRecogidasAsync(string sucursal, int tipoAlmacen)
        {
            List<BusquedaVentasRecogidas> ventas = new();
            using (SqlConnection c = Conexion.Obtnerconexion())
            {
                await c.OpenAsync();
                string columnaAlmacen = tipoAlmacen == 1 ? "Almacen1" : "Almacen2";
                string consultarVentasRecogidas = $@"SELECT DISTINCT VenCliente,VenFOLIO,VenFecha,VenSucursal,VenFolioIncremental,VenTipoVenta,
                                   CASE WHEN ORDENCORTE.EstatusCorte = 'Cancelado' THEN NULL ELSE ORDENCORTE.FOLIOVENTA END AS OC,
                                   VENTAS.ESTATUSENTREGA FROM VENTAS 
                                   LEFT JOIN ORDENCORTE ON ORDENCORTE.SUCURSALVENTA = VENTAS.VenSucursal AND ORDENCORTE.FOLIOVENTA = VENTAS.VenFOLIO 
                                   WHERE VenSucursal = @Sucursal AND (VenSTATUS = 'Por firmar' AND VenSTATUS != 'Cuenta con prepago' OR (VENTAS.EstatusEntrega IN ('Pendiente','Entrega Parcial'))) 
                                   AND VenFormaEntrega = 'Recogido' AND (VENIMPORTEPENDIENTE = 0.00 OR (VENTIPOVENTA = 'Crédito' AND VenSUCURSAL = @Sucursal AND VENIMPORTEPENDIENTE > 0.00)) 
                                   AND VenTipoDocumento NOT IN ('SURTIDO COMPLETAMENTE','SURTIDO PARCIALMENTE','PENDIENTE DE SURTIR')  
                                   AND VENTAS.EstatusEntrega NOT IN ('CANCELADO','PARCIAL','Entregado','CANCELADO PARCIAL') AND {columnaAlmacen} IN ('SI','PARCIAL') ORDER BY VenFOLIO DESC";

                using (SqlCommand comando = new SqlCommand(consultarVentasRecogidas, c))
                {
                    comando.Parameters.AddWithValue("@Sucursal", sucursal);
                    using (SqlDataReader leer = await comando.ExecuteReaderAsync())
                    {
                        while (await leer.ReadAsync())
                        {
                            ventas.Add(new BusquedaVentasRecogidas
                            {
                                Folio = leer["VenFOLIO"].ToString(),
                                Cliente = leer["VenCLIENTE"].ToString(),
                                Fecha = Convert.ToDateTime(leer["VenFECHA"]).ToString("dd/MM/yyyy"),
                                Sucursal = leer["VenSucursal"].ToString(),
                                Tipo = leer["VenTipoVenta"].ToString(),
                                FolioIncremental = leer["VenFolioIncremental"].ToString(),
                                OrdenCorte = leer["OC"].ToString(),
                                EstatusEntrega = leer["ESTATUSENTREGA"].ToString()
                            });


                        }
                    }
                }
            } return ventas;
        }

        public async Task<string> ObtenerTipoEntrega(string folio, string sucursal)
        {
            int numero = 0;
            using SqlConnection con = Conexion.Obtnerconexion();
            await con.OpenAsync();

            string query = @"SELECT ENTREGA FROM VENTASNOAPLICADAS WHERE FOLIO = @Folio AND SUCURSALFOLIO = @Sucursal";
            using SqlCommand cmd = new(query, con);
            cmd.Parameters.AddWithValue("@Folio", folio);
            cmd.Parameters.AddWithValue("@Sucursal", sucursal);

            using SqlDataReader leer = await cmd.ExecuteReaderAsync();

            while (await leer.ReadAsync())
            {
                if (!Convert.IsDBNull(leer["ENTREGA"]))
                {
                    string entrega = leer["ENTREGA"].ToString();
                    if (entrega.Contains("Entregado"))
                    {
                        if (entrega.Contains("Entregado 2"))
                            numero = 2;
                        else if (entrega.Contains("Entregado 1"))
                            numero = 1;
                    }
                }
            }
            numero++;
            return numero.ToString();
        }

        public async Task<int> BusquedaTipoAlmacen(int FolioV, int Almacen)
        {
            using SqlConnection con = Conexion.Obtnerconexion();
            await con.OpenAsync();


            string query = $@"SELECT COUNT(*) FROM VENTASNOAPLICADAS WHERE TipoAlmacen <> @TipoAlmacen AND Entrega IS NULL AND VenFolioIncremental = @VenFolioIncremental";

            using SqlCommand cmd = new(query, con);
            cmd.Parameters.AddWithValue("@VenFolioIncremental", FolioV);
            cmd.Parameters.AddWithValue("@TipoAlmacen", Almacen);

            object resultado = await cmd.ExecuteScalarAsync();

            return resultado != null ? Convert.ToInt32(resultado) : 0;
        }

        public async Task<bool> ActualizarEntrega(int FolioIncremental)
        {
            using SqlConnection con = Conexion.Obtnerconexion();
            await con.OpenAsync();

            string query = @"UPDATE VENTAS SET VenSTATUS = 'Entrega parcial',VenFechaEntrega = GETDATE(), EstatusEntrega = 'Entrega parcial' WHERE VenFolioIncremental = @VenFolioIncremental";
            using SqlCommand cmd = new(query, con);
            cmd.Parameters.AddWithValue("@VenFolioIncremental", FolioIncremental);

            int filas = await cmd.ExecuteNonQueryAsync();
            return filas > 0;
        }

        public async Task<bool> VentaEntregado(int folio, int idEmpleado, string tipoEntrega, int tipo, string sucursal, string FolioIncremental, string OC, string Estatus)
        {
            try
            {
                using SqlConnection con = Conexion.Obtnerconexion();
                await con.OpenAsync();

                //PRIMER UPDATE
                string query1 = @"UPDATE VENTASNOAPLICADAS SET Entrega = @Entrega,IDEMPENTREGA = @IdEmpleado,fechaentrega = GETDATE()
                WHERE FOLIO = @Folio AND SUCURSALFOLIO = @SUCURSALFOLIO AND TipoAlmacen = @TipoAlmacen";

                using SqlCommand comando1 = new(query1, con);
                comando1.Parameters.AddWithValue("@Entrega", $"Entregado {tipoEntrega}");
                comando1.Parameters.AddWithValue("@IdEmpleado", idEmpleado);
                comando1.Parameters.AddWithValue("@Folio", folio);
                comando1.Parameters.AddWithValue("@SUCURSALFOLIO", sucursal);
                comando1.Parameters.AddWithValue("@TipoAlmacen", tipo);

                await comando1.ExecuteNonQueryAsync();

                //DEFINE LA COLUMNA ALMACEN
                string columnaAlmacen;

                if (tipo == 1)
                    columnaAlmacen = "Almacen1";
                else if (tipo == 2)
                    columnaAlmacen = "Almacen2";
                else
                    throw new Exception("Almacen Invalido");

                //SEGUNDO UPDATE
                string query2 = $@"UPDATE VENTAS SET VenSTATUS = 'Entregado',VenFechaEntrega = GETDATE(),EstatusEntrega = 'Entregado', {columnaAlmacen} = 'TERMINADO' WHERE VenFOLIO = @Folio AND VenSUCURSAL = @VenSUCURSAL";

                using SqlCommand comando2 = new(query2, con);
                comando2.Parameters.AddWithValue("@Folio", folio);
                comando2.Parameters.AddWithValue("@VenSUCURSAL", sucursal);
                await comando2.ExecuteNonQueryAsync();

                int pendientes = await BusquedaTipoAlmacen(Convert.ToInt32(FolioIncremental), tipo);

                if (pendientes > 0)
                {
                    await ActualizarEntrega(Convert.ToInt32(FolioIncremental));
                }

                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
                return false;
            }
        }

        public async Task<List<BusquedaOrdenesCompra>> ObtenerOrdenesAsync(string sucursal, int tipoAlmacen)
        {
            List<BusquedaOrdenesCompra> ordenes = new();
            using (SqlConnection con = Conexion.Obtnerconexion())
            {
                await con.OpenAsync();

                string consulta1 = @" SELECT DISTINCT C.OCFOLIO, OCPROVEDOR, OCFE 
                FROM ORDENCOMPRA O INNER JOIN dbo.OCPEDIDO C ON O.OCFOLIO = C.OCFOLIO INNER JOIN dbo.PRODUCTOS P ON C.OCPID = P.PID
                WHERE OCTD = @Sucursal AND O.OCSTATUS IN ('Colocada','Recibida Parcial') 
                AND NOMBRERUTA IS NOT NULL AND (O.OCSTATUSLOGISTICA = 'R' OR O.OCSTATUSLOGISTICA = 'e') 
                AND O.OCFORMAPEDIDO = 'Recogido' AND FechaEntrega IS NULL AND C.TipoAlmacen=@TipoAlmacen";

                using (SqlCommand comando1 = new SqlCommand(consulta1, con))
                {
                    comando1.Parameters.AddWithValue("@Sucursal", sucursal);
                    comando1.Parameters.AddWithValue("@TipoAlmacen", tipoAlmacen);
                    using (SqlDataReader leer1 = await comando1.ExecuteReaderAsync())
                    {
                        while (await leer1.ReadAsync())
                        {
                            ordenes.Add(new BusquedaOrdenesCompra {
                                Folio = leer1["OCFOLIO"].ToString(),
                                Proveedor = leer1["OCPROVEDOR"].ToString(),
                                Fecha = Convert.ToDateTime(leer1["OCFE"]).ToString("dd/MM/yyyy")
                            });
                        }
                    }
                }

                string consulta2 = @" SELECT DISTINCT C.OCFOLIO, OCPROVEDOR, OCFE 
                FROM ORDENCOMPRA O INNER JOIN dbo.OCPEDIDO C ON O.OCFOLIO = C.OCFOLIO INNER JOIN dbo.PRODUCTOS P ON C.OCPID = P.PID 
                WHERE OCTD = @Sucursal AND O.OCSTATUS IN ('Colocada','Recibida Parcial') AND O.NOMBRERUTA IS NULL 
                AND O.OCFORMAPEDIDO = 'Entregado Por Proveedor' AND FechaEntrega IS NULL AND C.TipoAlmacen=@TipoAlmacen";

                using (SqlCommand comando2 = new SqlCommand(consulta2, con))
                {
                    comando2.Parameters.AddWithValue("@Sucursal", sucursal);
                    comando2.Parameters.AddWithValue("@TipoAlmacen", tipoAlmacen);
                    using (SqlDataReader leer2 = await comando2.ExecuteReaderAsync())
                    {
                        while (await leer2.ReadAsync())
                        {
                            ordenes.Add(new BusquedaOrdenesCompra {
                                Folio = leer2["OCFOLIO"].ToString(),
                                Proveedor = leer2["OCPROVEDOR"].ToString(),
                                Fecha = Convert.ToDateTime(leer2["OCFE"]).ToString("dd/MM/yyyy")
                            });
                        }
                    }
                }
            } return ordenes;
        }

        public async Task<List<BusquedaDatosOrdenCompra>> DatosOrdenCompra(int Folio, int TipoAlmacen)
        {
            List<BusquedaDatosOrdenCompra> OrdenDatos = new();

            using (SqlConnection con = Conexion.Obtnerconexion())
            {
                await con.OpenAsync();

                string query = @"SELECT O.DESCRIPCION,
                O.CPROV,
                P.PMARCA,
                O.OCTOTALPIEZAS,
                O.CANTPAQUETES,
                O.PZPAQUETE,
                O.OCCostoPorPieza,
                P.PID,
                P.PFAMILIA,
                P.SUBPRODUCTOS 
                FROM  
                OCPEDIDO O INNER JOIN PRODUCTOS P ON O.OCPID = P.PID 
                WHERE OCFOLIO = @OCFOLIO AND O.TipoAlmacen = @TipoAlmacen";

                using (SqlCommand comando = new SqlCommand(query, con))
                {
                    comando.Parameters.AddWithValue("@OCFOLIO", Folio);
                    comando.Parameters.AddWithValue("@TipoAlmacen", TipoAlmacen);

                    using (SqlDataReader leer = await comando.ExecuteReaderAsync())
                    {
                        while (await leer.ReadAsync())
                        {
                            OrdenDatos.Add(new BusquedaDatosOrdenCompra
                            {
                                Descripcion = leer["DESCRIPCION"].ToString(),
                                Codigo = leer["CPROV"].ToString(),
                                Marca = leer["PMARCA"].ToString(),
                                CantidadSolicitada = leer["OCTOTALPIEZAS"].ToString(),
                                CantidadRecibida = "0.00",
                                CantidadPaquete = leer["CANTPAQUETES"].ToString(),
                                PiezaPaquete = leer["PZPAQUETE"].ToString(),
                                CostoPorPieza = leer["OCCostoPorPieza"].ToString(),
                                IDProducto = leer["PID"].ToString(),
                                PFamilia = leer["PFAMILIA"].ToString(),
                                Subproductos = null,
                                //ManejaSubproductos = leer["SUBPRODUCTOS"] != DBNull.Value && Convert.ToBoolean(leer["SUBPRODUCTOS"])

                            });
                        }
                    }
                }
            }
            return OrdenDatos;
        }

        public async Task<bool> OrdenCompraEntregado(string Sucursal, int Folio, string FolioDocumento, string Comentarios, string RazonSocial, int Almacen, DateTime Fecha, string Tipo, string DiasC, bool Cancelacion, bool Confirmar, List<BusquedaDatosOrdenCompra> productos)
        {
            int idEmpleado = SesionUsuario.IDUsuario;
            string nombreEmpleado = SesionUsuario.Usuario;
            using SqlConnection con = Conexion.Obtnerconexion();
            await con.OpenAsync();
            SqlTransaction trans = con.BeginTransaction();
            int IDMovimiento = await CargarFolioKardexAsync(con, trans);

            try
            {
                //SE CANCELA LA ORDEN DE COMPRA SI CANCELACION ESTA EN TRUE
                if (Cancelacion)
                {
                    string queryCancelar = @"UPDATE ORDENCOMPRA SET OCSTATUS = 'Cancelada' WHERE OCFOLIO = @OCFOLIO";
                    SqlCommand cmdCancelar = new(queryCancelar, con, trans);
                    cmdCancelar.Parameters.AddWithValue("@OCFOLIO", Folio);

                    await cmdCancelar.ExecuteNonQueryAsync();
                    trans.Commit();
                    return true;
                }

                //SE REALIZA EL PROCESO DE GUARDADO CUANDO CANCELACION ES FALSE Y CONFIRMACION ES TRUE
                if (Confirmar)
                {
                    string queryProducto = "";
                    decimal cantidadRecibida = 0;
                    decimal importe = 0;
                    decimal importeTotal = 0;
                    decimal SubTotalFinal = 0;
                    decimal iva = 0;
                    decimal ivaTotal = 0;
                    decimal costo = 0;
                    decimal subtotal = 0;
                    decimal pzTFinal = 0;

                    foreach (var producto in productos)
                    {
                        if (producto.Subproductos != "" && producto.Subproductos != " " && producto.Subproductos != null)
                        {
                            cantidadRecibida = decimal.Parse(producto.Subproductos);
                            queryProducto = $@"UPDATE PRODUCTOS SET Existencia{Sucursal} += @Cantidad WHERE PID = @PID";
                            SqlCommand cmdProducto = new(queryProducto, con, trans);
                            cmdProducto.Parameters.AddWithValue("@Cantidad", cantidadRecibida);
                            cmdProducto.Parameters.AddWithValue("@PID", producto.IDProducto);
                            await cmdProducto.ExecuteNonQueryAsync();

                        }
                        else
                        {
                            cantidadRecibida = decimal.Parse(producto.CantidadRecibida);
                            queryProducto = $@"UPDATE PRODUCTOS SET Existencia{Sucursal} += @Cantidad WHERE PID = @PID";
                            SqlCommand cmdProducto = new(queryProducto, con, trans);
                            cmdProducto.Parameters.AddWithValue("@Cantidad", cantidadRecibida);
                            cmdProducto.Parameters.AddWithValue("@PID", producto.IDProducto);
                            await cmdProducto.ExecuteNonQueryAsync();

                        }
                        string QueryRazonSocial = $@"UPDATE PRODUCTOS SET [{RazonSocial}] = ISNULL([{RazonSocial}],0) + @Cantidad WHERE PID = @PID";
                        SqlCommand ComandoRazon = new(QueryRazonSocial, con, trans);
                        ComandoRazon.Parameters.AddWithValue("@Cantidad", cantidadRecibida);
                        ComandoRazon.Parameters.AddWithValue("@PID", producto.IDProducto);
                        await ComandoRazon.ExecuteScalarAsync();

                        costo = decimal.Parse(producto.CostoPorPieza);
                        importe = Math.Round(costo * cantidadRecibida, 2);
                        subtotal = Math.Round(importe / 1.16m, 2);
                        iva = Math.Round(importe - subtotal, 2);
                        ivaTotal += iva;
                        SubTotalFinal += subtotal;
                        importeTotal += Math.Round((subtotal + iva), 2);

                        if (producto.Subproductos != "" && producto.Subproductos != " " && producto.Subproductos != null)
                        {
                            pzTFinal = cantidadRecibida;
                        }
                        else
                        {
                            pzTFinal = Math.Round(cantidadRecibida / decimal.Parse(producto.PiezaPaquete), 1);
                        }

                        //ACTUALIZA PRODUCTOS
                        string queryPedido = @"UPDATE OCPEDIDO 
                        SET OCCantidadSurtida = @OCCantidadSurtida,
                        OCIMPORTE = @OCIMPORTE,
                        OCTOTALPIEZAS = @OCTOTALPIEZAS,
                        CANTIDAD = @CANTIDAD
                        WHERE OCFOLIO = @OCFOLIO AND OCPID = @OCPID AND TipoAlmacen = @TipoAlmacen";

                        SqlCommand cmdPedido = new(queryPedido, con, trans);
                        cmdPedido.Parameters.AddWithValue("@OCCantidadSurtida", decimal.Parse(producto.CantidadRecibida));
                        cmdPedido.Parameters.AddWithValue("@OCIMPORTE", subtotal);
                        cmdPedido.Parameters.AddWithValue("@OCTOTALPIEZAS", decimal.Parse(producto.CantidadRecibida));
                        cmdPedido.Parameters.AddWithValue("@CANTIDAD", pzTFinal);
                        cmdPedido.Parameters.AddWithValue("@OCFOLIO", Folio);
                        cmdPedido.Parameters.AddWithValue("@OCPID", producto.IDProducto);
                        cmdPedido.Parameters.AddWithValue("@TipoAlmacen", Almacen);
                        await cmdPedido.ExecuteNonQueryAsync();

                        //AGREGA EL MOVIMIENTO INVENTARIO
                        string C = "";
                        if(producto.Subproductos == null || producto.Subproductos == "0")
                        {
                            C = producto.CantidadRecibida;
                        }
                        else
                        {
                            C = producto.Subproductos;
                        }
                        await MetodoKardexProducto(IDMovimiento, Convert.ToDecimal(C), Convert.ToInt32(producto.IDProducto), producto.Descripcion, "Entrada", "ENTRADA DE ORDEN DE COMPRA EN " + Sucursal, nombreEmpleado, idEmpleado, Sucursal, Fecha, Folio, trans, con, "ORDEN DE COMPRA");
                    }

                    //ACTUALIZA ORDEN COMPRA
                    string queryOrdenCompra = @"UPDATE ORDENCOMPRA SET OCSTATUS='Recibida',FolioDocumento=@FolioDocumento,
                    ObservacionesEntrada=@ObservacionesEntrada,OCFDE=GETDATE(),FechaDocumentoProveedor=@FechaDocumentoProveedor,
                    EmpleadoMovimiento=@EmpleadoMovimiento,AdmiStatus='PENDIENTE',OCIMPORTE=@OCIMPORTE,OCSUBTOTAL=@OCSUBTOTAL,OCIVA=@OCIVA 
                    WHERE OCFOLIO=@OCFOLIO";
                    SqlCommand comandoOC = new(queryOrdenCompra, con, trans);
                    comandoOC.Parameters.AddWithValue("@FolioDocumento", FolioDocumento);
                    comandoOC.Parameters.AddWithValue("@ObservacionesEntrada",string.IsNullOrWhiteSpace(Comentarios)? DBNull.Value: Comentarios); 
                    comandoOC.Parameters.AddWithValue("@FechaDocumentoProveedor", Fecha);
                    comandoOC.Parameters.AddWithValue("@EmpleadoMovimiento", nombreEmpleado);
                    comandoOC.Parameters.AddWithValue("@OCIMPORTE", importeTotal);
                    comandoOC.Parameters.AddWithValue("@OCSUBTOTAL", SubTotalFinal);
                    comandoOC.Parameters.AddWithValue("@OCIVA", ivaTotal);
                    comandoOC.Parameters.AddWithValue("@OCFOLIO", Folio);
                    await comandoOC.ExecuteNonQueryAsync();

                    string queryOCPedido = @"UPDATE OCPEDIDO SET OCSTATUS='Recibida',FechaEntrega=GETDATE() WHERE OCFOLIO = @OCFOLIO AND TipoAlmacen = @TipoAlmacen";
                    SqlCommand comandoOCPedido = new(queryOCPedido, con, trans);
                    comandoOCPedido.Parameters.AddWithValue("@OCFOLIO", Folio);
                    comandoOCPedido.Parameters.AddWithValue("@TipoAlmacen", Almacen);
                    await comandoOCPedido.ExecuteNonQueryAsync();

                    DateTime FechaCredito;

                    string queryCredito = @"UPDATE ORDENCOMPRA SET FechaVencimiento=@FechaVencimiento,DiasDeCredito=@DiasDeCredito WHERE OCFOLIO = @OCFOLIO";
                    SqlCommand comandoCredito = new(queryCredito, con, trans);
                    if (Tipo == "CRÉDITO")
                    {
                        FechaCredito = DateTime.Today.AddDays(Convert.ToInt32(DiasC));
                        comandoCredito.Parameters.AddWithValue("@FechaVencimiento", FechaCredito);
                        comandoCredito.Parameters.AddWithValue("@DiasDeCredito", DiasC);
                        comandoCredito.Parameters.AddWithValue("@OCFOLIO", Folio);
                    }
                    else
                    {
                        FechaCredito = DateTime.Today.AddDays(1);
                        comandoCredito.Parameters.AddWithValue("@FechaVencimiento", FechaCredito);
                        comandoCredito.Parameters.AddWithValue("@DiasDeCredito", "0");
                        comandoCredito.Parameters.AddWithValue("@OCFOLIO", Folio);
                    }
                    await comandoCredito.ExecuteNonQueryAsync();

                    trans.Commit();
                    return true;
                }
                trans.Rollback();
                return false;
            }
            catch
            {
                trans.Rollback();
                throw;
            }
        }

        public async Task<DatosOrdenCompraExtra> ObtenerDatosOrdenCompra(string folio)
        {
            using SqlConnection con = Conexion.Obtnerconexion();
            await con.OpenAsync();

            string query = @"SELECT FolioDocumento,OCSTATUS,OCFACTURARA,OCCONDICIONESP,DiasDeCredito FROM ORDENCOMPRA WHERE OCFOLIO = @Folio";

            using SqlCommand cmd = new(query, con);
            cmd.Parameters.AddWithValue("@Folio", folio);
            using SqlDataReader leer = await cmd.ExecuteReaderAsync();

            if (await leer.ReadAsync())
            {
                return new DatosOrdenCompraExtra
                {
                    FolioParcial = leer["FolioDocumento"]?.ToString(),
                    Estatus = leer["OCSTATUS"]?.ToString(),
                    NombreFactura = leer["OCFACTURARA"]?.ToString(),
                    TipoOrden = leer["OCCONDICIONESP"].ToString(),
                    TotalDiasCredito = leer["DiasDeCredito"].ToString()
                };
            }
            return null;
        }
        public async Task<OrdenesPendientes> OrdenesCompraPedido(string FolioOC)
        {
            OrdenesPendientes result = new();
            using SqlConnection c = Conexion.Obtnerconexion();
            await c.OpenAsync();

            string query1 = @"SELECT COUNT(*) AS Pendientes FROM OCPEDIDO WHERE OCStatus = 'Colocada' AND OCFOLIO = @OCFOLIO";

            using (SqlCommand cmd1 = new(query1, c))
            {
                cmd1.Parameters.AddWithValue("@OCFOLIO", FolioOC);
                object value = await cmd1.ExecuteScalarAsync();
                result.ConteoPendientes = Convert.ToInt32(value);
            }

            string query2 = @"SELECT Almacen1,Almacen2 FROM ORDENCOMPRA WHERE OCFOLIO = @OCFOLIO";

            using (SqlCommand cmd2 = new(query2, c))
            {
                cmd2.Parameters.AddWithValue("@OCFOLIO", FolioOC);
                using SqlDataReader reader = await cmd2.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    result.AlmacenExt = reader["Almacen1"]?.ToString();
                    result.AlmacenInt = reader["Almacen2"]?.ToString();
                }
            }
            return result;
        }
        public async Task ActualizarOrdenPendiente(string folio, int almacen)
        {
            using SqlConnection con = Conexion.Obtnerconexion();
            await con.OpenAsync();
            using SqlTransaction trans = con.BeginTransaction();

            try
            {
                string query1 = @"UPDATE ORDENCOMPRA SET OCSTATUS = 'Recibida Parcial' WHERE OCFOLIO = @OCFOLIO";
                using (SqlCommand comando1 = new(query1, con, trans))
                {
                    comando1.Parameters.AddWithValue("@OCFOLIO", folio);
                    await comando1.ExecuteNonQueryAsync();
                }

                string query2 = @"UPDATE OCPEDIDO SET OCStatus = 'Recibida Parcial' WHERE OCFOLIO = @OCFOLIO AND TipoAlmacen = @TipoAlmacen";

                using (SqlCommand comando2 = new(query2, con, trans))
                {
                    comando2.Parameters.AddWithValue("@OCFOLIO", folio);
                    comando2.Parameters.AddWithValue("@TipoAlmacen", almacen);
                    await comando2.ExecuteNonQueryAsync();
                }

                trans.Commit();
            }
            catch
            {
                trans.Rollback();
                throw;
            }
        }

        public async Task ActualizarOrdenTerminada(string folio)
        {
            using SqlConnection c = Conexion.Obtnerconexion();
            await c.OpenAsync();
            using SqlTransaction trans = c.BeginTransaction();

            try
            {
                decimal sub = 0;
                decimal total = 0;
                decimal iva = 0;

                string q1 = @"SELECT ISNULL(SUM(OCIMPORTE),0) FROM OCPEDIDO WHERE OCFOLIO = @OCFOLIO";

                using (SqlCommand cmd1 = new(q1, c, trans))
                {
                    cmd1.Parameters.AddWithValue("@OCFOLIO", folio);
                    object result = await cmd1.ExecuteScalarAsync();
                    sub = Convert.ToDecimal(result);
                }

                total = sub * 1.16m;
                iva = sub * 0.16m;

                string q2 = @"UPDATE ORDENCOMPRA SET OCIMPORTE = @Total,OCSUBTOTAL = @Sub,OCIVA = @OCIVA WHERE OCFOLIO = @OCFOLIO";

                using (SqlCommand cmd2 = new(q2, c, trans))
                {
                    cmd2.Parameters.AddWithValue("@Total", total);
                    cmd2.Parameters.AddWithValue("@Sub", sub);
                    cmd2.Parameters.AddWithValue("@OCIVA", iva);
                    cmd2.Parameters.AddWithValue("@OCFOLIO", folio);

                    await cmd2.ExecuteNonQueryAsync();
                }

                string q3 = @"UPDATE OCPEDIDO SET OCStatus = 'Recibida' WHERE OCFOLIO = @OCFOLIO";

                using (SqlCommand cmd3 = new(q3, c, trans))
                {
                    cmd3.Parameters.AddWithValue("@OCFOLIO", folio);
                    await cmd3.ExecuteNonQueryAsync();
                }

                trans.Commit();
            }
            catch
            {
                trans.Rollback();
                throw;
            }
        }

        public async Task MovimientoOrdenCompra(string FolioOC, int Almacen, string Sucursal) 
        {
            int IDEmpleado = SesionUsuario.IDUsuario;
            int IDSucursal = SesionUsuario.IDSucursal;
            using(SqlConnection con = Conexion.Obtnerconexion())
            {
                await con.OpenAsync();
                SqlCommand comando = new SqlCommand("INSERT INTO MovimientoOrdenDeCompra(NombreMovimiento,TipoMovimiento,IDEmpleado,IDSucursalMovimiento,SucursalMovimiento,FolioReferencia,FechaMovimiento) VALUES(@NombreMovimiento,@TipoMovimiento,@IDEmpleado,@IDSucursalMovimiento,@SucursalMovimiento,@FolioReferencia,GETDATE())", con);
                if(Almacen == 1)
                {
                    comando.Parameters.AddWithValue("@NombreMovimiento", "ENTRADA DE PRODUCTOS DEL FOLIO " + FolioOC + " EN ALMACEN EXTERNO");
                }
                else
                {
                    comando.Parameters.AddWithValue("@NombreMovimiento", "ENTRADA DE PRODUCTOS DEL FOLIO " + FolioOC + " EN ALMACEN INTERNO");
                }
                comando.Parameters.AddWithValue("@TipoMovimiento", "ENTRADA");
                comando.Parameters.AddWithValue("@IDEmpleado", IDEmpleado);
                comando.Parameters.AddWithValue("@IDSucursalMovimiento", IDSucursal);
                comando.Parameters.AddWithValue("@SucursalMovimiento", Sucursal);
                comando.Parameters.AddWithValue("@FolioReferencia", FolioOC);
                await comando.ExecuteNonQueryAsync();
            }
        }

        public static async Task<int> CargarFolioKardexAsync(SqlConnection conn, SqlTransaction trans)
        {
            using SqlCommand cmd = new SqlCommand("SELECT ISNULL(MAX(IDMovimiento) + 1, 1000001) FROM MovimientoInventario", conn, trans);
            object result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task MetodoKardexProducto(int IDMovimiento, decimal Cantidad, int PID, string PDESCRIPCION, string TipoMovimiento, string NombreMovimiento, string UsuarioMovimiento, int IDEmpleado, string SucursalInventario, DateTime FechaMovimiento, int FolioReferencia, SqlTransaction objetoTransaccion, SqlConnection con, string Movimiento)
        {
            DateTime fechaactual = Convert.ToDateTime(Conexion.fechaServidor(1));
            string query = @"INSERT INTO MovimientoInventario(IDMovimiento,Cantidad,PID,PDESCRIPCION,TipoMovimiento,NombreMovimiento,
            UsuarioMovimiento,IDEmpleado,SucursalMovimiento,FechaMovimiento,FolioReferencia,Movimiento,Existencia,INVENTARIO,
            FechaMovimientoFIJA,EXISTENCIAGLOBAL)
            VALUES(@IDMovimiento,@Cantidad,@PID,@PDESCRIPCION,@TipoMovimiento,@NombreMovimiento,@UsuarioMovimiento,@IDEmpleado,
            @SucursalMovimiento,@FechaMovimiento,@FolioReferencia,@Movimiento,(SELECT TOP 1 Existencia" + SucursalInventario + @" FROM PRODUCTOS WHERE PID = @PID),
            @INVENTARIO,@FechaMovimientoFIJA,@EXISTENCIAGLOBAL)";

            using SqlCommand comando = new(query, con, objetoTransaccion);
            comando.Parameters.AddWithValue("@IDMovimiento", IDMovimiento);
            comando.Parameters.AddWithValue("@Cantidad", Cantidad);
            comando.Parameters.AddWithValue("@PID", PID);
            comando.Parameters.AddWithValue("@PDESCRIPCION", PDESCRIPCION);
            comando.Parameters.AddWithValue("@TipoMovimiento", TipoMovimiento);
            comando.Parameters.AddWithValue("@NombreMovimiento", NombreMovimiento);
            comando.Parameters.AddWithValue("@UsuarioMovimiento", UsuarioMovimiento);
            comando.Parameters.AddWithValue("@IDEmpleado", IDEmpleado);
            comando.Parameters.AddWithValue("@SucursalMovimiento", SucursalInventario);
            comando.Parameters.AddWithValue("@FechaMovimiento", fechaactual);
            comando.Parameters.AddWithValue("@FolioReferencia", FolioReferencia);
            comando.Parameters.AddWithValue("@Movimiento", Movimiento);
            comando.Parameters.AddWithValue("@INVENTARIO", 1);
            comando.Parameters.AddWithValue("@FechaMovimientoFIJA", fechaactual);
            comando.Parameters.AddWithValue("@EXISTENCIAGLOBAL", await ExistenciaGlobal(PID, objetoTransaccion, con));
            await comando.ExecuteNonQueryAsync();
        }

        public async Task<decimal> ExistenciaGlobal(int IDP, SqlTransaction objetoTransaccion, SqlConnection con)
        {
            decimal existenciaGlobal = 0;
            List<string> sucursales = new();

            using (SqlCommand cmd = new SqlCommand("SELECT NOMBRE FROM SUCURSALES", con, objetoTransaccion))
            {
                using SqlDataReader reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    sucursales.Add(reader["NOMBRE"].ToString());
                }
            }

            string existencia = "(";

            for (int i = 0; i < sucursales.Count; i++)
            {
                if (i > 0) existencia += " + ";
                existencia += $"ISNULL(Existencia{sucursales[i]},0)";
            }

            existencia += ")";

            string sql = $"SELECT {existencia} FROM PRODUCTOS WHERE PID = @PID";

            using (SqlCommand cmd = new SqlCommand(sql, con, objetoTransaccion))
            {
                cmd.Parameters.AddWithValue("@PID", IDP);

                object resultado = await cmd.ExecuteScalarAsync();

                if (resultado != DBNull.Value && resultado != null) existenciaGlobal = Convert.ToDecimal(resultado);
            }
            return existenciaGlobal;
        }

        private async Task COMPROBARSUB(SqlConnection con,SqlTransaction trans,string desc,string idp,string peso,string existencia,string sucursal)
        {
            string query = @"SELECT TOP 1 SUBPRODUCTOID FROM subproductos WHERE pdescripcion = @Desc AND ProductoPadreID = @IDP";

            SqlCommand cmd = new(query, con, trans);
            cmd.Parameters.AddWithValue("@Desc", desc);
            cmd.Parameters.AddWithValue("@IDP", idp);

            object result = await cmd.ExecuteScalarAsync();

            //GENERAR ID
            SqlCommand cmdId = new SqlCommand(@"SELECT TOP 1 ISNULL(MAX(SUBPRODUCTOID)+1,1000001) FROM SUBPRODUCTOS WITH (UPDLOCK)", con, trans);

            string subId = (await cmdId.ExecuteScalarAsync()).ToString();
            string fullId = "1" + subId;

            if (result == null)
            {
                string insert = $@"INSERT INTO Subproductos(SubproductoID, ProductoPadreID, PDESCRIPCION, PUDM, PFAMILIA, KGPESO, EXISTENCIA{sucursal}, PSUBFAMILIA)
                VALUES(@SubID, @IDP, @Desc, 'PIEZA', 'PLACA', @Peso, @Existencia, 'PLACA POR KILO')";
                SqlCommand insertCmd = new(insert, con, trans);
                insertCmd.Parameters.AddWithValue("@SubID", fullId);
                insertCmd.Parameters.AddWithValue("@IDP", idp);
                insertCmd.Parameters.AddWithValue("@Desc", desc);
                insertCmd.Parameters.AddWithValue("@Peso", peso);
                insertCmd.Parameters.AddWithValue("@Existencia", existencia);

                await insertCmd.ExecuteNonQueryAsync();

                // await ExistenciaSUB(...)
            }
            else
            {
                string idSub = result.ToString();

                string update = $@"UPDATE Subproductos SET EXISTENCIA{sucursal} = EXISTENCIA{sucursal} + @Existencia WHERE SUBPRODUCTOID = @ID";

                SqlCommand updateCmd = new(update, con, trans);
                updateCmd.Parameters.AddWithValue("@Existencia", existencia);
                updateCmd.Parameters.AddWithValue("@ID", idSub);

                await updateCmd.ExecuteNonQueryAsync();
            }
        }

        //public async Task<List<BusquedaTransferencias>> ObtenerTransferenciasAsync(string sucursal, int tipoAlmacen)
        //{
        //    List<BusquedaTransferencias> transferencias = new();
        //    using (SqlConnection con = Conexion.Obtnerconexion())
        //    {
        //        await con.OpenAsync();

        //        string query = @" SELECT DISTINCT TransfID,SucursalOrigen,TransFecha,TransfRutStatus 
        //        FROM TRANSFERENCIAS 
        //        WHERE SucursalDestino = @Sucursal AND TransfRutStatus IN ('R','T') 
        //        AND TransFolioReferencia IS NULL AND Almacen=@TipoAlmacen ORDER BY TransfID DESC";

        //        using (SqlCommand comando = new SqlCommand(query, con))
        //        {
        //            comando.Parameters.AddWithValue("@Sucursal", sucursal);
        //            comando.Parameters.AddWithValue("@TipoAlmacen", tipoAlmacen);
        //            using (SqlDataReader leer = await comando.ExecuteReaderAsync())
        //            {
        //                while (await leer.ReadAsync())
        //                {
        //                    transferencias.Add(new BusquedaTransferencias
        //                    {
        //                        Folio = leer["TransfID"].ToString(),
        //                        Sucursal = leer["SucursalOrigen"].ToString(),
        //                        Fecha = Convert.ToDateTime(leer["TransFecha"]).ToString("dd/MM/yyyy"),
        //                        Estatus = leer["TransfRutStatus"].ToString()
        //                    });
        //                }
        //            }
        //        }
        //    }
        //    return transferencias;
        //}

        public async Task<List<BusquedaTransferencias>> ObtenerTransferenciasAsync(string sucursal, int tipoAlmacen)
        {
            try
            {
                var response = await _http.GetAsync($"api/TablaFolios/transferencias?sucursal={sucursal}&tipoAlmacen={tipoAlmacen}");

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();

                    var opciones = new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    };

                    return JsonSerializer.Deserialize<List<BusquedaTransferencias>>(content, opciones) ?? new List<BusquedaTransferencias>();
                }
                return new List<BusquedaTransferencias>();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al obtener transferencias: {ex.Message}");
                return new List<BusquedaTransferencias>();
            }
        }
        public async Task<List<BusquedaDatosTansferencia>> DatosTansferencias(int folio, string suc, int tipoAlmacen)
        {
            try
            {
                List<BusquedaDatosTansferencia> tranDatos = new();
                using SqlConnection con = Conexion.Obtnerconexion();
                await con.OpenAsync();
                string query = @"SELECT TransfIDProducto,TranfsDescripcion,CantidadATransferir,Almacen,TRANSSUB
                FROM TRANSFERENCIAS WHERE TransfID = @TransfID AND SucursalOrigen = @Sucursal AND TransfTipo = 'TS' AND Almacen = @Almacen";

                using SqlCommand comando = new(query, con);
                comando.Parameters.AddWithValue("@TransfID", folio);
                comando.Parameters.AddWithValue("@Sucursal", suc);
                comando.Parameters.AddWithValue("@Almacen", tipoAlmacen);
                using SqlDataReader leer = await comando.ExecuteReaderAsync();

                while (await leer.ReadAsync())
                {
                    tranDatos.Add(new BusquedaDatosTansferencia
                    {
                        ID = leer["TransfIDProducto"]?.ToString(),
                        ProductoDescripcion = leer["TranfsDescripcion"]?.ToString(),
                        CantidadTransferida = leer["CantidadATransferir"]?.ToString(),
                        CantidadTotal = leer["CantidadATransferir"]?.ToString(),
                        TSUB = leer.IsDBNull(leer.GetOrdinal("TRANSSUB"))? null : leer["TRANSSUB"].ToString(),
                        Almacen = leer["Almacen"].ToString()
                    });
                }
                return tranDatos;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error: {ex.Message}");

                return new List<BusquedaDatosTansferencia>();
            }
        }

        public async Task TransferenciaEntregado(string Folio, string FolioTransferencia, string Estatus, string Sucursal,string SucursalOrigen, int TipoAlmacen, List<BusquedaDatosTansferencia> ProductosTransferencias) 
        {
            int IDEMPLEADO = SesionUsuario.IDUsuario;
            string Nombre = SesionUsuario.Usuario;
            using SqlConnection con = Conexion.Obtnerconexion();
            await con.OpenAsync();
            SqlTransaction trans = con.BeginTransaction();

            try
            {
                SqlCommand comando = new SqlCommand(@"INSERT INTO TRANSFERENCIAS (TransfID,TransfTipo,TransfIDUsuario,TransfNombreUsuario,TransfRenglon,TransfIDProducto,
                TranfsDescripcion,TranfsPosibilidadDeTransferencias,TranfNecesidad,SucursalDestino,SucursalOrigen,TransFecha,TransfSucursal,
                CantidadATransferir,CantidadTransferida,TransfRutStatus,TransfRutComentario,TransFolioReferencia,Almacen) 
                VALUES(@TransfID,@TransfTipo,@TransfIDUsuario,@TransfNombreUsuario,@TransfRenglon,@TransfIDProducto,@TranfsDescripcion,
                @TranfsPosibilidadDeTransferencias,@TranfNecesidad,@SucursalDestino,@SucursalOrigen,@TransFecha,@TransfSucursal,
                @CantidadATransferir,@CantidadTransferida,@TransfRutStatus,@TransfRutComentario,@TransFolioReferencia,@Almacen)", con, trans);

                bool D = false;
                int IDMovimiento = await CargarFolioKardexAsync(con, trans);

                foreach (var item in ProductosTransferencias)
                {
                    if (!string.IsNullOrEmpty(item.ProductoDescripcion) && item.ProductoDescripcion.Contains("DAÑADO"))
                    {
                        D = true;
                        break;
                    }
                }
                SqlCommand IncidenciasTransferencias = new SqlCommand("INSERT INTO AnomaliasTransferencias VALUES(@CantidadATransferir," +
                "@CantidadTransferida,@Observaciones,@SucursalOrigen,@SucursalDestino,@TranfsDescripcion,@Estatus,@TransFolioReferencia)", con, trans);

                string querymovtransferencia = @"SELECT ISNULL(MAX(TransfID),0) + 1 FROM Transferencias WHERE TransfTipo = 'TE' AND SucursalDestino = @SucursalDestino";
                SqlCommand cmdId = new SqlCommand(querymovtransferencia, con, trans);
                cmdId.Parameters.AddWithValue("@SucursalDestino", Sucursal);
                int transfID = Convert.ToInt32(await cmdId.ExecuteScalarAsync());
                int contador = 0;

                SqlCommand actualizacionTE = new SqlCommand("UPDATE TRANSFERENCIAS SET TransFolioReferencia=@TransFolioReferencia,TransfRutStatus = 'e' WHERE TransfTipo='TS' AND TransfID=@TransfID AND SucursalOrigen=@SucursalOrigen AND SucursalDestino=@SucursalDestino AND ALMACEN=@ALMACEN", con, trans);
                actualizacionTE.Parameters.AddWithValue("@TransFolioReferencia", "TE" + Sucursal.Substring(0, 3) + "=" + Folio);
                actualizacionTE.Parameters.AddWithValue("@TransfID", Folio);
                actualizacionTE.Parameters.AddWithValue("@SucursalOrigen", SucursalOrigen);
                actualizacionTE.Parameters.AddWithValue("@SucursalDestino", Sucursal);
                actualizacionTE.Parameters.AddWithValue("@ALMACEN", TipoAlmacen);
                await actualizacionTE.ExecuteNonQueryAsync();

                foreach (var item in ProductosTransferencias)
                {
                    int Placa = 0;
                    SqlCommand comandoplaca = new SqlCommand("SELECT * FROM ORDENCORTE WHERE TRANSFERENCIA = @TRANSFERENCIA", con, trans);
                    comandoplaca.Parameters.AddWithValue("@TRANSFERENCIA", FolioTransferencia);
                    SqlDataReader leer = comandoplaca.ExecuteReader();
                    while (leer.Read() == true)
                    {
                        if (leer["ESTATUSCORTE"].ToString() != "PENDIENTE")
                        {
                            Placa++;
                        }
                    }
                    leer.Close();
                    if (Placa > 0)
                    {
                        SqlCommand ordenCorte = new SqlCommand("UPDATE ORDENCORTE SET ESTATUSENTREGA='PENDIENTE' WHERE TRANSFERENCIA=@TRANSFERENCIA", con, trans);
                        ordenCorte.Parameters.AddWithValue("@TRANSFERENCIA", FolioTransferencia);
                        await ordenCorte.ExecuteNonQueryAsync();

                        if (Convert.ToInt32(item.CantidadTotal) > 0)
                        {
                            contador++;
                            comando.Parameters.Clear();
                            comando.Parameters.AddWithValue("@TransfID", transfID);
                            comando.Parameters.AddWithValue("@TransfTipo", "TE");
                            comando.Parameters.AddWithValue("@TransfRenglon", contador);
                            comando.Parameters.AddWithValue("@TransfIDProducto", item.ID);
                            comando.Parameters.AddWithValue("@TranfsDescripcion", item.ProductoDescripcion);
                            comando.Parameters.AddWithValue("@TranfsPosibilidadDeTransferencias", 0);
                            comando.Parameters.AddWithValue("@TranfNecesidad", 0);
                            comando.Parameters.AddWithValue("@SucursalDestino", Sucursal);
                            comando.Parameters.AddWithValue("@SucursalOrigen", SucursalOrigen);
                            comando.Parameters.AddWithValue("@TransFecha", DateTime.Now);
                            comando.Parameters.AddWithValue("@TransfSucursal", Sucursal);
                            comando.Parameters.AddWithValue("@CantidadATransferir", item.CantidadTransferida);
                            comando.Parameters.AddWithValue("@CantidadTransferida", item.CantidadTotal);
                            comando.Parameters.AddWithValue("@TransfRutStatus", "e");
                            comando.Parameters.AddWithValue("@TransfRutComentario", "Sin comentarios");
                            comando.Parameters.AddWithValue("@TransfIDUsuario", IDEMPLEADO);
                            comando.Parameters.AddWithValue("@TransfNombreUsuario", Nombre);
                            comando.Parameters.AddWithValue("@TransFolioReferencia", FolioTransferencia);
                            comando.Parameters.AddWithValue("@Almacen", item.Almacen);
                            await comando.ExecuteNonQueryAsync();
                        }
                    }
                    else
                    {
                        bool Familia = false;
                        string SUBPESO = "";
                        string PIDPADRE = "";
                        SqlCommand transferir;
                        if (item.TSUB != null)
                        {
                            if (item.TSUB.ToString() == "1")
                            {
                                transferir = new SqlCommand($"UPDATE SUBPRODUCTOS SET Existencia{Sucursal} = Existencia{Sucursal} + @CantidadTransferida WHERE SUBPRODUCTOID = @PID", con, trans);
                                string F = "";
                                string consultaSub = @"SELECT PFAMILIA,KGPESO,PRODUCTOPADREID FROM SUBPRODUCTOS WHERE SUBPRODUCTOID = @PID";
                                SqlCommand comandoF = new SqlCommand(consultaSub, con, trans);
                                comandoF.Parameters.AddWithValue("@PID", item.ID);

                                using (SqlDataReader leerF = await comandoF.ExecuteReaderAsync())
                                {
                                    if (await leerF.ReadAsync())
                                    {
                                        if (!Convert.IsDBNull(leerF["PFAMILIA"]))
                                        {
                                            F = leerF["PFAMILIA"].ToString();
                                            SUBPESO = leerF["KGPESO"].ToString();
                                            PIDPADRE = leerF["PRODUCTOPADREID"].ToString();
                                        }
                                    }
                                    leerF.Close();
                                    comandoF.Dispose();
                                    if (F == "PLACA")
                                    {
                                        Familia = true;
                                    }
                                    else
                                    {
                                        Familia = false;
                                    }
                                }
                            }
                            else
                            {
                                if (D == false)
                                {
                                    transferir = new SqlCommand($"UPDATE Productos SET Existencia{Sucursal} = Existencia{Sucursal} + @CantidadTransferida WHERE PID = @PID", con, trans);
                                }
                                else
                                {
                                    transferir = new SqlCommand($"UPDATE ProductosDAÑADOS SET Existencia{Sucursal} = Existencia{Sucursal} + @CantidadTransferida WHERE PIDDAÑADO = @PID", con, trans);
                                }
                            }
                        }
                        else
                        {
                            if (D == false)
                            {
                                transferir = new SqlCommand($"UPDATE Productos SET Existencia{Sucursal} = Existencia{Sucursal} + @CantidadTransferida WHERE PID = @PID", con, trans);
                            }
                            else
                            {
                                transferir = new SqlCommand($"UPDATE ProductosDAÑADOS SET Existencia{Sucursal} = Existencia{Sucursal} + @CantidadTransferida WHERE PIDDAÑADO = @PID", con, trans);
                            }
                        }
                        transferir.Transaction = trans;

                        SqlCommand ExistenciaVariable = new SqlCommand("SELECT TOP 1 Existencia" + Sucursal + " FROM PRODUCTOS WHERE PID=@PID", con, trans);
                        ExistenciaVariable.Parameters.AddWithValue("@PID", item.ID);
                        var result = ExistenciaVariable.ExecuteScalar();

                        decimal VariableExistencia = (result == null || result == DBNull.Value) ? 0 : Convert.ToDecimal(result);
                        if (Convert.ToDecimal(item.CantidadTotal) < Convert.ToDecimal(item.CantidadTransferida))
                        {
                            IncidenciasTransferencias.Parameters.Clear();
                            IncidenciasTransferencias.Parameters.AddWithValue("@CantidadATransferir", Convert.ToDecimal(item.CantidadTransferida));
                            IncidenciasTransferencias.Parameters.AddWithValue("@CantidadTransferida", Convert.ToDecimal(item.CantidadTotal));
                            IncidenciasTransferencias.Parameters.AddWithValue("@Observaciones", "");
                            IncidenciasTransferencias.Parameters.AddWithValue("@SucursalOrigen", SucursalOrigen);
                            IncidenciasTransferencias.Parameters.AddWithValue("@SucursalDestino", Sucursal);
                            IncidenciasTransferencias.Parameters.AddWithValue("@TranfsDescripcion", Convert.ToString(item.ProductoDescripcion));
                            IncidenciasTransferencias.Parameters.AddWithValue("@Estatus", "Pendiente");
                            IncidenciasTransferencias.Parameters.AddWithValue("TransFolioReferencia", FolioTransferencia);
                            await IncidenciasTransferencias.ExecuteNonQueryAsync();
                        }

                        if (Convert.ToDecimal(item.CantidadTotal) > 0)
                        {
                            contador++;
                            comando.Parameters.Clear();
                            comando.Parameters.AddWithValue("@TransfID", Convert.ToInt32(transfID));
                            comando.Parameters.AddWithValue("@TransfTipo", "TE");
                            comando.Parameters.AddWithValue("@TransfRenglon", contador);
                            comando.Parameters.AddWithValue("@TransfIDProducto", Convert.ToInt32(item.ID));
                            comando.Parameters.AddWithValue("@TranfsDescripcion", Convert.ToString(item.ProductoDescripcion));
                            comando.Parameters.AddWithValue("@TranfsPosibilidadDeTransferencias", 0);
                            comando.Parameters.AddWithValue("@TranfNecesidad", 0);
                            comando.Parameters.AddWithValue("@SucursalDestino", Sucursal);
                            comando.Parameters.AddWithValue("@SucursalOrigen", SucursalOrigen);
                            comando.Parameters.AddWithValue("@TransFecha", DateTime.Now);
                            comando.Parameters.AddWithValue("@TransfSucursal", Sucursal);
                            comando.Parameters.AddWithValue("@CantidadATransferir", Convert.ToDecimal(item.CantidadTransferida));
                            comando.Parameters.AddWithValue("@CantidadTransferida", Convert.ToDecimal(item.CantidadTotal));
                            comando.Parameters.AddWithValue("@TransfRutStatus", "e");
                            comando.Parameters.AddWithValue("@TransfRutComentario", "Sin comentarios");
                            comando.Parameters.AddWithValue("@TransfIDUsuario", IDEMPLEADO);
                            comando.Parameters.AddWithValue("@TransfNombreUsuario", Nombre);
                            comando.Parameters.AddWithValue("@TransFolioReferencia", FolioTransferencia);
                            comando.Parameters.AddWithValue("@Almacen", item.Almacen);
                            await comando.ExecuteNonQueryAsync();

                            transferir.Parameters.Clear();
                            transferir.Parameters.AddWithValue("@CantidadTransferida", Convert.ToDecimal(item.CantidadTotal));
                            transferir.Parameters.AddWithValue("@PID", Convert.ToInt32(item.ID));

                            transferir.ExecuteNonQuery();
                            if (Familia == true)
                            {
                                SqlCommand transferirSUB;
                                if (D == false)
                                {
                                    transferirSUB = new SqlCommand("UPDATE Productos SET Existencia" + Sucursal + " = Existencia" + Sucursal + " + @CantidadTransferida Where PID = @PID ", con);

                                }
                                else
                                {
                                    transferirSUB = new SqlCommand("UPDATE ProductosDAÑADOS SET Existencia" + Sucursal + " = Existencia" + Sucursal + " + @CantidadTransferida Where PIDDAÑADO = @PID ", con);
                                }
                                transferirSUB.Transaction = trans;
                                transferirSUB.Parameters.Clear();
                                transferirSUB.Parameters.AddWithValue("@CantidadTransferida", Convert.ToDecimal(SUBPESO) * Convert.ToDecimal(item.CantidadTotal));
                                transferirSUB.Parameters.AddWithValue("@PID", Convert.ToInt32(PIDPADRE));
                                await transferirSUB.ExecuteNonQueryAsync();

                            }
                            string query = "INSERT INTO MovimientoInventario (IDMovimiento,Cantidad,PID,PDESCRIPCION,TipoMovimiento," + "NombreMovimiento,UsuarioMovimiento,IDEmpleado,SucursalMovimiento,FechaMovimiento,FolioReferencia,Movimiento,Existencia,INVENTARIO,FECHAMOVIMIENTOFIJA,EXISTENCIAGLOBAL)" +
                            " VALUES(@IDMovimiento,@Cantidad, @PID,@PDESCRIPCION, @TipoMovimiento,@NombreMovimiento,@UsuarioMovimiento, @IDEmpleado, @SucursalMovimiento," +
                            " @FechaMovimiento, @FolioReferencia,@Movimiento,@Valor,@INVENTARIO,@FECHAMOVIMIENTOFIJA,@EXISTENCIAGLOBAL)";
                            SqlCommand comandoInventario = new SqlCommand(query, con, trans);
                            comandoInventario.Parameters.AddWithValue("@IDMovimiento", IDMovimiento);
                            comandoInventario.Parameters.AddWithValue("@Cantidad", Convert.ToDecimal(item.CantidadTotal));
                            comandoInventario.Parameters.AddWithValue("@PID", Convert.ToInt32(item.ID));
                            comandoInventario.Parameters.AddWithValue("@PDESCRIPCION", Convert.ToString(item.ProductoDescripcion));
                            comandoInventario.Parameters.AddWithValue("@TipoMovimiento", "Entrada");
                            comandoInventario.Parameters.AddWithValue("@NombreMovimiento", "ENTRADA POR TRANSFERENCIA NORMAL");
                            comandoInventario.Parameters.AddWithValue("@UsuarioMovimiento", Nombre);
                            comandoInventario.Parameters.AddWithValue("@IDEmpleado", IDEMPLEADO);
                            comandoInventario.Parameters.AddWithValue("@SucursalMovimiento", Sucursal);
                            comandoInventario.Parameters.AddWithValue("@FechaMovimiento", DateTime.Now);
                            comandoInventario.Parameters.AddWithValue("@FolioReferencia", Convert.ToInt32(transfID));
                            comandoInventario.Parameters.AddWithValue("@Movimiento", "ENTRADA POR TRANSFERENCIA NORMAL");
                            comandoInventario.Parameters.AddWithValue("@Valor", VariableExistencia + Convert.ToDecimal(item.CantidadTotal));
                            comandoInventario.Parameters.AddWithValue("@FechaMovimientoFIJA", DateTime.Now);
                            comandoInventario.Parameters.AddWithValue("@EXISTENCIAGLOBAL", await ExistenciaGlobal(Convert.ToInt32(item.ID), trans, con));
                            if (D == false)
                            {
                                comandoInventario.Parameters.AddWithValue("@INVENTARIO", 1);
                            }
                            else
                            {
                                comandoInventario.Parameters.AddWithValue("@INVENTARIO", 0);
                            }
                            await comandoInventario.ExecuteNonQueryAsync();
                        }
                    }
                }
                trans.Commit();
            }
            catch (Exception ex)
            {
                await trans.RollbackAsync();
                throw new Exception( "Error al ingresar los productos. La transferencia fue cancelada y los cambios fueron revertidos.",ex);
            }
        }

        public async Task<DatosTicketMaterial> ObtenerDatosTicketMaterial(string folio, int almacen)
        {
            var response = await _http.GetAsync($"api/DatosTicketMaterial/TicketTransferencia?nombre={folio}&almacen={almacen}");

            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();

            return JsonSerializer.Deserialize<DatosTicketMaterial>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
        }

        //public async Task<DatosTicketMaterial> ObtenerDatosTicketMaterial(string folio, int almacen)
        //{
        //    try
        //    {
        //        using SqlConnection con = Conexion.Obtnerconexion();
        //        await con.OpenAsync();

        //        string query = @"SELECT TOP (1)
        //            'FOLIO: ' + T.TransfTipo + SUBSTRING(T.SucursalOrigen,1,3) + '=' + CAST(T.TransfID AS VARCHAR(5)) AS FOLIO,
        //            T.TransfID,
        //            T.SucursalOrigen,
        //            T.SucursalDestino,
        //            FORMAT(
        //            (
        //                SELECT SUM(T2.CantidadATransferir * P2.KGPESO)
        //                FROM TRANSFERENCIAS T2
        //                INNER JOIN PRODUCTOS P2
        //                    ON T2.TransfIDProducto = P2.PID
        //                WHERE T2.TransfTipo + SUBSTRING(T2.SucursalOrigen,1,3) + '=' + CAST(T2.TransfID AS VARCHAR(5)) = @NOMBRE
        //                AND T2.Almacen = @Almacen
        //            ),'N2') AS TotalKilos,

        //            T.TransFecha,
        //            T.TransfNombreUsuario,

        //            CAST(
        //            (
        //                SELECT SUM(CantidadATransferir)
        //                FROM TRANSFERENCIAS T2
        //                WHERE T2.TransfTipo + SUBSTRING(T2.SucursalOrigen,1,3) + '=' + CAST(T2.TransfID AS VARCHAR(5)) = @NOMBRE
        //                AND T2.Almacen = T.Almacen
        //            ) AS VARCHAR(MAX)) + ' Piezas' AS TotalDePiezas,

        //            T.TransfRutComentario,
        //            E.Logo,
        //            T.Almacen

        //        FROM TRANSFERENCIAS T
        //        INNER JOIN SUCURSALES S
        //            ON T.SucursalOrigen = S.NOMBRE
        //        INNER JOIN Empresa E
        //            ON E.EmpresaID = S.EmpresaID

        //        WHERE T.TransfTipo + SUBSTRING(T.SucursalOrigen,1,3) + '=' + CAST(T.TransfID AS VARCHAR(5)) = @NOMBRE
        //        AND T.Almacen = @Almacen";

        //        using SqlCommand comando = new(query, con);
        //        comando.Parameters.AddWithValue("@NOMBRE", folio);
        //        comando.Parameters.AddWithValue("@Almacen", almacen);

        //        using SqlDataReader leer = await comando.ExecuteReaderAsync();

        //        if (await leer.ReadAsync())
        //        {
        //            return new DatosTicketMaterial
        //            {
        //                Folio = leer["FOLIO"].ToString(),
        //                ID = Convert.ToInt32(leer["TransfID"]),
        //                SucursalOrigen = leer["SucursalOrigen"].ToString(),
        //                SucursalDestino = leer["SucursalDestino"].ToString(),
        //                TotalKilos = leer["TotalKilos"].ToString(),
        //                TransFecha = Convert.ToDateTime(leer["TransFecha"]),
        //                TransfNombreUsuario = leer["TransfNombreUsuario"].ToString(),
        //                TotalDePiezas = leer["TotalDePiezas"].ToString(),
        //                TransfRutComentario = leer["TransfRutComentario"].ToString(),
        //                Logo = leer["Logo"] == DBNull.Value ? null : (byte[])leer["Logo"],
        //                Almacen = Convert.ToInt32(leer["Almacen"])
        //            };
        //        }

        //        return null;
        //    }
        //    catch (Exception ex)
        //    {
        //        Debug.WriteLine($"Error: {ex.Message}");
        //        return null;
        //    }
        //}

        //public async Task<DatosProductos> ObtenerDatosProductos(string Transferencia,int Almacen,string Tipoticket) 
        //{
        //    try 
        //    {
        //        using SqlConnection con = Conexion.Obtnerconexion();
        //        string Query = @"SELECT CantidadTransferida, TranfsDescripcionFROM TRANSFERENCIAS WHERE TransFolioReferencia = @NOMBRE AND Almacen = @Almacen";
        //        using SqlCommand comando = new SqlCommand(Query, con);


        //    }
        //    catch
        //    {

        //    }
        //}
    }
}
