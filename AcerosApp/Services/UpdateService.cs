using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using AcerosApp.Models;
using System.Net.Http;

namespace AcerosApp.Services
{
    public static class UpdateService
    {
        private static bool yaSeVerifico = false;
        private static bool descargando = false;
        public static async Task CheckForUpdates(Action<double> onProgress = null)
        {
            if (yaSeVerifico) return;
            yaSeVerifico = true;
            try
            {
                // URL de la API de tu repositorio
                string urlApi = "https://api.github.com/repos/AcerosSystem/AcerosMovil/releases/latest";
                //string urlApi = "https://api.github.com/repos/AcerosSystem/AcerosApp/releases/latest";

                using var client = new HttpClient();
                // GitHub RECHAZA peticiones sin User-Agent
                client.DefaultRequestHeaders.Add("User-Agent", "MauiApp-Updater");

                var response = await client.GetStringAsync(urlApi);
                var release = JsonSerializer.Deserialize<GitHubRelease>(response);


                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    if (release?.TagName != null)
                    {
                        // Obtenemos la versión actual del proyecto
                        Version VersionActual = AppInfo.Current.Version;
                        Version VersionGitHub = Version.Parse(release.TagName);
                        //string versionInstalada = "v" + AppInfo.Current.VersionString;
                        if(VersionGitHub > VersionActual)
                        {
                            bool answer = await Application.Current.MainPage.DisplayAlert("Actualización",
                                $"Hay una nueva versión disponible: {release.TagName}. ¿Deseas descargarla?", "Sí", "No");
                            if (answer)
                            {
                                if (descargando) return; // Evita iniciar otra descarga.

                                descargando = true;
                                try
                                {
                                    var apkAsset = release.Assets?.FirstOrDefault(a => a.Name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase));

                                    if (apkAsset == null)
                                    {
                                        await Application.Current.MainPage.DisplayAlert(
                                            "Error",
                                            "No se encontró el archivo APK en la actualización.",
                                            "OK");
                                        return;
                                    }

                                    string downloadUrl = apkAsset.DownloadUrl;

                                    // Ruta temporal donde guardaremos el APK en el celular
                                    string apkPath = Path.Combine(FileSystem.CacheDirectory, "update.apk");

                                    using var downloadClient = new HttpClient();
                                    downloadClient.DefaultRequestHeaders.Add("User-Agent", "AcerosApp-Updater");

                                    // ESTA ES LA LÍNEA NUEVA
                                    downloadClient.DefaultRequestHeaders.Accept.Add(
                                        new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/octet-stream"));

                                    // Iniciamos la descarga para medir el progreso
                                    using var downloadResponse = await downloadClient.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead);
                                    downloadResponse.EnsureSuccessStatusCode();
                                    var totalBytes = downloadResponse.Content.Headers.ContentLength;

                                    using var contentStream = await downloadResponse.Content.ReadAsStreamAsync();
                                    using var fileStream = new FileStream(apkPath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true);

                                    var buffer = new byte[8192];
                                    long totalRead = 0;
                                    int bytesRead;

                                    while ((bytesRead = await contentStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                                    {
                                        await fileStream.WriteAsync(buffer, 0, bytesRead);
                                        totalRead += bytesRead;

                                        if (totalBytes.HasValue)
                                        {
                                            // Aquí calculas el porcentaje para tu barra (0 a 100)
                                            double progreso = (double)totalRead / totalBytes.Value;
                                            // Enviamos el progreso ala interfaz
                                            MainThread.BeginInvokeOnMainThread(() =>
                                            {
                                                onProgress?.Invoke(progreso);
                                            });
                                        }
                                    }
                                    descargando = false; // Descarga terminada
                                    // asegurar 100%
                                    MainThread.BeginInvokeOnMainThread(() =>
                                    {
                                        onProgress?.Invoke(1);
                                    });
                                    await Application.Current.MainPage.DisplayAlert("Descarga completa", "El archivo se ha descargado. Procede a instalarlo.", "OK");

                                    // PASO FINAL: Lanzar el instalador (Intent)
                                    InstalarAPK(apkPath);
                                }
                                catch (Exception ex)
                                {
                                    descargando = false;
                                    await Application.Current.MainPage.DisplayAlert("Error", "No se pudo descargar: " + ex.Message, "OK");
                                }
                            }
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                yaSeVerifico = false;
                descargando = false;
                Debug.WriteLine($"Error de actualización: {ex.Message}");
            }
        }

        private static void InstalarAPK(string apkPath)
        {
#if ANDROID
            try
            {
                var context = Platform.CurrentActivity;
                var file = new Java.IO.File(apkPath);

                // Creamos el URI usando el FileProvider (que configuraremos en el siguiente paso)
                var contentUri = Microsoft.Maui.Storage.FileProvider.GetUriForFile(
                    context,
                    $"{context.PackageName}.fileprovider",
                    file);

                var intent = new Android.Content.Intent(Android.Content.Intent.ActionView);
                intent.AddFlags(Android.Content.ActivityFlags.NewTask);
                intent.AddFlags(Android.Content.ActivityFlags.GrantReadUriPermission); // Permiso para que el instalador lea el APK
                intent.SetDataAndType(contentUri, "application/vnd.android.package-archive");

                context.StartActivity(intent);
            }
            catch (Exception ex)
            {
                Application.Current.MainPage.DisplayAlert("Error de Instalación", "No se pudo abrir el instalador: " + ex.Message, "OK");
            }
#endif
        }
    }
}
