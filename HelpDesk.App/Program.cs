using HelpDesk.Core.Interfaces;
using HelpDesk.Core.Services;
using HelpDesk.Data;
using HelpDesk.Data.Repositories;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddSingleton<NpgsqlDataSource>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
    var connStr = config.GetConnectionString("HelpDesk")
        ?? throw new InvalidOperationException(
            "Строка подключения ConnectionStrings:HelpDesk не задана. Настройте dotnet user-secrets.");

    var dsBuilder = new NpgsqlDataSourceBuilder(connStr);
    dsBuilder.UseLoggerFactory(loggerFactory);
    return dsBuilder.Build();
});

builder.Services.AddSingleton<DbConnectionFactory>();
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<SlaCalculator>();
builder.Services.AddSingleton<StatusTransitionValidator>();

builder.Services.AddScoped<ITicketRepository, TicketRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IEquipmentRepository, EquipmentRepository>();
builder.Services.AddScoped<TicketService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Tickets}/{action=Index}/{id?}");

app.Run();
