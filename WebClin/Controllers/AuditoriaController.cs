using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebClin.Data;
//Paulo Cesar Pereira
namespace WebClin.Controllers;

[Authorize(Roles = "Gerente Medico, Gerente Nutricionista, Gerente Geral")]
public class AuditoriaController(ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index(string? acao, string? entidade, string? usuario, DateTime? inicio, DateTime? fim)
    {
        var query = context.AuditEvents.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(acao))
            query = query.Where(x => x.Acao == acao);

        if (!string.IsNullOrWhiteSpace(entidade))
            query = query.Where(x => x.Entidade == entidade);

        if (!string.IsNullOrWhiteSpace(usuario))
            query = query.Where(x => x.UserName != null && x.UserName.Contains(usuario));

        if (inicio.HasValue)
            query = query.Where(x => x.DataUtc >= inicio.Value.ToUniversalTime());

        if (fim.HasValue)
            query = query.Where(x => x.DataUtc <= fim.Value.ToUniversalTime());

        var itens = await query
            .OrderByDescending(x => x.DataUtc)
            .Take(500)
            .ToListAsync();

        ViewData["acao"] = acao;
        ViewData["entidade"] = entidade;
        ViewData["usuario"] = usuario;
        ViewData["inicio"] = inicio?.ToString("yyyy-MM-dd");
        ViewData["fim"] = fim?.ToString("yyyy-MM-dd");

        return View(itens);
    }
}
