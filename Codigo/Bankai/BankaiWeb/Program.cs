using BankaiWeb.Areas.Identity.Data;
using BankaiWeb.Helpers;
using BankaiWeb.Mappers;
using Core;
using Core.Service;
using Mapster;
using MapsterMapper;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Service;

namespace BankaiWeb
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            TypeAdapterConfig.GlobalSettings.Scan(typeof(AgendamentoMapper).Assembly);
            builder.Services.AddSingleton(TypeAdapterConfig.GlobalSettings);
            builder.Services.AddScoped<IAgendamentoService, AgendamentoService>();
            builder.Services.AddScoped<IMapper, ServiceMapper>();

            // Mensagem de erro caso a connection string não seja encontrada
            var connectionString = builder.Configuration.GetConnectionString("BankaiDatabase")
            ?? throw new InvalidOperationException("Connection string 'BankaiDatabase' não encontrada.");

            var identityConnectionString = builder.Configuration.GetConnectionString("IdentityDatabase")
            ?? throw new InvalidOperationException("Connection string 'IdentityDatabase' não encontrada.");

            builder.Services.AddTransient<IDisponibilidadeService, DisponibilidadeService>();
            builder.Services.AddTransient<IEspecialidadeService, EspecialidadeService>();
            builder.Services.AddTransient<IServicoService, ServicoService>();
            builder.Services.AddTransient<IGarantiaService, GarantiaService>();

            builder.Services.AddDbContext<BankaiContext>(options =>
                options.UseMySQL(connectionString));

            builder.Services.AddDbContext<IdentityContext>(options =>
                options.UseMySQL(identityConnectionString));

            builder.Services.AddDefaultIdentity<UsuarioIdentity>(options =>
            {
                // SignIn settings
                options.SignIn.RequireConfirmedAccount = false;
                options.SignIn.RequireConfirmedEmail = false;
                options.SignIn.RequireConfirmedPhoneNumber = false;

                // Password settings
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequiredLength = 6;

                // User settings
                options.User.AllowedUserNameCharacters =
                    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
                options.User.RequireUniqueEmail = true;

                // Lockout settings
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<IdentityRole>()
            .AddErrorDescriber<MensagensIdentityPortugues>()
            .AddEntityFrameworkStores<IdentityContext>();

            // Tempo de validade dos tokens de redefinição de senha/e-mail
            builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
                options.TokenLifespan = TimeSpan.FromHours(2));

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.Name = "BankaiAuthCookie";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
                options.LoginPath = "/Identity/Account/Login";
                options.AccessDeniedPath = "/Identity/Account/AccessDenied";
                options.ReturnUrlParameter = CookieAuthenticationDefaults.ReturnUrlParameter;
                options.SlidingExpiration = true;
            });

            builder.Services.AddTransient<IEmailSender, EmailSender>();

	    // Registro da Injeção de Dependência do caso de uso Manter Pessoa
            builder.Services.AddScoped<IPessoaService, PessoaService>();


	    // Registro da Injeção de Dependência do caso de uso Manter Especialidade
            builder.Services.AddTransient<IEspecialidadeService, EspecialidadeService>();

        // Registro de Injeção de Dependência do caso de uso Realizar Pagamento
            builder.Services.AddTransient<IPagamentoService, PagamentoService>();

        // Registro de Injeção de Dependência do caso de uso Avaliar Serviço
            builder.Services.AddTransient<IAvaliarService, AvaliarService>();

            builder.Services.AddTransient<IOrcamentoService, OrcamentoService>();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapRazorPages();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            await IdentitySeed.InicializarAsync(app.Services, app.Environment, app.Configuration);

            app.Run();
        }
    }
}
