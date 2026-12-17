using System.Windows;

namespace PrimeTechHub
{
    public partial class App : Application
    {
        public App()
        {
            // Antes de tudo: as DLLs do WebView2 estão dentro do .exe.
            EmbeddedAssemblies.Install();
            // Desenho por software: nalguns PCs (placas AMD/híbridas) o WPF acelerado mostra a janela em branco.
            // A interface é simples, por isso não se nota diferença.
            System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
            DispatcherUnhandledException += (s, e) =>
            {
                MessageBox.Show("Aconteceu um erro inesperado:\n\n" + e.Exception.Message, "PrimeTech Hub",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            new MainWindow().Show();
        }
    }
}
