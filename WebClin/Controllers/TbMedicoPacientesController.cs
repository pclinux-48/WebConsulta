using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WebClin.Models;
//Paulo Cesar Pereira
namespace WebClin.Controllers
{
    public class TbMedicoPacientesController : Controller
    {
        private readonly db_IFContext _context;

        public TbMedicoPacientesController(db_IFContext context)
        {
            _context = context;
        }

        // GET: TbMedicoPacientes
        public async Task<IActionResult> Index()
        {
            var db_IFContext = _context.TbMedicoPaciente.Include(t => t.IdPacienteNavigation).Include(t => t.IdProfissionalNavigation);
            return View(await db_IFContext.ToListAsync());
        }

        // GET: TbMedicoPacientes/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tbMedicoPaciente = await _context.TbMedicoPaciente
                .Include(t => t.IdPacienteNavigation)
                .Include(t => t.IdProfissionalNavigation)
                .FirstOrDefaultAsync(m => m.IdMedicoPaciente == id);
            if (tbMedicoPaciente == null)
            {
                return NotFound();
            }

            return View(tbMedicoPaciente);
        }

        // GET: TbMedicoPacientes/Create
        public IActionResult Create()
        {
            ViewData["IdPaciente"] = new SelectList(_context.TbPaciente, "IdPaciente", "Cpf");
            ViewData["IdProfissional"] = new SelectList(_context.TbProfissional, "IdProfissional", "Bairro");
            return View();
        }

        // POST: TbMedicoPacientes/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdMedicoPaciente,IdPaciente,IdProfissional,InformacaoResumida")] TbMedicoPaciente tbMedicoPaciente)
        {
            if (ModelState.IsValid)
            {
                _context.Add(tbMedicoPaciente);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["IdPaciente"] = new SelectList(_context.TbPaciente, "IdPaciente", "Cpf", tbMedicoPaciente.IdPaciente);
            ViewData["IdProfissional"] = new SelectList(_context.TbProfissional, "IdProfissional", "Bairro", tbMedicoPaciente.IdProfissional);
            return View(tbMedicoPaciente);
        }

        // GET: TbMedicoPacientes/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tbMedicoPaciente = await _context.TbMedicoPaciente.FindAsync(id);
            if (tbMedicoPaciente == null)
            {
                return NotFound();
            }
            ViewData["IdPaciente"] = new SelectList(_context.TbPaciente, "IdPaciente", "Cpf", tbMedicoPaciente.IdPaciente);
            ViewData["IdProfissional"] = new SelectList(_context.TbProfissional, "IdProfissional", "Bairro", tbMedicoPaciente.IdProfissional);
            return View(tbMedicoPaciente);
        }

        // POST: TbMedicoPacientes/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdMedicoPaciente,IdPaciente,IdProfissional,InformacaoResumida")] TbMedicoPaciente tbMedicoPaciente)
        {
            if (id != tbMedicoPaciente.IdMedicoPaciente)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(tbMedicoPaciente);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TbMedicoPacienteExists(tbMedicoPaciente.IdMedicoPaciente))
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
            ViewData["IdPaciente"] = new SelectList(_context.TbPaciente, "IdPaciente", "Cpf", tbMedicoPaciente.IdPaciente);
            ViewData["IdProfissional"] = new SelectList(_context.TbProfissional, "IdProfissional", "Bairro", tbMedicoPaciente.IdProfissional);
            return View(tbMedicoPaciente);
        }

        // GET: TbMedicoPacientes/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tbMedicoPaciente = await _context.TbMedicoPaciente
                .Include(t => t.IdPacienteNavigation)
                .Include(t => t.IdProfissionalNavigation)
                .FirstOrDefaultAsync(m => m.IdMedicoPaciente == id);
            if (tbMedicoPaciente == null)
            {
                return NotFound();
            }

            return View(tbMedicoPaciente);
        }

        // POST: TbMedicoPacientes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var tbMedicoPaciente = await _context.TbMedicoPaciente.FindAsync(id);
            if (tbMedicoPaciente != null)
            {
                _context.TbMedicoPaciente.Remove(tbMedicoPaciente);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool TbMedicoPacienteExists(int id)
        {
            return _context.TbMedicoPaciente.Any(e => e.IdMedicoPaciente == id);
        }

        // ==========================================================
        // ATALHO PARA A BARRA SUPERIOR (MEUS DADOS)
        // ==========================================================
        [Authorize(Roles = "Medico, Nutricionista")]
        public async Task<IActionResult> EditarMeuPerfil()
        {
            // 1. Pega o ID de Login (Identity) da pessoa que está logada agora
            var idLoginAtual = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            // 2. Busca na tabela de profissionais qual deles possui esse ID de Login
            var meuPerfil = await _context.TbProfissional.FirstOrDefaultAsync(p => p.IdUser == idLoginAtual);

            if (meuPerfil == null)
            {
                // Se não achar o perfil, manda ele para a tela de criar
                return RedirectToAction("Create", "TbProfissionais", new { idUser = idLoginAtual });
            }

            // Se achar, manda ele direto para a tela de Edição com o ID correto dele!
            return RedirectToAction("Edit", "TbProfissionais", new { id = meuPerfil.IdProfissional });
        }

    } // Fim da classe TbMedicoPacientesController
} // Fim do namespace WebClin.Controllers