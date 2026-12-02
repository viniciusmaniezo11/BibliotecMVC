using BibliotecMVC.Data;
using BibliotecMVC.Models;
using BibliotecMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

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
        if (model.TipoUsuario != "Aluno" && model.TipoUsuario != "Administrador")
        {
            ModelState.AddModelError("TipoUsuario", "Tipo de usuário inválido.");
        }

        bool emailExiste = await _context.Usuario.AnyAsync(u => u.Email == model.Email); //* A model sempre será oque o usuário digitou, AnyAsync busca qualquer informação e retorna true ou false

        if (emailExiste)
        {
            ModelState.AddModelError("Email", "Email já está cadastrado.");
        }

        //* Valida campos especificos de aluno.

        if (model.TipoUsuario == "Aluno")
        {
            if (string.IsNullOrWhiteSpace(model.Matricula)) //* Verifica se a matricula está vazia.
            {
                ModelState.AddModelError("Matricula", "Informe a matrícula.");
            }
            else
            {
                bool matriculaExiste = await _context.Aluno.AnyAsync(a => a.Matricula == model.Matricula);

                if (matriculaExiste)
                {
                    ModelState.AddModelError("Matricula", "Está matrícula ja está cadastrada.");
                }
            }

            if (!model.DataNascimento.HasValue) //* Em coisas que não são string use HasValue().
            {
                ModelState.AddModelError("DataNascimento", "Informe data de nascimento");
            }
            else if (model.DataNascimento.Value >= DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("DataNascimento", "Data de nascimento inválida.");
            }

            bool cursoExiste = await _context.Curso.AnyAsync(c => c.IdCurso == model.IdCurso);

            if (!cursoExiste)
            {
                ModelState.AddModelError("IdCurso", "Selecione um curso válido.");
            }
        }

        if (model.TipoUsuario == "Administrador") //* Valida os campos especificos do administrador.
        {
            if (string.IsNullOrWhiteSpace(model.NIF))
            {
                ModelState.AddModelError("NIF", "Informe o NIF");
            }
            else
            {
                bool nifExiste = await _context.Administrador.AnyAsync(a => a.NIF == model.NIF);

                if (nifExiste)
                {
                    ModelState.AddModelError("NIF", "Este NIF já está cadastrado");
                }
            }
        }

        if (model.Foto != null) //* Caso o usuário tenha selecionado uma foto, verifica a extensão da imagem.
        {
            var extensao = Path.GetExtension(model.Foto.FileName).ToLower(); //* Atribui a extensão da imagem em LowerCase.

            string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };

            if (!extensoesPermitidas.Contains(extensao)) //* Verifica se a extensão do arquivo está entre as permitidas.
            {
                ModelState.AddModelError("Foto", "formato de imagem inválido");
            }
        }

        if (!ModelState.IsValid) //* Verifica se existem erros de validação.
        {
            await CarregarCursos(); //* é necessario carregar os cursos novamente pois o ViewBag não mantem os dados entre as requisições.
            return View(model);
        }

        Usuario usuario = new Usuario
        {
            Nome = model.Nome,
            Email = model.Email,
            DataCadastro = DateTime.Now,
            Excluido = false
        };

        usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha); //* Gera o hash das senhas e já os armazena

        if (model.Foto != null)
        {
            var pasta = Path.Combine(_environment.WebRootPath, "imgs", "usuarios"); //* wwwroot/imgs/usuarios -> Define onde as fotos serão armazenadas

            Directory.CreateDirectory(pasta); //* Caso não exista o caminho passado ele criará a pasta caso ela não exista

            var extensao = Path.GetExtension(model.Foto.FileName).ToLower(); //* Obtem a extensão da imagem que já validamos
            var nomeArquivo = Guid.NewGuid().ToString() + extensao; //* Guid -> gera um número aleatorio que não se repete e junta com a extensão (.png etc)

            var caminho = Path.Combine(pasta, nomeArquivo); //* Gera o caminho completo do arquivo -> wwwroot/imgs/usuarios/nome.png

            using (var stream = new FileStream(caminho, FileMode.Create)) //* Salva a imagem, classe utilizada para realizar operações de leitura e escrita em arquivos
            {
                await model.Foto.CopyToAsync(stream); //* Cria um novo aquivo ou sobscreve um antigo, copia o conteudo da foto e envia de volta
            }

            usuario.CaminhoFoto = "/imgs/usuarios/" + nomeArquivo; //*  Define o caminho da foto no banco de dados

        }
        _context.Usuario.Add(usuario); //* Adiciona o usuário ao contexto mas sem salvar pois precisa terminar o cadastro

        if (model.TipoUsuario == "Aluno")
        {
            Aluno aluno = new Aluno
            {
                IdAlunoNavigation = usuario,
                Matricula = model.Matricula!,
                Celular = model.Celular,
                DataNascimento = model.DataNascimento!.Value,
                IdCurso = model.IdCurso!.Value,
                EmailVerificado = false
            };

            _context.Aluno.Add(aluno);
        }

        if (model.TipoUsuario == "Administrador")
        {
            Administrador administrador = new Administrador
            {
                IdAdministradorNavigation = usuario,
                NIF = model.NIF!,
                NivelAcesso = 1
            };

            _context.Administrador.Add(administrador);
        }

        await _context.SaveChangesAsync(); //* Salva o usuário e seu respectivo perfil (adm ou aluno)

        TempData["Sucesso"] = "Usuário cadastrado com sucesso"; //* Armazena uma mensagem temporária de sucesso, podendo ser estilizada

        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? busca, int? idCurso, string? tipoUsuario, bool? excluido)
    {
        var consulta = _context.Usuario //* Cria a consulta dos usuários e seus relacionamentos (JOIN)
            .Include(u => u.Aluno) //* Carrega um relacionamento direto da entidade principal (Usuario)
                .ThenInclude(a => a!.IdCursoNavigation) //* Carrega um relacionamento direto da entidade incluida anteriormente (Aluno). A exclamação indica que não será nulo
            .Include(u => u.Administrador)
            .AsQueryable(); //* Ele permite construir a consulta antes de executa-la, pois possibilita adicionar filtros, ordenações e etc antes da busca no DB.
        
        if(!string.IsNullOrWhiteSpace(busca)) //* Valida se não há nada escrito, se houve irá procura por email, nome ou curso
        {
            consulta = consulta.Where(u =>
                u.Nome.Contains(busca) ||
                u.Email.Contains(busca) ||
                (u.Aluno != null && u.Aluno.IdCursoNavigation.Nome.Contains(busca))
            );
        }

        if(idCurso.HasValue) //* Filtra pelo curso selecionado.
        {
            consulta = consulta.Where(u => //* Valida se IdCurso tem valor e se tiver valida se o IdAluno é igual do IdCurso e faz uma consulta 
                u.Aluno != null &&
                u.Aluno.IdCurso == idCurso.Value
            );
        }

        if(tipoUsuario == "Aluno") //* Filtra pelo tipo de usuário.
        {
            consulta = consulta.Where(u => u.Aluno != null);
        }
        else if(tipoUsuario == "Administrador")
        {
            consulta = consulta.Where(u => u.Administrador != null);
        }

        if(excluido.HasValue) //* Filtra pelo status do usuário.
        {
            consulta = consulta.Where(u => u.Excluido == excluido.Value);
        }

        await CarregarCursos(); //* Carrega os cursos disponiveis para o filtro.

        ViewBag.Busca =  busca; //* Mantém os valores preenchidos nos campos de busca e filtros.
        ViewBag.IdCurso = idCurso;
        ViewBag.TipoUsuario = tipoUsuario;
        ViewBag.Excluido = excluido;

        var usuarios = await consulta //* Aqui que ele finaliza a consulta que o AsQueryable() segurou.
            .OrderBy(u => u.Nome)
            .ToListAsync();

        return View(usuarios); //* Retorna a visualização da index(listagem de usuarios), com os usuários encontrados(com filtro ou não)
    }
}