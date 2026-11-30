using BibliotecMVC.Data;
using BibliotecMVC.Models;
using BibliotecMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BibliotecMVC.Controllers;

[Authorize(Roles = "Administrador")]
public class UsuarioController : Controller
{
    private readonly AppDbContext _context;

    private readonly IWebHostEnvironment _environment; //* Permite acessar as informações do ambiente da aplicação, como o caminho da pasta wwwroot

    private readonly IPasswordHasher<Usuario> _passwordHasher;

    public UsuarioController(AppDbContext context, IWebHostEnvironment environment, IPasswordHasher<Usuario> passwordHasher)
    {
        _context = context;
        _environment = environment;
        _passwordHasher = passwordHasher;
    }   

    private async Task CarregarCursos() //* Carrega os cursos cadastrados no banco de dados
    {
        ViewBag.Cursos = await _context.Curso //* ViewBag -> Utiliza tipagem dinamica, permitindo criar e acessar as propriedades sem precisar realizar uma conversão explicita de tipo
            .OrderBy(c => c.Nome)
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Cadastrar()
    {
        await CarregarCursos();

        return View(new CadastrarUsuarioViewModel()); //* Retorna a view com uma viewmodel vazia, por boa pratica é bom retornar a viewmodel para garantir que o model seja inicializado
    }

    [HttpPost]
    public async Task<IActionResult> Cadastrar(CadastrarUsuarioViewModel model)
    {
        if(model.TipoUsuario != "Aluno" && model.TipoUsuario != "Administrador")
        {
            ModelState.AddModelError("TipoUsuario", "Tipo de usuário inválido.");
        }

        bool emailExiste = await _context.Usuario.AnyAsync(u => u.Email == model.Email); //* A model sempre será oque o usuário digitou, AnyAsync busca qualquer informação e retorna true ou false

        if(emailExiste)
        {
            ModelState.AddModelError("Email", "Email já está cadastrado.");
        }

        //* Valida campos especificos de aluno.

        if(model.TipoUsuario == "Aluno")
        {
            if (string.IsNullOrWhiteSpace(model.Matricula)) //* Verifica se a matricula está vazia.
            {
                ModelState.AddModelError("Matricula", "Informe a matrícula.");
            }
            else
            {
                bool matriculaExiste = await _context.Aluno.AnyAsync(a => a.Matricula == model.Matricula);

                if(matriculaExiste)
                {
                    ModelState.AddModelError("Matricula", "Está matrícula ja está cadastrada.");
                }
            }

            if(!model.DataNascimento.HasValue) //* Em coisas que não são string use HasValue().
            {
                ModelState.AddModelError("DataNascimento", "Informe data de nascimento");
            }
            else if (model.DataNascimento.Value >= DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("DataNascimento", "Data de nascimento inválida.");
            }

            bool cursoExiste = await _context.Curso.AnyAsync(c => c.IdCurso == model.IdCurso);

            if(!cursoExiste)
            {
                ModelState.AddModelError("IdCurso", "Selecione um curso válido.");
            }
        }
    }
}