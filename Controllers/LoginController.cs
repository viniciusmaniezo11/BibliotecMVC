using System.Security.Claims;
using BibliotecMVC.Data;
using BibliotecMVC.Models;
using BibliotecMVC.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace BibliotecMVC.Controllers;

public class LoginController : Controller
{

    //* Permite consultar e manipular os dados do banco
    private readonly AppDbContext _context;
    //* Permite gerar e validar o hash das senhas.
    private readonly IPasswordHasher<Usuario> _passwordHasher;

    public LoginController(AppDbContext context, IPasswordHasher<Usuario> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }


    //* Exibe a tela de login
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    //* Recebe os dados enviados pelo formulario
    [HttpPost]
    public async Task<IActionResult> Index(LoginViewModel model)
    {
        if(!ModelState.IsValid) //* Verifica se os dados recebidos atendem as regras de validação
        {
            return View(model);
        }

        //* Busca um usuário pelo email informado e verifica se ele não está excluido, se tiver ou nao exisir retorna null
        Usuario usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.Email == model.Email && u.Excluido == false); //* Espera o recebimento de informação do banco

        if(usuario == null)
        {
            ModelState.AddModelError("", "E-mail ou senha inválidos.");
            return View(model);
        }

        var resultadoSenha = _passwordHasher.VerifyHashedPassword( //* Verifica se a senha informada corresponde ao hash armazenado no banco.
            usuario,        //* Objeto que representa o usuário encontrado no banco.
            usuario.Senha,  //* Hash da senha armazenada no banco de dados.
            model.Senha     //* Senha digitada pelo usuário no formulario de lagon
        );

        if(resultadoSenha == PasswordVerificationResult.Failed) //* Verifica se a senha está incorreta
        {
            ModelState.AddModelError("", "E-mail ou senha inválidos.");
            return View(model);
        }
        
        //* Verifica se a senha está correta mas o hash precisa ser atualizado
        if(resultadoSenha == PasswordVerificationResult.Success) 
        {
            usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha); //* gera um novo hash da senha utilizando as configurações de segurança atuais

            //* salva o novo hash no banco de dados 
            await _context.SaveChangesAsync();
        }

        //* Recebe o Id de um usuário e verifica se ele existe na tabela de admin, caso não exista automaticamente é um aluno.
        //* Retorna true se existir pelo menos um registro que atende a condição informada.
        bool administrador = await _context.Administrador.AnyAsync(a => a.IdAdministrador == usuario.IdUsuario);

        bool aluno = await _context.Aluno.AnyAsync(a => a.IdAluno == usuario.IdUsuario);

        string? tipoUsuario = administrador ? "Administrador" : aluno ? "Aluno" : null;

        //* Cria uma lista de claims com as infos do usuario autenticado, permitindo identificar e controlar o acesso
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()), //* Armazena o Id do usuário
            new Claim(ClaimTypes.Name, usuario.Nome), //* Armazena o nome
            new Claim(ClaimTypes.Email, usuario.Email), //* Armazena o email do usuário.
            new Claim(ClaimTypes.Role, tipoUsuario) //* Armazena o tipo de usuario para controle de acesso
        };

         //* Cria a identidade do usuario utilizando as claims, como se fosse um cracha de identificação do usuario dentro do sistema
         //* Cokiees -> Informa que estamos utilizando o tipo de autenticação por cookies.
        var identidade = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme
        );

        //* Representa o usuário autenticado
        var principal = new ClaimsPrincipal(identidade);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal
        );

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme); //* Remove os cookies de autenticação.

        return RedirectToAction("Index", "Login"); //* Redireciona o usuário para a tela de login
    }

    [HttpGet]
    public IActionResult AcessoNegado()
    {
        return View();
    }
}
