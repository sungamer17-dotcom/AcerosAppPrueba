using AcerosApp.Models;
using AcerosApp.Models.Ventas;
using AcerosApp.Views;
//using AuthenticationServices;
using CommunityToolkit.Maui.Views;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace AcerosApp.ViewModels
{
    public class CarritoViewModel : INotifyPropertyChanged
    {
        private readonly ApiServices _api = new ApiServices();

        // --- PROPIEDADES PARA EL XAML ---
        private string _nombreCliente;
        public string NombreCliente
        {
            get => _nombreCliente;
            set { _nombreCliente = value; OnPropertyChanged(); }
        }

        private string _tipoPago;
        public string TipoPago
        {
            get => _tipoPago;
            set { _tipoPago = value; OnPropertyChanged(); }
        }

        private string _formaEntrega;
        public string FormaEntrega
        {
            get => _formaEntrega;
            set { _formaEntrega = value; OnPropertyChanged(); }
        }
        private string _inventario;
        public string Inventario
        {
            get => _inventario;
            set { _inventario = value; OnPropertyChanged(); }
        }

        private DateTime _fechaEnvio;
        public DateTime FechaEnvio
        {
            get => _fechaEnvio;
            set { _fechaEnvio = value; OnPropertyChanged(); }
        }

        private decimal _totalCarrito;
        public decimal TotalCarrito
        {
            get => _totalCarrito;
            set { _totalCarrito = value; OnPropertyChanged(); }
        }

        private bool _existeProductos;
        public bool ExisteProductos
        {
            get => _existeProductos;
            set { _existeProductos = value; OnPropertyChanged(); }
        }

        private bool _noExisteProductos;
        public bool NoExisteProductos
        {
            get => _noExisteProductos;
            set { _noExisteProductos = value; OnPropertyChanged(); }
        }

        private string _nombreSucursal;
        public string NombreSucursal
        {
            get => _nombreSucursal;
            set { _nombreSucursal = value; OnPropertyChanged(); }
        }

        private bool _mostrarBotonVaciar;
        public bool MostrarBotonVaciar
        {
            get => _mostrarBotonVaciar;
            set { _mostrarBotonVaciar = value; OnPropertyChanged(); }
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                _isBusy = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsNotBusy));
            }
        }

        public bool IsNotBusy => !IsBusy;

        // La lista que alimenta al CollectionView
        public ObservableCollection<CarritoItem> ListaCarrito { get; set; } = new();

        // --- COMANDOS ---
        public ICommand EliminarEventCommand { get; }
        public ICommand RegresarEventCommand { get; }
        public ICommand EditarCarritoCommand { get; }
        public ICommand ContinuarEventCommand { get; }


        public CarritoViewModel()
        {
            // Inicializamos comandos (puedes llenarlos después)
            EliminarEventCommand = new Command<CarritoItem>(OnEliminarProducto);
            RegresarEventCommand = new Command(OnRegresar);
            EditarCarritoCommand = new Command(OnEditarCarrito);
            ContinuarEventCommand = new Command(async () =>
            {
                await GenerarVenta();
            });
        }

        // --- MÉTODO PRINCIPAL PARA CARGAR DATOS ---
        public async Task CargarCarrito()
        {
            var data = await _api.DetalleCarritoAsync(SesionUsuario.IDCarrito);

            if (data != null && data.existe)
            {
                NombreCliente = data.nombreCliente;
                TipoPago = data.tipoPago;
                FormaEntrega = data.formaEntrega;
                Inventario = data.tipoInventario;
                FechaEnvio = data.fechaEnvio ?? DateTime.Today;
                TotalCarrito = data.totalCarrito;
                ListaCarrito.Clear();
                foreach (var item in data.productos)
                {
                    ListaCarrito.Add(item);
                }

                ExisteProductos = true;
                NoExisteProductos = false;
            }
            else
            {
                ExisteProductos = false;
                NoExisteProductos = true;
                NombreSucursal = SesionUsuario.NombreSucursal;
            }
            MostrarBotonVaciar = SesionUsuario.IDCarrito != 0;
        }

        private async void OnEliminarProducto(CarritoItem item)
        {
            if (item == null)
            {
                return;
            }
            bool respuesta = await Application.Current.MainPage.DisplayAlert("Eliminar", $"¿Deseas quitar {item.Producto.Descripcion} del carrito?", "Si", "No");
            if (respuesta)
            {
                var exito = await _api.EliminarProductoCarritoAsync(item.idDetalle);
                if (exito)
                {
                    await CargarCarrito(); //Actualizamos todo el carrito.
                }
                else
                {
                    await Application.Current.MainPage.DisplayAlert("Error", "No se pudo eliminar el producto", "OK");
                }
            }
        }

        private async void OnRegresar()
        {
            await Shell.Current.GoToAsync(".."); // Navega hacia atras.
        }

        private async void OnEditarCarrito()
        {
            if (IsBusy)
            {
                return;
            }
            IsBusy = true;
            try
            {
                var popup = new EditarCarritoPopup(SesionUsuario.IDCarrito, SesionUsuario.IDClienteCarrito, NombreCliente, FormaEntrega, TipoPago, Inventario, FechaEnvio);
                var result = await Shell.Current.CurrentPage.ShowPopupAsync(popup);

                if (result is bool guardado && guardado)
                {
                    await CargarCarrito(); //Actualizamos todo el carrito
                }
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Error", $"No se pudo abrir el editor: {ex.Message}", "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task GenerarVenta()
        {
            if (IsBusy)
            {
                return;
            }
            IsBusy = true;
            try
            {
                var request = new ValidarVentaRequest
                {
                    IdCarrito = SesionUsuario.IDCarrito,
                    NombreSucursal = SesionUsuario.NombreSucursal,
                    DistanciaEnvio = 0,
                    DescuentoExtra = 0
                };
                var response = await _api.ValidarVentaAsync(request);
                if (!response.EsValido)
                {
                    await Shell.Current.DisplayAlert("Validación", response.Mensaje,"OK");
                    return;
                }
                var popup = new OperacionCarritoPopup();
                var resultado = await Application.Current.MainPage.ShowPopupAsync(popup);
                if (resultado == null)
                {
                    return;
                }

                switch (resultado.ToString())
                {
                    case "VENTA":
                        await ProcesarVenta();
                        break;

                    case "COTIZACION":
                        await ProcesarCotizacion();
                        break;
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Error", ex.Message, "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ProcesarVenta()
        {
            try
            {
                IsBusy = true;

                var request = new GenerarVentaRequest
                {
                    IdCarrito = SesionUsuario.IDCarrito,
                    IdEmpleado = SesionUsuario.IDUsuario,
                    NombreEmpleado = SesionUsuario.Usuario,
                    TipoVenta = TipoPago,
                    TipoEntrega = SesionUsuario.FormaEntregaCarrito,
                    DistanciaEnvio = 0,
                    DescuentoExtra = 0,
                    Comentarios = "",
                    FechaEntrega = DateTime.Now
                };

                var response = await _api.GenerarVentaAsync(request);

                if (!response.EsCorrecto)
                {
                    await Shell.Current.DisplayAlert(
                        "Error",
                        response.Mensaje,
                        "OK");

                    return;
                }

                await Application.Current.MainPage.ShowPopupAsync(new VentaExitosaPopup(response.Folio, "Venta generada", "Folio generado:"));

                // RECARGAR CARRITO
                await LimpiarDatosCarrito();
                await CargarCarrito();
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert(
                    "Error",
                    ex.Message,
                    "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ProcesarCotizacion()
        {
            await Shell.Current.DisplayAlert(
                "Cotización",
                "Aquí irá la lógica para generar la cotización",
                "OK");
        }

        public async Task LimpiarDatosCarrito()
        {
            // Refrescamos el carrito ya que estamos en otra sucursal
            var resumen = await _api.ObtenerResumenCarritoAsync(SesionUsuario.IDUsuario, SesionUsuario.IDSucursal);

            SesionUsuario.IDCarrito = resumen.idCarrito;
            SesionUsuario.IDClienteCarrito = resumen.idCliente;
            SesionUsuario.NombreCliente = resumen.nombreCliente;
            SesionUsuario.FormaEntregaCarrito = resumen.formaEntrega;
        }

        // --- LÓGICA DE NOTIFICACIÓN (Obligatoria para Binding) ---
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
