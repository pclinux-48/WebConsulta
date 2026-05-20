using System;
using System.ComponentModel.DataAnnotations;
//Paulo Cesar Pereira
namespace WebClin.Data;

public class AuditEvent
{
    [Key]
    public long Id { get; set; }

    public DateTime DataUtc { get; set; }

    [StringLength(450)]
    public string? UserId { get; set; }

    [StringLength(256)]
    public string? UserName { get; set; }

    [StringLength(50)]
    public string Acao { get; set; } = string.Empty;

    [StringLength(80)]
    public string Entidade { get; set; } = string.Empty;

    [StringLength(64)]
    public string? EntidadeId { get; set; }

    [StringLength(2000)]
    public string? Detalhes { get; set; }

    [StringLength(45)]
    public string? Ip { get; set; }

    [StringLength(500)]
    public string? UserAgent { get; set; }
}
