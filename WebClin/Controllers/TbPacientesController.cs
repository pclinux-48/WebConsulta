using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebClin.Models;
using WebClin.Services;
//Paulo Cesar Pereira
namespace WebClin.Controllers
{
    [Authorize(Roles = "Gerente Geral,Gerente Medico,Gerente Nutricionista,Medico,Nutricionista")]
    public class TbPacientesController : Controller
    {
        private readonly db_IFContext _context;
        private readonly IAuditService _audit;
        private static readonly IReadOnlyList<SelectListItem> Etnias = new List<SelectListItem>
        {
            new SelectListItem { Value = "1", Text = "Branco" },
            new SelectListItem { Value = "2", Text = "Preto" },
            new SelectListItem { Value = "3", Text = "Pardo" },
            new SelectListItem { Value = "4", Text = "Indígena" },
            new SelectListItem { Value = "5", Text = "Amarelo" }
        };

        public TbPacientesController(db_IFContext context, IAuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        private bool IsGerente()
        {
            return User.IsInRole("Gerente Geral") || User.IsInRole("Gerente Medico") || User.IsInRole("Gerente Nutricionista");
        }

        private bool IsGerenteGeral()
        {
            return User.IsInRole("Gerente Geral");
        }

        private int? GetTipoProfissionalDaGerencia()
        {
            if (User.IsInRole("Gerente Medico")) return 1;
            if (User.IsInRole("Gerente Nutricionista")) return 2;
            return null;
        }

        private async Task<bool> PacientePertenceAreaDaGerenciaAsync(int idPaciente)
        {
            var tipoProfissionalGerencia = GetTipoProfissionalDaGerencia();
            if (!tipoProfissionalGerencia.HasValue) return false;

            return await (
                from v in _context.TbMedicoPaciente
                join p in _context.TbProfissional on v.IdProfissional equals p.IdProfissional
                where v.IdPaciente == idPaciente && p.IdTipoProfissional == tipoProfissionalGerencia.Value
                select v.IdMedicoPaciente
            ).AnyAsync();
        }

        private async Task<int?> GetProfissionalIdLogadoAsync()
        {
            var idLoginAtual = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrWhiteSpace(idLoginAtual)) return null;

            return await _context.TbProfissional
                .Where(p => p.IdUser == idLoginAtual)
                .Select(p => (int?)p.IdProfissional)
                .FirstOrDefaultAsync();
        }

        private async Task<bool> PodeExcluirPacienteAsync(int idPaciente)
        {
            if (IsGerenteGeral()) return true;
            if (User.IsInRole("Gerente Medico") || User.IsInRole("Gerente Nutricionista"))
            {
                return await PacientePertenceAreaDaGerenciaAsync(idPaciente);
            }
            if (!User.IsInRole("Medico")) return false;

            var idProfissional = await GetProfissionalIdLogadoAsync();
            if (!idProfissional.HasValue) return false;

            var idVinculoCriador = await _context.TbMedicoPaciente
                .Where(v => v.IdPaciente == idPaciente)
                .OrderBy(v => v.IdMedicoPaciente)
                .Select(v => (int?)v.IdProfissional)
                .FirstOrDefaultAsync();

            return idVinculoCriador.HasValue && idVinculoCriador.Value == idProfissional.Value;
        }

        private async Task<bool> PodeAcessarPacienteAsync(int idPaciente)
        {
            if (IsGerenteGeral()) return true;
            if (User.IsInRole("Gerente Medico") || User.IsInRole("Gerente Nutricionista"))
            {
                return await PacientePertenceAreaDaGerenciaAsync(idPaciente);
            }

            var idProfissional = await GetProfissionalIdLogadoAsync();
            if (!idProfissional.HasValue) return false;

            return await _context.TbMedicoPaciente.AnyAsync(v => v.IdPaciente == idPaciente && v.IdProfissional == idProfissional.Value);
        }

        private static bool EtniaValida(int etnia)
        {
            return etnia >= 1 && etnia <= 5;
        }

        private void PopularCombosPaciente(int? idCidadeSelecionada = null, int? etniaSelecionada = null, int? profissionalAtribuidoId = null)
        {
            ViewData["IdCidade"] = new SelectList(_context.TbCidade.OrderBy(c => c.Nome), "IdCidade", "Nome", idCidadeSelecionada);
            ViewData["Etnias"] = new SelectList(Etnias, "Value", "Text", etniaSelecionada?.ToString());

            if (IsGerente())
            {
                var tipoProfissionalGerencia = GetTipoProfissionalDaGerencia();
                var profissionaisQuery = _context.TbProfissional.AsQueryable();

                if (tipoProfissionalGerencia.HasValue)
                {
                    profissionaisQuery = profissionaisQuery.Where(p => p.IdTipoProfissional == tipoProfissionalGerencia.Value);
                }

                var profissionais = profissionaisQuery
                    .OrderBy(p => p.Nome)
                    .Select(p => new
                    {
                        p.IdProfissional,
                        NomeExibicao = (p.Nome ?? "Sem nome") + (!string.IsNullOrWhiteSpace(p.CrmCrn) ? $" ({p.CrmCrn})" : string.Empty)
                    })
                    .ToList();

                ViewData["ProfissionalAtribuidoId"] = new SelectList(profissionais, "IdProfissional", "NomeExibicao", profissionalAtribuidoId);
            }
        }

