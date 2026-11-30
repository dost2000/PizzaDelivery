using System.Text;
using PizzaDelivery.App;
using PizzaDelivery.App.Ui;
using PizzaDelivery.Infrastructure;

Console.OutputEncoding = Encoding.UTF8;
try
{
    Console.InputEncoding = Encoding.UTF8;
}
catch (IOException)
{
    // Some hosts do not allow changing the input code page.
}

// Same data/ folder as the web app: <solution root>/data, or the PizzaDelivery__DataPath variable.
var dataPath = DataDirectory.Resolve(Environment.GetEnvironmentVariable(DataDirectory.EnvironmentVariable));

AppServices services;
try
{
    services = AppServices.Create(dataPath);
}
catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
{
    ConsoleOutput.Error($"Деректерді жүктеу мүмкін болмады: {ex.Message}");
    return 1;
}

using (services) // disposing stops auto-saving
using (new StatusChangeLog(services.Status))
{
    ConsoleOutput.Muted($"Деректер папкасы: {services.DataPath}");
    new MainMenu(services).Run();
}

return 0;
