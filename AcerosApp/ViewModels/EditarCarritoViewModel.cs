using AcerosApp.Models;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace AcerosApp.ViewModels
{
    public class EditarCarritoViewModel : INotifyPropertyChanged
    {
        private readonly ApiServices _api = new ApiServices();

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public ObservableCollection<ClienteModel> ResultadosClientes { get; set; } = new();

        private string _entregaSeleccionada;
        public string EntregaSeleccionada 
        {
            get => _entregaSeleccionada;
            set { _entregaSeleccionada = value; OnPropertyChanged(); }
        }

        private string _pagoSeleccionado = "PRINCIPAL";
        public string PagoSeleccionado 
        {
            get => _pagoSeleccionado;
            set { _pagoSeleccionado = value; OnPropertyChanged(); }
        }

        private string _inventarioSeleccionado;
        public string InventarioSeleccionado
        {
            get => _inventarioSeleccionado;
            set { _inventarioSeleccionado = value; OnPropertyChanged(); }
        }

        private DateTime? _fechaEnvio;
        public DateTime? FechaEnvio
        {
            get => _fechaEnvio;
            set 
            {
                if (_fechaEnvio != value)
                {
                    _fechaEnvio = value; 
                    OnPropertyChanged(nameof(FechaEnvio));
                }
            }
        }
        public DateTime FechaMinima => DateTime.Now; // Bloquea fechas anteriores a hoy

        private string _textoBusqueda;
        public string TextoBusqueda
        {
            get => _textoBusqueda;
            set 
            {
                if (_textoBusqueda != value)
                {
                    _textoBusqueda = value;
                    OnPropertyChanged();
                    BuscarClientes(value);
                }
            }
        }

        private bool _mostrarResultados;
        public bool MostrarResultados
        {
            get => _mostrarResultados;
            set
            {
                _mostrarResultados = value;
                OnPropertyChanged();
            }
        }

        //public ICommand BuscarClienteCommand { get; }
        private ClienteModel _clienteSeleccionado;

        public ClienteModel ClienteSeleccionado
        {
            get => _clienteSeleccionado;
            set
            {
                if (_clienteSeleccionado != value)
                {
                    _clienteSeleccionado = value;
                    OnPropertyChanged();
                }
            }
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                _isBusy = value;
                OnPropertyChanged(nameof(IsBusy));
            }
        }

        public ICommand SeleccionarClienteCommand { get; }
        public ICommand GuardarCommand { get; }
        public ICommand CancelarCommand { get; }
        public ICommand CambiarEntregaCommand { get; }
        public ICommand CambiarPagoCommand { get; }

        private int _idCarrito;
        private int _idSucursal;

        private CommunityToolkit.Maui.Views.Popup _popupContext;

        public EditarCarritoViewModel(int IDCarrito, int IDCliente, string NombreCliente, string FormaEntrega, string TipoPago, string Inventario, DateTime FechaE,int IDSucursal, CommunityToolkit.Maui.Views.Popup popupContext)
        {
            _idCarrito = IDCarrito;
            ClienteSeleccionado = new ClienteModel {Id = IDCliente, Nombre = NombreCliente};
            EntregaSeleccionada = FormaEntrega;
            PagoSeleccionado = TipoPago;
            InventarioSeleccionado = Inventario;
            _idSucursal = IDSucursal;
            FechaEnvio = FechaE;
            _popupContext = popupContext;
            // Inicializamos comandos
            GuardarCommand = new Command(OnGuardarCambios);
            CancelarCommand = new Command(OnCancelar);
            CambiarEntregaCommand = new Command<string>((val => EntregaSeleccionada = val));
            CambiarPagoCommand = new Command<string>((val => PagoSeleccionado = val));
            //SeleccionarClienteCommand = new Command<ClienteModel>(OnSeleccionarCliente);
        }

        private async void BuscarClientes(string filtro)
        {
            if (string.IsNullOrWhiteSpace(filtro) || filtro.Length < 3)
            {
                ResultadosClientes.Clear();
                MostrarResultados = false;
                return;
            }

            var clientes = await _api.BuscarClientesAsync(filtro);
            MainThread.BeginInvokeOnMainThread(() =>
            {
                ResultadosClientes.Clear();
                foreach (var cliente in clientes)
                {
                    ResultadosClientes.Add(cliente);
                }
                MostrarResultados = ResultadosClientes.Count > 0;
            });
        }

        private async void OnSeleccionarCliente(ClienteModel cliente)
        {
            if (IsBusy)
            {
                return;
            }
            IsBusy = true;
            try
            {
                System.Diagnostics.Debug.WriteLine($"Seleccionando cliente: {cliente?.Nombre}");
                if (cliente != null)
                {
                    ClienteSeleccionado = cliente;
                    MostrarResultados = false;
                    TextoBusqueda = string.Empty;
                    ResultadosClientes.Clear();
                }
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Error", ex.Message, "OK");
            }
            finally
            {
                IsBusy = false;
            }
            
        }

        private async void OnGuardarCambios()
        {
            if (IsBusy)
            {
                return;
            }
            IsBusy = true;
            try
            {
                if (_idCarrito <= 0)
                {
                    await Application.Current.MainPage.DisplayAlert("Atención", "No hay un carrito activo para modificar.", "OK");
                    return;
                }

                if (EntregaSeleccionada != "Recogido") // Restringido de momento 'Enviado'
                {
                    await Application.Current.MainPage.DisplayAlert("Forma Entrega Inválida", "Por el momento solo se permite la opción 'Recogido'. No es posible seleccionar 'Enviado'.", "OK");
                    return;
                }

                if (ClienteSeleccionado.Id == 1 && PagoSeleccionado == "Crédito")
                {
                    await Application.Current.MainPage.DisplayAlert("Pago Denegado", "El tipo de pago 'Crédito' no está disponible para PÚBLICO GENERAL.", "OK");
                    return;
                }

                if (PagoSeleccionado == "Crédito")
                {
                    var (esValido, mensajeCredito) = await _api.VerificarCreditoClienteAsync(this.ClienteSeleccionado.Id, 0, this.PagoSeleccionado);

                    if (!esValido)
                    {
                        await Application.Current.MainPage.DisplayAlert("Credito Insuficiente", mensajeCredito, "OK");
                        return;
                    }
                }
                Debug.WriteLine($"IDCarrito: {_idCarrito}");
                Debug.WriteLine($"IDSucursal: {_idSucursal}");
                bool ModificarExitoso = await _api.ActualizarCarritoAsync(
                    idCarrito: this._idCarrito,
                    idCliente: this.ClienteSeleccionado.Id,
                    idSucursal: this._idSucursal,
                    entrega: this.EntregaSeleccionada,
                    pago: this.PagoSeleccionado,
                    inventario: this.InventarioSeleccionado,
                    fechaEnvio: this.FechaEnvio);
                if (ModificarExitoso)
                {
                    string Mensaje = "Cambios del carrito guardados correctamente.";

                    var toast = Toast.Make(Mensaje, ToastDuration.Short, 16);
                    await toast.Show();
                    _popupContext?.Close(true);
                }
                
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Error", ex.Message, "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void OnCancelar(object parametro = null)
        {

        }
    }
}
