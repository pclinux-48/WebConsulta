using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebClin.Models;
using WebClin.Services;
//Paulo Cesar Pereira
namespace WebClin.Controllers
{
    [Authorize] // Exige que o usuário esteja logado para acessar qualquer coisa aqui
    public class TbProfissionaisController : Controller
    {
        private readonly db_IFContext _context;
        private readonly IAuditService _audit;
        private readonly UserManager<IdentityUser> _userManager;
        private const string UpperChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const string LowerChars = "abcdefghijklmnopqrstuvwxyz";
        private const string NumberChars = "0123456789";
        private const string SpecialChars = "!@#$%&*_-+=";

        public TbProfissionaisController(db_IFContext context, IAuditService audit, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _audit = audit;
            _userManager = userManager;
        }

        //Essa função vai pegar os dois primeiros números do telefone como DDD e o restante como número, mesmo que o usuário tenha digitado de forma bagunçada. Se não tiver DDD, deixa nulo.
        private static (string? Ddd, string? Telefone) SplitDddTelefone(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return (null, null);

            var digits = new string(input.Where(char.IsDigit).ToArray());
            if (string.IsNullOrWhiteSpace(digits)) return (null, null);

            if (digits.StartsWith("55") && digits.Length > 11)
            {
                digits = digits.Substring(2);
            }

            if (digits.Length >= 10)
            {
                return (digits.Substring(0, 2), digits.Substring(2));
            }

            return (null, digits);
        }

        private static string GerarSenhaTemporaria(int length = 12)
        {
            if (length < 8) length = 8;

            var chars = new List<char>
            {
                UpperChars[RandomNumberGenerator.GetInt32(UpperChars.Length)],
                LowerChars[RandomNumberGenerator.GetInt32(LowerChars.Length)],
                NumberChars[RandomNumberGenerator.GetInt32(NumberChars.Length)],
                SpecialChars[RandomNumberGenerator.GetInt32(SpecialChars.Length)]
            };

            var all = UpperChars + LowerChars + NumberChars + SpecialChars;
            for (int i = chars.Count; i < length; i++)
            {
                chars.Add(all[RandomNumberGenerator.GetInt32(all.Length)]);
            }

            for (int i = chars.Count - 1; i > 0; i--)
            {
                int j = RandomNumberGenerator.GetInt32(i + 1);
                (chars[i], chars[j]) = (chars[j], chars[i]);
            }

            return new string(chars.ToArray());
        }

        // ==========================================================
        // AJAX: BUSCA DE CIDADES
        // ==========================================================
        [HttpGet]
        [AllowAnonymous]
        public IActionResult GetCidades(int estadoId)
        {
            var cidades = _context.TbCidade
                .Where(c => c.IdEstado == estadoId)
                .Select(c => new { idCidade = c.IdCidade, nome = c.Nome })
                .ToList();

            return Json(cidades);
        }

        // ==========================================================
        // LISTAGEM (INDEX) - APENAS GERENTES
        // ==========================================================
        [Authorize(Roles = "Gerente Medico, Gerente Nutricionista, Gerente Geral")]
        public async Task<IActionResult> Index()
        {
            var query = _context.TbProfissional
                .Include(t => t.IdCidadeNavigation)
                .Include(t => t.IdContratoNavigation)
                .Include(t => t.IdTipoAcessoNavigation)
                .AsQueryable();
            
            //Filtra as visualização dos profissionais no banco de dados.
            if (User.IsInRole("Gerente Medico"))
            {
                query = query.Where(p => p.IdTipoProfissional == 1);
            }
            else if (User.IsInRole("Gerente Nutricionista"))
            {
                query = query.Where(p => p.IdTipoProfissional == 2);
            }

            return View(await query.ToListAsync());
        }

        // ==========================================================
        // DETALHES (DETAILS) - PERFIL DO PROFISSIONAL
        // ==========================================================
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var tbProfissional = await _context.TbProfissional
                .Include(t => t.IdContratoNavigation)
                    .ThenInclude(c => c.IdPlanoNavigation)
                .Include(t => t.IdTipoAcessoNavigation)
                .FirstOrDefaultAsync(m => m.IdProfissional == id);

