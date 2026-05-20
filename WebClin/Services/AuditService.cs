using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using WebClin.Data;

namespace WebClin.Services;

public interface IAuditService
{
    Task LogAsync(string acao, string entidade, string? entidadeId = null, string? detalhes = null);
}

public class AuditService(ApplicationDbContext context, IHttpContextAccessor httpContextAccessor) : IAuditService
{
    public async Task LogAsync(string acao, string entidade, string? entidadeId = null, string? detalhes = null)
    {
        var http = httpContextAccessor.HttpContext;
        var user = http?.User;
        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        var userName = user?.Identity?.Name;
        var ip = http?.Connection.RemoteIpAddress?.ToString();
        var userAgent = http?.Request.Headers.UserAgent.ToString();

        var evt = new AuditEvent
        {
            DataUtc = DateTime.UtcNow,
            UserId = string.IsNullOrWhiteSpace(userId) ? null : userId,
            UserName = string.IsNullOrWhiteSpace(userName) ? null : userName,
            Acao = acao,
            Entidade = entidade,
            EntidadeId = string.IsNullOrWhiteSpace(entidadeId) ? null : entidadeId,
            Detalhes = string.IsNullOrWhiteSpace(detalhes) ? null : detalhes,
            Ip = string.IsNullOrWhiteSpace(ip) ? null : ip,
            UserAgent = string.IsNullOrWhiteSpace(userAgent) ? null : userAgent
        };

        context.AuditEvents.Add(evt);
        await context.SaveChangesAsync();
    }
}