        // GET: TbPacientes
        public async Task<IActionResult> Index()
        {
            var query = _context.TbPaciente
                .Include(t => t.IdCidadeNavigation)
                .AsQueryable();

            if (IsGerenteGeral())
            {
                return View(await query.ToListAsync());
            }

            if (User.IsInRole("Gerente Medico") || User.IsInRole("Gerente Nutricionista"))
            {
                var tipoProfissionalGerencia = GetTipoProfissionalDaGerencia();
                if (!tipoProfissionalGerencia.HasValue) return Forbid();

                var pacientesDaArea = (
                    from v in _context.TbMedicoPaciente
                    join p in _context.TbProfissional on v.IdProfissional equals p.IdProfissional
                    where p.IdTipoProfissional == tipoProfissionalGerencia.Value
                    select v.IdPaciente
                ).Distinct();

                query = query.Where(p => pacientesDaArea.Contains(p.IdPaciente));
            }
            else
            {
                var idProfissional = await GetProfissionalIdLogadoAsync();
                if (!idProfissional.HasValue) return Forbid();

                query =
                    from p in query
                    join v in _context.TbMedicoPaciente on p.IdPaciente equals v.IdPaciente
                    where v.IdProfissional == idProfissional.Value
                    select p;
            }

            return View(await query.ToListAsync());
        }

        // GET: TbPacientes/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            if (!await PodeAcessarPacienteAsync(id.Value)) return Forbid();

            var tbPaciente = await _context.TbPaciente
                .Include(t => t.IdCidadeNavigation)
                .FirstOrDefaultAsync(m => m.IdPaciente == id);
            if (tbPaciente == null)
            {
                return NotFound();
            }

            var profissionalCriador = await _context.TbMedicoPaciente
                .Where(v => v.IdPaciente == id.Value)
                .OrderBy(v => v.IdMedicoPaciente)
                .Select(v => v.IdProfissionalNavigation.Nome)
                .FirstOrDefaultAsync();

            ViewData["ProfissionalCriador"] = string.IsNullOrWhiteSpace(profissionalCriador)
                ? "Não identificado"
                : profissionalCriador;

            return View(tbPaciente);
        }

        // GET: TbPacientes/Create
        public IActionResult Create()
        {
            PopularCombosPaciente();
            return View();
        }

        // POST: TbPacientes/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdPaciente,Nome,Rg,Cpf,DataNascimento,NomeResponsavel,Sexo,Etnia,Endereco,Bairro,IdCidade,TelResidencial,TelComercial,TelCelular,Profissao,FlgAtleta,FlgGestante")] TbPaciente tbPaciente, int? profissionalAtribuidoId)
        {
            if (!EtniaValida(tbPaciente.Etnia))
            {
                ModelState.AddModelError("Etnia", "Selecione uma etnia válida.");
            }

            if (IsGerente())
            {
                if (!profissionalAtribuidoId.HasValue || profissionalAtribuidoId.Value <= 0)
                {
                    ModelState.AddModelError("ProfissionalAtribuidoId", "Selecione o profissional responsável pelo paciente.");
                }
                else
                {
                    var tipoProfissionalGerencia = GetTipoProfissionalDaGerencia();
                    var profissionalValido = await _context.TbProfissional.AnyAsync(p =>
                        p.IdProfissional == profissionalAtribuidoId.Value &&
                        (!tipoProfissionalGerencia.HasValue || p.IdTipoProfissional == tipoProfissionalGerencia.Value));

                    if (!profissionalValido)
                    {
                        ModelState.AddModelError("ProfissionalAtribuidoId", "Profissional selecionado é inválido para sua área de gestão.");
                    }
                }
            }

            if (ModelState.IsValid)
            {
                _context.Add(tbPaciente);
                await _context.SaveChangesAsync();

                await _audit.LogAsync("CREATE", "TbPaciente", tbPaciente.IdPaciente.ToString(), tbPaciente.Nome);

                if (!IsGerente())
                {
                    var idProfissional = await GetProfissionalIdLogadoAsync();
                    if (!idProfissional.HasValue) return Forbid();

                    var vinculo = new TbMedicoPaciente
                    {
                        IdPaciente = tbPaciente.IdPaciente,
                        IdProfissional = idProfissional.Value,
                        InformacaoResumida = string.Empty
                    };
                    _context.TbMedicoPaciente.Add(vinculo);
                    await _context.SaveChangesAsync();

                    await _audit.LogAsync("LINK", "TbMedicoPaciente", vinculo.IdMedicoPaciente.ToString(), $"Paciente={tbPaciente.IdPaciente}; Profissional={idProfissional.Value}");
                }
                else if (IsGerente() && profissionalAtribuidoId.HasValue)
                {
                    var vinculo = new TbMedicoPaciente
                    {
                        IdPaciente = tbPaciente.IdPaciente,
                        IdProfissional = profissionalAtribuidoId.Value,
                        InformacaoResumida = string.Empty
                    };
                    _context.TbMedicoPaciente.Add(vinculo);
                    await _context.SaveChangesAsync();

                    await _audit.LogAsync("LINK", "TbMedicoPaciente", vinculo.IdMedicoPaciente.ToString(), $"Paciente={tbPaciente.IdPaciente}; Profissional={profissionalAtribuidoId.Value}; Origem=Gerencia");
                }
                return RedirectToAction(nameof(Index));
            }
            PopularCombosPaciente(tbPaciente.IdCidade, tbPaciente.Etnia, profissionalAtribuidoId);
            return View(tbPaciente);
        }

