using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebClin.Data;
using WebClin.Models;
using WebClin.Services;
//PAULO CESAR PEREIRA
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options => //Focado em gerenciar os usuários, senhas e roles (Identity) e a auditoria.
    options.UseSqlServer(connectionString)); 
builder.Services.AddDbContext<db_IFContext>(options =>    //Focado nas regras de negócio da clínica (Pacientes, Médicos etc.). Essa separação ajuda a manter o código organizado.
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// ALTERACAOO AQUI: Adicionado .AddRoles<IdentityRole>()
builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditService, AuditService>();

var app = builder.Build();

// =================================================================
// INÍCIO DO SEEDING: Criacão das Roles e do Gerente Geral
// =================================================================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var appDb = services.GetRequiredService<ApplicationDbContext>();
        await appDb.Database.MigrateAsync();

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        // 1. Garante que todas as Roles existam no banco de dados
        string[] rolesNames = { "Gerente Geral", "Gerente Medico", "Gerente Nutricionista", "Medico", "Nutricionista" };
        foreach (var roleName in rolesNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // 2. Cria o usuãrio Gerente Geral (o "Super Admin") se ele não existir
        var adminEmail = "admin@clinica.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser == null)
        {
            // Instancia o usuario
            adminUser = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true // Ja deixa o e-mail confirmado para não travar o login
            };

            // Cria o usuário com uma senha inicial forte (o Identity exige maiúscula, minúscula, número e caractere especial)
            var createPowerUser = await userManager.CreateAsync(adminUser, "Admin@123");

            if (createPowerUser.Succeeded)
            {
                // Se criou com sucesso, vincula ele  Role de Gerente Geral
                await userManager.AddToRoleAsync(adminUser, "Gerente Geral");
            }
        }
    }
    catch (Exception ex)
    {
        // Aqui você poderia logar o erro se a criacaoo falhasse
        Console.WriteLine("Erro ao criar o banco de dados inicial: " + ex.Message);
    }
}
// =================================================================
// FIM DO SEEDING
// =================================================================

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
