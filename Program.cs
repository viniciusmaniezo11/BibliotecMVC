using System.Net;
using BibliotecMVC.Data;
using BibliotecMVC.Models;
using DotNetEnv;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

//* Carrega as variaveis de ambiente do arquivo .env
//* A ordem importa pois precisamos carregar as viraveis de ambiene antes de inicializar as configurações de aplicação
Env.Load();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<AppDbContext>(options => 
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("ConexaoPadrao")
    )
);

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
    {
        options.LoginPath = "/Login/Index"; //* Página padrão caso não esteja logado.
        options.AccessDeniedPath = "/Login/AcessoNegado"; //* Página de acesso negado.
        options.ExpireTimeSpan = TimeSpan.FromHours(2); //* Define o tempo de validade da autenticação.
        options.SlidingExpiration = true; //* Renova a validade da autentificação conforme a atividade do usuário.
    });

//* Registra os recursos de autorização
builder.Services.AddAuthorization();

builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>(); //* Registra o serviço responsavel pela geração e validação de hash de senhas

var app = builder.Build();

// //! Código temporário para atualizar as senhas de teste.
// using (var scope = app.Services.CreateScope())
// {
//     // Obtém o contexto do banco de dados.
//     var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();

//     // Obtém o serviço responsável pela geração do hash.
//     var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();

//     // Busca os usuários que ainda possuem a senha de teste em texto puro.
//     var usuarios = contexto.Usuario
//         .Where(u => u.Senha == "admin456")
//         .ToList();

//     foreach (var usuario in usuarios)
//     {
//         // Gera o hash da senha do usuário.
//         usuario.Senha = passwordHasher.HashPassword(usuario, usuario.Senha);
//     }

//     // Salva as alterações no banco de dados.
//     contexto.SaveChanges();
// }	

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication(); //* Identifica o usuário do cookie de autenticação
app.UseAuthorization(); //* Verifica se o usuário possui permissão para o recurso solicitado.

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
