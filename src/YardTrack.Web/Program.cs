using Microsoft.EntityFrameworkCore;
using YardTrack.Domain.Inspections;
using YardTrack.Domain.Vehicles;
using YardTrack.Domain.Yard;
using YardTrack.Infrastructure;
using YardTrack.Infrastructure.Billing;
using YardTrack.Infrastructure.Dashboard;
using YardTrack.Infrastructure.Inspections;
using YardTrack.Infrastructure.Lookups;
using YardTrack.Infrastructure.Seeding;
using YardTrack.Infrastructure.Vehicles;
using YardTrack.Infrastructure.Yard;
using YardTrack.Web.Components;
using YardTrack.Web.Terminal;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var connectionString = builder.Configuration.GetConnectionString("YardTrack")
    ?? throw new InvalidOperationException("Connection string 'YardTrack' not found.");

// A factory, not a scoped DbContext: in Blazor Server a scope lives as long as the browser
// connection, so a scoped DbContext would be shared by every action on the page.
builder.Services.AddDbContextFactory<YardTrackDbContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IVehicleCheckInStore, EfVehicleCheckInStore>();
builder.Services.AddScoped<VehicleCheckIn>();
builder.Services.AddScoped<VehicleListQuery>();
builder.Services.AddScoped<LookupQuery>();
builder.Services.AddScoped<IYardStore, EfYardStore>();
builder.Services.AddScoped<YardOperations>();
builder.Services.AddScoped<YardQuery>();
builder.Services.AddScoped<IInspectionStore, EfInspectionStore>();
builder.Services.AddScoped<InspectionRecorder>();
builder.Services.AddScoped<InspectionQuery>();
builder.Services.AddScoped<BillingQuery>();
builder.Services.AddScoped<DashboardQuery>();

var terminalOptions = builder.Configuration.GetSection(TerminalOptions.SectionName).Get<TerminalOptions>()
    ?? new TerminalOptions();
builder.Services.AddSingleton(new TerminalTime(terminalOptions)); // fails at startup if the time zone is wrong

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
else
{
    // Test customers, voyages and yard slots, Development only. Never runs in production.
    await DevelopmentSeeder.SeedAsync(app.Services.GetRequiredService<IDbContextFactory<YardTrackDbContext>>());
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
