using BibliotecMVC.Data;
using BibliotecMVC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BibliotecMVC.Controllers;

[Authorize(Roles = "Administrador, Aluno")]
public class LivroController : Controller
{
    private readonly AppDbContext _context;

    public LivroController(AppDbContext context)
    {
        _context = context;
    }

    //* Lista os livros cadastrados no banco de dados.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        List<Livro> livros = await _context.Livro
            .Include(l => l.IdAutorNavigation) //*1 para N -> IdAutor retorna apenas o número do Id, o navigation retorna o objeto completo com todos atributos.
            .Include(l => l.IdStatusNavigation)
            .Include(l => l.IdCategoria)
            .OrderBy(l => l.Titulo)
            .ToListAsync();

        if(User.IsInRole("Administrador"))
        {
            return View("ListagemAdministrador", livros); //* Retorna a view de listagem de livros para adm enviando as informações do livro
        } 

        return View("ListagemAluno", livros); //* Retorna a view de listagem de aluno enviando a lista de livros
    }
}