using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Threading.Tasks;
using WebClin.ViewModels;
//Paulo Cesar Pereira
namespace WebClin.Controllers
{
    // Restringe o acesso de todo este Controller APENAS ao Gerente Geral
    [Authorize(Roles = "Gerente Geral")]
    public class AdminController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private const string UpperChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const string LowerChars = "abcdefghijklmnopqrstuvwxyz";
        private const string NumberChars = "0123456789";
        private const string SpecialChars = "!@#$%&*_-+=";

        public AdminController(UserManager<IdentityUser> userManager)
        {
            _userManager = userManager;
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

        // GET: /Admin/Painel
        public IActionResult Painel()
        {
            return View(); // Aqui você pode depois criar uma tela inicial bonitona pro Gerente Geral
        }

        // GET: /Admin/CriarGerente
        public IActionResult CriarGerente()
        {
            return View();
        }



        // POST: /Admin/CriarGerente
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CriarGerente(CriarGerenteViewModel model)
        {
            if (ModelState.IsValid)
            {
                // 1. Prepara o novo usuário para a tabela AspNetUsers
                var user = new IdentityUser { UserName = model.Email, Email = model.Email };
                var senhaTemporaria = GerarSenhaTemporaria();

                // 2. Tenta criar o usuário com a senha gerada automaticamente
                var result = await _userManager.CreateAsync(user, senhaTemporaria);

                if (result.Succeeded)
                {
                    // 3. Se deu certo, vincula o usuário à Role (salva na AspNetUserRoles)
                    await _userManager.AddToRoleAsync(user, model.RoleSelecionada);

                    // Mensagem de sucesso (opcional, pode usar TempData para exibir um alerta na view)
                    TempData["Sucesso"] = $"Conta criada com sucesso para o {model.RoleSelecionada}! Login: {model.Email} | Senha temporária: {senhaTemporaria}";

                    return RedirectToAction(nameof(Painel));
                }

                // Se houver erros de senha fraca, e-mail duplicado, etc., exibe na tela
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        // Adicione estes métodos dentro do seu AdminController, logo abaixo do método CriarGerente(POST)

        // GET: /Admin/ListarGerentes
        public async Task<IActionResult> ListarGerentes()
        {
            // Busca no Identity quem são os usuários que possuem essas Roles
            var gerentesMedicos = await _userManager.GetUsersInRoleAsync("Gerente Medico");
            var gerentesNutri = await _userManager.GetUsersInRoleAsync("Gerente Nutricionista");

            // Junta as duas listas para exibir na tela
            var todosGerentes = gerentesMedicos.Concat(gerentesNutri).ToList();

            return View(todosGerentes);
        }

        // GET: /Admin/EditarGerente/5
        public async Task<IActionResult> EditarGerente(string id)
        {
            if (id == null) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            // Descobre qual é a Role atual desse gerente
            var userRoles = await _userManager.GetRolesAsync(user);
            var roleAtual = userRoles.FirstOrDefault();

            var model = new EditarGerenteViewModel
            {
                Id = user.Id,
                Email = user.Email,
                RoleSelecionada = roleAtual
            };

            return View(model);
        }

        // POST: /Admin/EditarGerente/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditarGerente(string id, EditarGerenteViewModel model)
        {
            if (id != model.Id) return NotFound();

            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByIdAsync(id);
                if (user == null) return NotFound();

                // Atualiza o e-mail e o nome de usuário (que no Identity por padrão são a mesma coisa)
                user.Email = model.Email ?? string.Empty;
                user.UserName = model.Email ?? string.Empty;

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    // Atualiza a Role (Cargo) do gerente
                    var rolesAtuais = await _userManager.GetRolesAsync(user);

                    // Remove a Role antiga e adiciona a nova selecionada na tela
                    await _userManager.RemoveFromRolesAsync(user, rolesAtuais);
                    await _userManager.AddToRoleAsync(user, model.RoleSelecionada);

                    TempData["Sucesso"] = "Dados do gerente atualizados com sucesso!";
                    return RedirectToAction(nameof(ListarGerentes));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        // POST: /Admin/ExcluirGerente/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExcluirGerente(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                TempData["Erro"] = "Gerente inválido para exclusão.";
                return RedirectToAction(nameof(ListarGerentes));
            }

            var usuarioLogadoId = _userManager.GetUserId(User);
            if (id == usuarioLogadoId)
            {
                TempData["Erro"] = "Não é permitido excluir o próprio usuário.";
                return RedirectToAction(nameof(ListarGerentes));
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Erro"] = "Gerente não encontrado.";
                return RedirectToAction(nameof(ListarGerentes));
            }

            var roles = await _userManager.GetRolesAsync(user);
            var ehGerenteSetorial = roles.Contains("Gerente Medico") || roles.Contains("Gerente Nutricionista");
            if (!ehGerenteSetorial)
            {
                TempData["Erro"] = "Apenas Gerente Médico e Gerente Nutricionista podem ser excluídos por esta tela.";
                return RedirectToAction(nameof(ListarGerentes));
            }

            if (roles.Count > 0)
            {
                await _userManager.RemoveFromRolesAsync(user, roles);
            }

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                TempData["Erro"] = string.Join(" | ", result.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(ListarGerentes));
            }

            TempData["Sucesso"] = $"Gerente {user.Email} excluído com sucesso.";
            return RedirectToAction(nameof(ListarGerentes));
        }

        // POST: /Admin/RedefinirSenhaGerente/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RedefinirSenhaGerente(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                TempData["Erro"] = "Gerente inválido para redefinição de senha.";
                return RedirectToAction(nameof(ListarGerentes));
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Erro"] = "Gerente não encontrado.";
                return RedirectToAction(nameof(ListarGerentes));
            }

            var roles = await _userManager.GetRolesAsync(user);
            var ehGerenteSetorial = roles.Contains("Gerente Medico") || roles.Contains("Gerente Nutricionista");
            if (!ehGerenteSetorial)
            {
                TempData["Erro"] = "Apenas Gerente Médico e Gerente Nutricionista podem ter a senha redefinida por esta tela.";
                return RedirectToAction(nameof(ListarGerentes));
            }

            var novaSenhaTemporaria = GerarSenhaTemporaria();
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, novaSenhaTemporaria);
            if (!result.Succeeded)
            {
                TempData["Erro"] = string.Join(" | ", result.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(ListarGerentes));
            }

            TempData["Sucesso"] = $"Senha redefinida para {user.Email}. Nova senha temporária: {novaSenhaTemporaria}";
            return RedirectToAction(nameof(ListarGerentes));
        }

    }
}
