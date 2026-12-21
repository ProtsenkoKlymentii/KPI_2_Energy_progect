
namespace Energy_Project
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();
            builder.Services.AddOpenApi();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}

//Energy_Project.sln
//|-- Energy_Project /            — ASP.NET Web API(моделі, сервіси, інтерфейси)
//|-- SmartHomeTests/            — проєкт xUnit
//    |-- SmartHomeTests.csproj  — xunit, xunit.runner.visualstudio, Moq, Microsoft.NET.Test.Sdk
//    |-- DeviceServiceTests.cs          — 9 тестів
//    |-- EnergyMonitorServiceTests.cs   — 6 тестів