        // GET: TbPacientes/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            if (!await PodeAcessarPacienteAsync(id.Value)) return Forbid();

            var tbPaciente = await _context.TbPaciente.FindAsync(id);
            if (tbPaciente == null)
            {
                return NotFound();
            }
            PopularCombosPaciente(tbPaciente.IdCidade, tbPaciente.Etnia);
            return View(tbPaciente);
        }

        // POST: TbPacientes/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdPaciente,Nome,Rg,Cpf,DataNascimento,NomeResponsavel,Sexo,Etnia,Endereco,Bairro,IdCidade,TelResidencial,TelComercial,TelCelular,Profissao,FlgAtleta,FlgGestante")] TbPaciente tbPaciente)
        {
            if (id != tbPaciente.IdPaciente)
            {
                return NotFound();
            }

            if (!EtniaValida(tbPaciente.Etnia))
            {
                ModelState.AddModelError("Etnia", "Selecione uma etnia válida.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(tbPaciente);
                    await _context.SaveChangesAsync();

                    await _audit.LogAsync("EDIT", "TbPaciente", tbPaciente.IdPaciente.ToString(), tbPaciente.Nome);
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TbPacienteExists(tbPaciente.IdPaciente))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            PopularCombosPaciente(tbPaciente.IdCidade, tbPaciente.Etnia);
            return View(tbPaciente);
        }

        // GET: TbPacientes/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            if (!await PodeExcluirPacienteAsync(id.Value)) return Forbid();

            var tbPaciente = await _context.TbPaciente
                .Include(t => t.IdCidadeNavigation)
                .FirstOrDefaultAsync(m => m.IdPaciente == id);
            if (tbPaciente == null)
            {
                return NotFound();
            }

            return View(tbPaciente);
        }

        // POST: TbPacientes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!await PodeExcluirPacienteAsync(id)) return Forbid();

            var tbPaciente = await _context.TbPaciente.FindAsync(id);
            if (tbPaciente != null)
            {
                var antropometrias = await _context.TbAntropometria.Where(x => x.IdPaciente == id).ToListAsync();
                if (antropometrias.Count > 0) _context.TbAntropometria.RemoveRange(antropometrias);

                var bristol = await _context.TbEscalaBristolPacienteConsulta.Where(x => x.IdPaciente == id).ToListAsync();
                if (bristol.Count > 0) _context.TbEscalaBristolPacienteConsulta.RemoveRange(bristol);

                var exames = await _context.TbExameXPacientes.Where(x => x.IdPaciente == id).ToListAsync();
                if (exames.Count > 0) _context.TbExameXPacientes.RemoveRange(exames);

                var historiaPatologica = await _context.TbHistoriaPatologica.Where(x => x.IdPaciente == id).ToListAsync();
                if (historiaPatologica.Count > 0) _context.TbHistoriaPatologica.RemoveRange(historiaPatologica);

                var histAlimentar = await _context.TbHistoricoAlimentarNutricional.Where(x => x.IdPaciente == id).ToListAsync();
                if (histAlimentar.Count > 0) _context.TbHistoricoAlimentarNutricional.RemoveRange(histAlimentar);

                var histDoencaAtual = await _context.TbHistoricoDoencaAtual.Where(x => x.IdPaciente == id).ToListAsync();
                if (histDoencaAtual.Count > 0) _context.TbHistoricoDoencaAtual.RemoveRange(histDoencaAtual);

                var histSocial = await _context.TbHistoricoSocialAlimentar.Where(x => x.IdPaciente == id).ToListAsync();
                if (histSocial.Count > 0) _context.TbHistoricoSocialAlimentar.RemoveRange(histSocial);

                var horas = await _context.TbHoraPacienteProfissional.Where(x => x.IdPaciente == id).ToListAsync();
                if (horas.Count > 0) _context.TbHoraPacienteProfissional.RemoveRange(horas);

                var vinculos = await _context.TbMedicoPaciente.Where(x => x.IdPaciente == id).ToListAsync();
                if (vinculos.Count > 0) _context.TbMedicoPaciente.RemoveRange(vinculos);

                _context.TbPaciente.Remove(tbPaciente);
            }

            await _context.SaveChangesAsync();

            await _audit.LogAsync("DELETE", "TbPaciente", id.ToString());
            return RedirectToAction(nameof(Index));
        }

        private bool TbPacienteExists(int id)
        {
            return _context.TbPaciente.Any(e => e.IdPaciente == id);
        }
    }
}
