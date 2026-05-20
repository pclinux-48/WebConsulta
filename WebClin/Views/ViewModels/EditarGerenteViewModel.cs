using System.ComponentModel.DataAnnotations;

namespace WebClin.ViewModels
{
    public class EditarGerenteViewModel
    {
        public string Id { get; set; } 

        [Required(ErrorMessage = "O Email é obrigatório.")]
        [EmailAddress(ErrorMessage = "Email inválido.")]
        [Display(Name = "E-mail de Login")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Selecione o tipo de gerente.")]
        [Display(Name = "Tipo de Gerente")]
        public string RoleSelecionada { get; set; } = string.Empty;
    }
}