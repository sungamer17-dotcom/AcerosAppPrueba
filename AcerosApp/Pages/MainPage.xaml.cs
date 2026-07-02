using AcerosApp.Models;
using AcerosApp.PageModels;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Net.Http;

namespace AcerosApp.Pages
{
    public partial class MainPage : ContentPage
    {
        public MainPage(MainPageModel model)
        {
            InitializeComponent();
            BindingContext = model;
        }
        protected override async void OnAppearing()
        {
            base.OnAppearing();
        }
    }
}