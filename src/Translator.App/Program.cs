namespace Translator.App;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        ApplicationConfiguration.Initialize();
        using var istemci = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        Application.Run(new CeviriFormu(new Translator.Core.CeviriServisi(istemci)));
    }    
}
