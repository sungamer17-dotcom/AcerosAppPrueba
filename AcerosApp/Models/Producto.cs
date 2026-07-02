using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace AcerosApp.Models
{
    public class Producto : INotifyPropertyChanged
    {
        public int Id { get; set; }
        public string Descripcion { get; set; }
        public decimal Precio { get; set; }
        public int Existencia { get; set; }
        public string Categoria { get; set; }
        public decimal Peso { get; set; }
        public string Marca { get; set; }
        public object? Imagen { get; set; }

        private int _cantidad = 1;
        public int Cantidad
        {
            get => _cantidad;
            set
            {
                if (_cantidad != value)
                {
                    _cantidad = value;
                    OnPropertyChanged(); // Esto avisa a la interfaz de usuario
                }
            }
        }
        public bool EsUltimasPiezas => Existencia > 0 && Existencia <= 10;
        public bool ExistenciaBaja => Existencia < 5;
        public string CategoriaProducto =>
            string.IsNullOrWhiteSpace(Categoria)
            ? "No especificado"
            : Categoria;
        public string MarcaProducto =>
            string.IsNullOrWhiteSpace(Marca)
            ? "No especificado"
            : Marca;
        private ImageSource _imagenSource;
        public ImageSource ImagenSource
        {
            get
            {
                string imagenStr = Imagen?.ToString();
                // Validar nulos, espacios o texto en 'null'
                if (string.IsNullOrWhiteSpace(imagenStr) || imagenStr.Trim().ToLower() == "null")
                {
                    return ImageSource.FromFile("producto_sinimg.png");
                }

                try
                {
                    string base64Limpio = imagenStr.Trim();

                    if (base64Limpio.Length < 10)// Si el Base64 es sospechosamente corto(0x00)
                    {
                        return ImageSource.FromFile("producto_sinimg.png");
                    }
                    byte[] bytes = Convert.FromBase64String(base64Limpio);

                    if (bytes == null || bytes.Length <= 1)// Validar que el arreglo resultante sea valido
                    {
                        return ImageSource.FromFile("producto_sinimg.png");
                    }
                    return ImageSource.FromStream(() => new MemoryStream(bytes));
                }
                catch
                {
                    return ImageSource.FromFile("producto_sinimg.png");
                }

            }
        }
        // --- LÓGICA PARA NOTIFICAR CAMBIOS ---
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