            if (tbProfissional == null) return NotFound();

            if (User.IsInRole("Gerente Medico") && tbProfissional.IdTipoProfissional != 1) return Forbid();
            if (User.IsInRole("Gerente Nutricionista") && tbProfissional.IdTipoProfissional != 2) return Forbid();

            return View(tbProfissional);
        }

        // ==========================================================
        // CRIAÇÃO (CREATE) - COMPLETAR CADASTRO
        // ==========================================================
        [Authorize(Roles = "Medico, Nutricionista")]
        public IActionResult Create(string idUser)
        {
            // Salva o ID que veio do Identity
            ViewBag.IdUserIdentity = idUser;

            ViewData["IdEstado"] = new SelectList(_context.TbEstado, "IdEstado", "Nome");

            // Filtro inteligente de Planos por Profissão
            int idProfissao = User.IsInRole("Medico") ? 1 : 2;
            var planos = _context.TbPlano.Where(p => p.IdTipoProfissional == idProfissao).ToList();
            ViewData["IdPlano"] = new SelectList(planos, "IdPlano", "Nome");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Medico, Nutricionista")]
        public async Task<IActionResult> Create([Bind("IdProfissional,IdCidade,IdUser,Nome,Cpf,CrmCrn,Especialidade,Cep,Bairro,Logradouro,Numero,Telefone1,Telefone2,Salario")] TbProfissional tbProfissional, int? estadoSelecionado, int idPlanoSelecionado)
        {
            // Automação: Define a profissão automaticamente
            tbProfissional.IdTipoProfissional = User.IsInRole("Medico") ? 1 : 2;

            // Define o Tipo de Acesso
            var tipoAcessoValido = _context.TbTipoAcesso.FirstOrDefault();
            if (tipoAcessoValido != null) tbProfissional.IdTipoAcesso = tipoAcessoValido.IdTipoAcesso;
            else throw new Exception("A tabela tbTipoAcesso está vazia no banco!");

            // =====================================================================
            // SOLUÇÃO DEFINITIVA PARA A CIDADE: Leitura bruta direto do HTML
            // =====================================================================
            var cidadeRaw = Request.Form["IdCidade"].ToString();
            if (!string.IsNullOrEmpty(cidadeRaw) && int.TryParse(cidadeRaw, out int idCid))
            {
                tbProfissional.IdCidade = idCid; // Força o valor correto no objeto
            }

            // Remove as amarras de validação do ASP.NET para evitar falsos positivos
            ModelState.Remove("IdCidade"); // Remove a validação original falha
            ModelState.Remove("IdCidadeNavigation");
            ModelState.Remove("Cidade");

            // Nossas outras remoções de segurança
            ModelState.Remove("IdContrato");
            ModelState.Remove("IdContratoNavigation");
            ModelState.Remove("IdTipoAcesso");
            ModelState.Remove("IdTipoAcessoNavigation");
            ModelState.Remove("IdTipoProfissionalNavigation");
            ModelState.Remove("Tb Hora Paciente Profissional");
            ModelState.Remove("Tb Medico Paciente");
            ModelState.Remove("Tb Pergunta");
            ModelState.Remove("Tb Receita Alimentar Padrao");
            ModelState.Remove("Tb Receita Medica Padrao");

            // Validação manual da cidade: só dá erro se estiver zerada mesmo
            if (tbProfissional.IdCidade == null || tbProfissional.IdCidade <= 0)
            {
                ModelState.AddModelError("IdCidade", "Por favor, selecione uma Cidade válida.");
            }
            // =====================================================================

            if (ModelState.IsValid)
            {
                if (string.IsNullOrWhiteSpace(tbProfissional.IdUser))
                {
                    tbProfissional.IdUser = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                }

                var novoContrato = new TbContrato
                {
                    IdPlano = idPlanoSelecionado > 0 ? idPlanoSelecionado : (_context.TbPlano.FirstOrDefault(p => p.IdTipoProfissional == tbProfissional.IdTipoProfissional)?.IdPlano ?? 1),
                    DataInicio = DateTime.Now,
                    DataFim = DateTime.Now.AddYears(1)
                };

                _context.TbContrato.Add(novoContrato);
                await _context.SaveChangesAsync();

                tbProfissional.IdContrato = novoContrato.IdContrato;

                var cidadeEstado = await (
                    from c in _context.TbCidade
                    join e in _context.TbEstado on c.IdEstado equals e.IdEstado into estados
                    from e in estados.DefaultIfEmpty()
                    where c.IdCidade == tbProfissional.IdCidade
                    select new { Cidade = c.Nome, Uf = e != null ? e.Uf : null }
                ).FirstOrDefaultAsync();

                tbProfissional.Cidade = cidadeEstado?.Cidade;
                tbProfissional.Estado = cidadeEstado?.Uf;

                var (ddd1, tel1) = SplitDddTelefone(tbProfissional.Telefone1);
                tbProfissional.Ddd1 = ddd1;
                tbProfissional.Telefone1 = tel1;

                var (ddd2, tel2) = SplitDddTelefone(tbProfissional.Telefone2);
                tbProfissional.Ddd2 = ddd2;
                tbProfissional.Telefone2 = tel2;

                _context.Add(tbProfissional);
                await _context.SaveChangesAsync();

                await _audit.LogAsync("CREATE", "TbProfissional", tbProfissional.IdProfissional.ToString(), tbProfissional.Nome);

                TempData["Sucesso"] = "Cadastro realizado com sucesso! Seja bem-vindo(a) ao sistema.";
                return RedirectToAction("Details", new { id = tbProfissional.IdProfissional });
            }

            // SE DER ERRO, RECARREGA A TELA
            ViewBag.IdUserIdentity = tbProfissional.IdUser;
            ViewData["IdEstado"] = new SelectList(_context.TbEstado, "IdEstado", "Nome", estadoSelecionado);
            int idProf = User.IsInRole("Medico") ? 1 : 2;
            ViewData["IdPlano"] = new SelectList(_context.TbPlano.Where(p => p.IdTipoProfissional == idProf), "IdPlano", "Nome", idPlanoSelecionado);

            if (estadoSelecionado.HasValue)
            {
                var cidades = _context.TbCidade.Where(c => c.IdEstado == estadoSelecionado.Value).ToList();
                ViewData["IdCidade"] = new SelectList(cidades, "IdCidade", "Nome", tbProfissional.IdCidade);
            }

            return View(tbProfissional);
        }

        // ==========================================================
        // EDIÇÃO (EDIT)
        // ==========================================================
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            // Inclui a navegação da Cidade para descobrirmos o Estado
            var tbProfissional = await _context.TbProfissional
                .Include(p => p.IdCidadeNavigation)
                .FirstOrDefaultAsync(p => p.IdProfissional == id);

            if (tbProfissional == null) return NotFound();

            if (User.IsInRole("Gerente Medico") && tbProfissional.IdTipoProfissional != 1) return Forbid();
            if (User.IsInRole("Gerente Nutricionista") && tbProfissional.IdTipoProfissional != 2) return Forbid();

            // Lógica para descobrir o Estado e popular as listas corretamente
            int idEstadoSalvo = tbProfissional.IdCidadeNavigation?.IdEstado ?? 0;

            ViewData["IdEstado"] = new SelectList(_context.TbEstado, "IdEstado", "Nome", idEstadoSalvo);

            var cidadesDoEstado = _context.TbCidade.Where(c => c.IdEstado == idEstadoSalvo).ToList();
            ViewData["IdCidade"] = new SelectList(cidadesDoEstado, "IdCidade", "Nome", tbProfissional.IdCidade);

            return View(tbProfissional);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdProfissional,IdCidade,Nome,Cpf,CrmCrn,Especialidade,Cep,Bairro,Logradouro,Numero,Telefone1,Telefone2,Salario")] TbProfissional tbProfissional, int? estadoSelecionado)
        {
            if (id != tbProfissional.IdProfissional) return NotFound();

            var profissionalAtual = await _context.TbProfissional
                .AsNoTracking()
                .Where(p => p.IdProfissional == id)
                .Select(p => new { p.IdTipoProfissional })
                .FirstOrDefaultAsync();
            if (profissionalAtual == null) return NotFound();
            if (User.IsInRole("Gerente Medico") && profissionalAtual.IdTipoProfissional != 1) return Forbid();
            if (User.IsInRole("Gerente Nutricionista") && profissionalAtual.IdTipoProfissional != 2) return Forbid();

            // =====================================================================
            // SOLUÇÃO DEFINITIVA PARA A EDIÇÃO DA CIDADE
            // =====================================================================
            var cidadeRaw = Request.Form["IdCidade"].ToString();
            if (!string.IsNullOrEmpty(cidadeRaw) && int.TryParse(cidadeRaw, out int idCid))
            {
                tbProfissional.IdCidade = idCid;
            }

            ModelState.Remove("IdCidade");
            ModelState.Remove("IdCidadeNavigation");
            ModelState.Remove("Cidade");
            // =====================================================================

            ModelState.Remove("IdContratoNavigation");
            ModelState.Remove("IdTipoAcessoNavigation");
            ModelState.Remove("IdTipoProfissionalNavigation");
            ModelState.Remove("Tb Hora Paciente Profissional");
            ModelState.Remove("Tb Medico Paciente");
            ModelState.Remove("Tb Pergunta");
            ModelState.Remove("Tb Receita Alimentar Padrao");
            ModelState.Remove("Tb Receita Medica Padrao");

            if (tbProfissional.IdCidade == null || tbProfissional.IdCidade <= 0)
            {
                ModelState.AddModelError("IdCidade", "Por favor, selecione uma Cidade válida.");
            }

            if (ModelState.IsValid)
            {
                bool isGerente = User.IsInRole("Gerente Geral") || User.IsInRole("Gerente Medico") || User.IsInRole("Gerente Nutricionista");

                try
                {
                    var profDb = await _context.TbProfissional.FirstOrDefaultAsync(p => p.IdProfissional == id);
                    if (profDb == null) return NotFound();

                    var cidadeEstado = await (
                        from c in _context.TbCidade
                        join e in _context.TbEstado on c.IdEstado equals e.IdEstado into estados
                        from e in estados.DefaultIfEmpty()
                        where c.IdCidade == tbProfissional.IdCidade
                        select new { Cidade = c.Nome, Uf = e != null ? e.Uf : null }
                    ).FirstOrDefaultAsync();

                    profDb.Nome = tbProfissional.Nome;
                    profDb.CrmCrn = tbProfissional.CrmCrn ?? string.Empty;
                    profDb.Especialidade = tbProfissional.Especialidade ?? string.Empty;
                    profDb.Cep = tbProfissional.Cep;
                    profDb.Bairro = tbProfissional.Bairro;
                    profDb.Logradouro = tbProfissional.Logradouro ?? string.Empty;
                    profDb.Numero = tbProfissional.Numero;
                    profDb.Salario = tbProfissional.Salario;
                    profDb.IdCidade = tbProfissional.IdCidade;
                    profDb.Cidade = cidadeEstado?.Cidade;
                    profDb.Estado = cidadeEstado?.Uf;

                    var (ddd1, tel1) = SplitDddTelefone(tbProfissional.Telefone1);
                    profDb.Ddd1 = ddd1;
                    profDb.Telefone1 = tel1;

                    var (ddd2, tel2) = SplitDddTelefone(tbProfissional.Telefone2);
                    profDb.Ddd2 = ddd2;
                    profDb.Telefone2 = tel2;

                    if (isGerente)
                    {
                        profDb.Cpf = tbProfissional.Cpf;
                    }

                    _context.Update(profDb);
                    await _context.SaveChangesAsync();

                    await _audit.LogAsync("EDIT", "TbProfissional", profDb.IdProfissional.ToString(), profDb.Nome);

                    TempData["Sucesso"] = "Dados atualizados com sucesso!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TbProfissionalExists(tbProfissional.IdProfissional)) return NotFound();
                    else throw;
                }
                return isGerente ? RedirectToAction(nameof(Index)) : RedirectToAction("Details", new { id = id });
            }

            // SE DER ERRO, RECARREGA A TELA
            ViewData["IdEstado"] = new SelectList(_context.TbEstado, "IdEstado", "Nome", estadoSelecionado);
            if (estadoSelecionado.HasValue)
            {
                var cidades = _context.TbCidade.Where(c => c.IdEstado == estadoSelecionado.Value).ToList();
                ViewData["IdCidade"] = new SelectList(cidades, "IdCidade", "Nome", tbProfissional.IdCidade);
            }
            return View(tbProfissional);
        }

        // ==========================================================
        // EXCLUSÃO (DELETE)
        // ==========================================================
        [Authorize(Roles = "Gerente Medico, Gerente Nutricionista, Gerente Geral")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var tbProfissional = await _context.TbProfissional
                .Include(t => t.IdCidadeNavigation)
                .Include(t => t.IdContratoNavigation)
                .Include(t => t.IdTipoAcessoNavigation)
                .FirstOrDefaultAsync(m => m.IdProfissional == id);

            if (tbProfissional == null) return NotFound();

            if (User.IsInRole("Gerente Medico") && tbProfissional.IdTipoProfissional != 1) return Forbid();
            if (User.IsInRole("Gerente Nutricionista") && tbProfissional.IdTipoProfissional != 2) return Forbid();

            var qtdPacientesVinculados = await _context.TbMedicoPaciente
                .Where(v => v.IdProfissional == id.Value)
                .Select(v => v.IdPaciente)
                .Distinct()
                .CountAsync();

            ViewData["QtdPacientesVinculados"] = qtdPacientesVinculados;

            var profissionaisDestino = await _context.TbProfissional
                .Where(p => p.IdProfissional != id.Value && p.IdTipoProfissional == tbProfissional.IdTipoProfissional)
                .OrderBy(p => p.Nome)
                .Select(p => new { p.IdProfissional, p.Nome, p.CrmCrn })
                .ToListAsync();

            ViewData["ProfissionalDestinoId"] = new SelectList(
                profissionaisDestino,
                "IdProfissional",
                "Nome"
            );

            return View(tbProfissional);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Gerente Medico, Gerente Nutricionista, Gerente Geral")]

        //Está parte cuida das exclusões do profissional e de todas as dependências relacionadas a ele, como pacientes vinculados
        // horas, perguntas, respostas, receitas etc. Ele também tem a opção de migrar os pacientes para outro profissional do mesmo tipo antes de excluir.
        public async Task<IActionResult> DeleteConfirmed(int id, string? modo, int? profissionalDestinoId)
        {
            var tbProfissional = await _context.TbProfissional.FindAsync(id);
            if (tbProfissional != null)
            {
                if (User.IsInRole("Gerente Medico") && tbProfissional.IdTipoProfissional != 1) return Forbid();
                if (User.IsInRole("Gerente Nutricionista") && tbProfissional.IdTipoProfissional != 2) return Forbid();

                var idUserIdentity = tbProfissional.IdUser;
                var vinculosAtuais = await _context.TbMedicoPaciente
                    .Where(v => v.IdProfissional == id)
                    .ToListAsync();

                var pacientesIds = vinculosAtuais.Select(v => v.IdPaciente).Distinct().ToList();

                if (pacientesIds.Count > 0)
                {
                    var modoEfetivo = string.IsNullOrWhiteSpace(modo) ? "migrar" : modo.Trim().ToLowerInvariant();

                    if (modoEfetivo == "migrar")
                    {
                        if (!profissionalDestinoId.HasValue || profissionalDestinoId.Value <= 0 || profissionalDestinoId.Value == id)
                        {
                            TempData["Erro"] = "Selecione um profissional de destino para migrar os pacientes antes de excluir.";
                            return RedirectToAction(nameof(Delete), new { id });
                        }

                        var destinoExiste = await _context.TbProfissional.AnyAsync(p => p.IdProfissional == profissionalDestinoId.Value);
                        if (!destinoExiste)
                        {
                            TempData["Erro"] = "Profissional de destino inválido.";
                            return RedirectToAction(nameof(Delete), new { id });
                        }

                        foreach (var vinculo in vinculosAtuais)
                        {
                            var jaExiste = await _context.TbMedicoPaciente.AnyAsync(v =>
                                v.IdPaciente == vinculo.IdPaciente &&
                                v.IdProfissional == profissionalDestinoId.Value);

                            if (jaExiste)
                            {
                                _context.TbMedicoPaciente.Remove(vinculo);
                            }
                            else
                            {
                                vinculo.IdProfissional = profissionalDestinoId.Value;
                                _context.TbMedicoPaciente.Update(vinculo);
                            }
                        }

                        await _context.SaveChangesAsync();
                        await _audit.LogAsync("MIGRATE", "TbMedicoPaciente", id.ToString(), $"Origem={id}; Destino={profissionalDestinoId.Value}; Pacientes={pacientesIds.Count}");
                    }
                    else if (modoEfetivo == "excluir")
                    {
                        foreach (var idPaciente in pacientesIds)
                        {
                            var possuiOutrosVinculos = await _context.TbMedicoPaciente.AnyAsync(v => v.IdPaciente == idPaciente && v.IdProfissional != id);
                            if (!possuiOutrosVinculos)
                            {
                                await ExcluirPacienteComDependenciasAsync(idPaciente);
                                await _audit.LogAsync("DELETE", "TbPaciente", idPaciente.ToString(), $"Exclusão em cascata via exclusão do profissional {id}");
                            }
                            else
                            {
                                var vinculosDoProfissional = vinculosAtuais.Where(v => v.IdPaciente == idPaciente).ToList();
                                if (vinculosDoProfissional.Count > 0) _context.TbMedicoPaciente.RemoveRange(vinculosDoProfissional);
                                await _context.SaveChangesAsync();
                            }
                        }
                    }
                }

                var horas = await _context.TbHoraPacienteProfissional
                    .Where(h => h.IdProfissional == id)
                    .Select(h => h.IdHoraPacienteProfissional)
                    .ToListAsync();

                if (horas.Count > 0)
                {
                    var antropometrias = await _context.TbAntropometria
                        .Where(x => horas.Contains(x.IdHoraPacienteProfissional))
                        .ToListAsync();
                    if (antropometrias.Count > 0) _context.TbAntropometria.RemoveRange(antropometrias);

                    var bristol = await _context.TbEscalaBristolPacienteConsulta
                        .Where(x => horas.Contains(x.IdHoraPacienteProfissional))
                        .ToListAsync();
                    if (bristol.Count > 0) _context.TbEscalaBristolPacienteConsulta.RemoveRange(bristol);

                    var exameFisico = await _context.TbExameFisico
                        .Where(x => x.IdHoraPacienteProfissional.HasValue && horas.Contains(x.IdHoraPacienteProfissional.Value))
                        .ToListAsync();
                    if (exameFisico.Count > 0) _context.TbExameFisico.RemoveRange(exameFisico);

                    var rastreamentoMetabolicoPorHora = await _context.TbRastreamentoMetabolico
                        .Where(x => horas.Contains(x.IdHoraPacienteProfissional))
                        .ToListAsync();
                    if (rastreamentoMetabolicoPorHora.Count > 0) _context.TbRastreamentoMetabolico.RemoveRange(rastreamentoMetabolicoPorHora);

                    var horasDb = await _context.TbHoraPacienteProfissional
                        .Where(h => h.IdProfissional == id)
                        .ToListAsync();
                    if (horasDb.Count > 0) _context.TbHoraPacienteProfissional.RemoveRange(horasDb);
                }

                var vinculos = await _context.TbMedicoPaciente.Where(mp => mp.IdProfissional == id).ToListAsync();
                if (vinculos.Count > 0) _context.TbMedicoPaciente.RemoveRange(vinculos);

                var perguntasIds = await _context.TbPergunta
                    .Where(p => p.IdProfissional == id)
                    .Select(p => p.IdPergunta)
                    .ToListAsync();

                if (perguntasIds.Count > 0)
                {
                    var respostasIds = await _context.TbRastreamentoResposta
                        .Where(r => perguntasIds.Contains(r.IdPergunta))
                        .Select(r => r.IdRastreamentoResposta)
                        .ToListAsync();

                    if (respostasIds.Count > 0)
                    {
                        var rastreamentoMetabolicoPorResposta = await _context.TbRastreamentoMetabolico
                            .Where(x => respostasIds.Contains(x.IdRastreamentoResposta))
                            .ToListAsync();
                        if (rastreamentoMetabolicoPorResposta.Count > 0) _context.TbRastreamentoMetabolico.RemoveRange(rastreamentoMetabolicoPorResposta);

                        var respostas = await _context.TbRastreamentoResposta
                            .Where(r => perguntasIds.Contains(r.IdPergunta))
                            .ToListAsync();
                        if (respostas.Count > 0) _context.TbRastreamentoResposta.RemoveRange(respostas);
                    }

                    var perguntas = await _context.TbPergunta.Where(p => p.IdProfissional == id).ToListAsync();
                    if (perguntas.Count > 0) _context.TbPergunta.RemoveRange(perguntas);
                }

                var receitasMedicas = await _context.TbReceitaMedicaPadrao.Where(r => r.IdProfissional == id).ToListAsync();
                if (receitasMedicas.Count > 0) _context.TbReceitaMedicaPadrao.RemoveRange(receitasMedicas);

                var receitasAlimentaresIds = await _context.TbReceitaAlimentarPadrao
                    .Where(r => r.IdProfissional == id)
                    .Select(r => r.IdReceitaAlimentarPadrao)
                    .ToListAsync();

                if (receitasAlimentaresIds.Count > 0)
                {
                    var receitaAlimento = await _context.TbReceitaAlimentarPadraoXAlimento
                        .Where(x => receitasAlimentaresIds.Contains(x.IdReceitaAlimentarPadrao))
                        .ToListAsync();
                    if (receitaAlimento.Count > 0) _context.TbReceitaAlimentarPadraoXAlimento.RemoveRange(receitaAlimento);

                    var receitasAlimentares = await _context.TbReceitaAlimentarPadrao.Where(r => r.IdProfissional == id).ToListAsync();
                    if (receitasAlimentares.Count > 0) _context.TbReceitaAlimentarPadrao.RemoveRange(receitasAlimentares);
                }

                _context.TbProfissional.Remove(tbProfissional);
                await _context.SaveChangesAsync();

                if (!string.IsNullOrWhiteSpace(idUserIdentity))
                {
                    var usuarioIdentity = await _userManager.FindByIdAsync(idUserIdentity);
                    if (usuarioIdentity != null)
                    {
                        var resultadoExclusao = await _userManager.DeleteAsync(usuarioIdentity);
                        if (!resultadoExclusao.Succeeded)
                        {
                            var erros = string.Join(" | ", resultadoExclusao.Errors.Select(e => e.Description));
                            TempData["Erro"] = $"Profissional excluído, mas houve falha ao remover o usuário de login: {erros}";
                        }
                    }
                }

                await _audit.LogAsync("DELETE", "TbProfissional", id.ToString(), tbProfissional.Nome);

                if (TempData["Erro"] == null)
                {
                    TempData["Sucesso"] = "Profissional e usuário de login excluídos com sucesso!";
                }
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Gerente Medico, Gerente Nutricionista, Gerente Geral")]
        public async Task<IActionResult> RedefinirSenhaProfissional(int id)
        {
            if (id <= 0)
            {
                TempData["Erro"] = "Profissional inválido para redefinição de senha.";
                return RedirectToAction(nameof(Index));
            }

            var profissional = await _context.TbProfissional
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.IdProfissional == id);
            if (profissional == null)
            {
                TempData["Erro"] = "Profissional não encontrado.";
                return RedirectToAction(nameof(Index));
            }

            if (User.IsInRole("Gerente Medico") && profissional.IdTipoProfissional != 1) return Forbid();
            if (User.IsInRole("Gerente Nutricionista") && profissional.IdTipoProfissional != 2) return Forbid();

            if (string.IsNullOrWhiteSpace(profissional.IdUser))
            {
                TempData["Erro"] = "Este profissional não possui usuário de login vinculado.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _userManager.FindByIdAsync(profissional.IdUser);
            if (user == null)
            {
                TempData["Erro"] = "Usuário de login do profissional não foi encontrado.";
                return RedirectToAction(nameof(Index));
            }

            var novaSenhaTemporaria = GerarSenhaTemporaria();
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, novaSenhaTemporaria);
            if (!result.Succeeded)
            {
                TempData["Erro"] = string.Join(" | ", result.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Index));
            }

            await _audit.LogAsync("PASSWORD_RESET", "TbProfissional", id.ToString(), $"Profissional={profissional.Nome}; Email={user.Email}");
            TempData["Sucesso"] = $"Senha redefinida para {profissional.Nome}. Nova senha temporária: {novaSenhaTemporaria}";
            return RedirectToAction(nameof(Index));
        }

        private async Task ExcluirPacienteComDependenciasAsync(int idPaciente)
        {
            var tbPaciente = await _context.TbPaciente.FindAsync(idPaciente);
            if (tbPaciente == null) return;

            var antropometrias = await _context.TbAntropometria.Where(x => x.IdPaciente == idPaciente).ToListAsync();
            if (antropometrias.Count > 0) _context.TbAntropometria.RemoveRange(antropometrias);

            var bristol = await _context.TbEscalaBristolPacienteConsulta.Where(x => x.IdPaciente == idPaciente).ToListAsync();
            if (bristol.Count > 0) _context.TbEscalaBristolPacienteConsulta.RemoveRange(bristol);

            var exames = await _context.TbExameXPacientes.Where(x => x.IdPaciente == idPaciente).ToListAsync();
            if (exames.Count > 0) _context.TbExameXPacientes.RemoveRange(exames);

            var historiaPatologica = await _context.TbHistoriaPatologica.Where(x => x.IdPaciente == idPaciente).ToListAsync();
            if (historiaPatologica.Count > 0) _context.TbHistoriaPatologica.RemoveRange(historiaPatologica);

            var histAlimentar = await _context.TbHistoricoAlimentarNutricional.Where(x => x.IdPaciente == idPaciente).ToListAsync();
            if (histAlimentar.Count > 0) _context.TbHistoricoAlimentarNutricional.RemoveRange(histAlimentar);

            var histDoencaAtual = await _context.TbHistoricoDoencaAtual.Where(x => x.IdPaciente == idPaciente).ToListAsync();
            if (histDoencaAtual.Count > 0) _context.TbHistoricoDoencaAtual.RemoveRange(histDoencaAtual);

            var histSocial = await _context.TbHistoricoSocialAlimentar.Where(x => x.IdPaciente == idPaciente).ToListAsync();
            if (histSocial.Count > 0) _context.TbHistoricoSocialAlimentar.RemoveRange(histSocial);

            var horas = await _context.TbHoraPacienteProfissional.Where(x => x.IdPaciente == idPaciente).ToListAsync();
            if (horas.Count > 0) _context.TbHoraPacienteProfissional.RemoveRange(horas);

            var vinculos = await _context.TbMedicoPaciente.Where(x => x.IdPaciente == idPaciente).ToListAsync();
            if (vinculos.Count > 0) _context.TbMedicoPaciente.RemoveRange(vinculos);

            _context.TbPaciente.Remove(tbPaciente);
            await _context.SaveChangesAsync();
        }

        private bool TbProfissionalExists(int id)
        {
            return _context.TbProfissional.Any(e => e.IdProfissional == id);
        }

        // ==========================================================
        // ATALHO PARA A BARRA SUPERIOR (MEUS DADOS)
        // ==========================================================
        [Authorize(Roles = "Medico, Nutricionista")]
        public async Task<IActionResult> EditarMeuPerfil()
        {
            // Pega o ID de Login (Identity) da pessoa que está logada agora
            var idLoginAtual = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(idLoginAtual))
            {
                // Se não houver id de login válido, força reautenticação
                return Challenge();
            }

            // Projetar apenas o Id para evitar materializar colunas que podem ser NULL no banco
            var meuPerfilId = await _context.TbProfissional
                .Where(p => p.IdUser == idLoginAtual)
                .Select(p => (int?)p.IdProfissional)
                .FirstOrDefaultAsync();

            if (!meuPerfilId.HasValue)
            {
                // Se o perfil ainda não existir, manda para a tela de completar o cadastro
                return RedirectToAction("Create", "TbProfissionais", new { idUser = idLoginAtual });
            }

            // Se achar, manda direto para a tela de Edição com o ID dele!
            return RedirectToAction("Edit", "TbProfissionais", new { id = meuPerfilId.Value });
        }
    }
}
