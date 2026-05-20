# WebClin - Explicando os arquivos que usamos

Este documento é um guia prático dos principais arquivos que estamos usando na programação do WebClin, com foco no que cada arquivo faz e nos pontos mais importantes para manutenção.

---

## 1) Arquivo de inicialização da aplicação

## `Program.cs`
Função principal:
- configura serviços do sistema (banco, autenticação, auditoria, MVC);
- define pipeline HTTP;
- cria roles e usuário administrador inicial no startup.

Pontos importantes:
- registra dois contextos de banco:
  - `ApplicationDbContext` (Identity + auditoria);
  - `db_IFContext` (tabelas de negócio da clínica).
- ativa Identity com roles (`AddRoles<IdentityRole>()`);
- executa `MigrateAsync()` no início para aplicar migrations;
- cria roles padrão:
  - `Gerente Geral`, `Gerente Medico`, `Gerente Nutricionista`, `Medico`, `Nutricionista`;
- cria usuário admin inicial (`admin@clinica.com`) se ainda não existir.

Por que isso é importante:
- sem esse arquivo configurado corretamente, login/perfis/auditoria e conexão com banco não funcionam.

---

## 2) Contextos e modelo de auditoria

## `Data/ApplicationDbContext.cs`
Função:
- herda de `IdentityDbContext`;
- adiciona `DbSet<AuditEvent>` para armazenar eventos de auditoria.

Ponto importante:
- concentra dados de autenticação + eventos de auditoria no mesmo contexto de segurança.

## `Data/AuditEvent.cs`
Função:
- define o formato do registro de auditoria.

Campos principais:
- `DataUtc`, `UserId`, `UserName`, `Acao`, `Entidade`, `EntidadeId`, `Detalhes`, `Ip`, `UserAgent`.

Ponto importante:
- é o “contrato” do que será guardado para rastreabilidade.

## `Models/db_IFContext.cs`
Função:
- contexto principal das entidades da clínica (`TbPaciente`, `TbProfissional`, `TbMedicoPaciente`, etc.).

Ponto importante:
- possui as relações entre tabelas de domínio, que impactam diretamente em exclusões, vínculos e consistência dos dados.

---

## 3) Serviço de auditoria

## `Services/AuditService.cs`
Função:
- serviço central de log de auditoria (`IAuditService`).

Como funciona:
- captura usuário logado e dados da requisição atual;
- cria um `AuditEvent`;
- salva no banco.

Pontos importantes:
- grava dados técnicos úteis para investigação (`IP`, `UserAgent`);
- é reutilizado nos controllers para padronizar o registro de ações.

---

## 4) Controllers de negócio que mais usamos

## `Controllers/TbPacientesController.cs`
Responsável por:
- CRUD de pacientes;
- controle de acesso por role;
- vínculo paciente-profissional;
- validação e exibição de etnia.

Pontos importantes:
- lista fixa de etnias (1 a 5) e validação `EtniaValida`;
- filtros de acesso para que profissional só veja paciente vinculado;
- em `Details`, busca e mostra o profissional criador do vínculo;
- registra auditoria em criar/editar/excluir e vincular.

Atenção na manutenção:
- qualquer mudança em permissões deve respeitar os métodos de verificação (`PodeAcessarPacienteAsync`, `PodeExcluirPacienteAsync`).

## `Controllers/TbProfissionaisController.cs`
Responsável por:
- CRUD de profissionais;
- criação de contrato e preenchimento de dados auxiliares;
- exclusão complexa com tratamento de vínculos/dependências.

Pontos importantes:
- separa visualização por perfil de gerente (médico/nutricionista);
- na exclusão, possui modo de migração de pacientes para outro profissional;
- registra `MIGRATE` na auditoria quando ocorre migração;
- ao final da exclusão, remove também o usuário de login (Identity) vinculado via `IdUser`.

Atenção na manutenção:
- é o arquivo mais sensível para integridade, porque mexe com muitos relacionamentos e limpeza de dados dependentes.

## `Controllers/AdminController.cs`
Responsável por:
- gestão de gerentes feita pelo Gerente Geral.

Pontos importantes:
- gera senha temporária forte para novos gerentes;
- lista, edita, exclui e redefine senha de gerente;
- protege contra exclusão do próprio usuário;
- restringe operações para gerente médico/nutricionista quando necessário.

Atenção na manutenção:
- nunca remover validações de segurança sem regra clara de negócio.

## `Controllers/AuditoriaController.cs`
Responsável por:
- listar eventos de auditoria com filtros.

Pontos importantes:
- filtros por ação, entidade, usuário e intervalo de datas;
- limite dos últimos 500 registros para controle de performance.

---

## 5) Arquivos de interface (Views) importantes

## `Views/Shared/_Layout.cshtml`
Função:
- layout global da aplicação.

Pontos importantes:
- organiza sidebar e topbar conforme autenticação e role;
- inclui botão de tema claro/escuro;
- controla menu principal de navegação por perfil.

## `Views/Shared/_LoginPartial.cshtml`
Função:
- bloco de login do topo da tela.

Pontos importantes:
- mostra `Registrar`/`Entrar` para visitante;
- mostra saudação, `Trocar senha` e `Sair` para usuário logado.

## `Views/Auditoria/Index.cshtml`
Função:
- tela de visualização dos eventos de auditoria.

Pontos importantes:
- apresenta filtros e tabela de eventos;
- atualmente mostra data, ação, entidade, id, usuário, IP e detalhes.

## `Views/TbPacientes/Create.cshtml` e `Views/TbPacientes/Edit.cshtml`
Função:
- formulários de cadastro/edição de paciente.

Ponto importante:
- campo de etnia como select padronizado (não texto livre).

## `Views/TbPacientes/Details.cshtml`
Função:
- detalhamento do paciente.

Ponto importante:
- exibe descrição amigável da etnia e o profissional que cadastrou o vínculo inicial.

---

## 6) Arquivos da área de conta (Identity)

## `Areas/Identity/Pages/Account/Manage/ChangePassword.cshtml`
## `Areas/Identity/Pages/Account/Manage/ChangePassword.cshtml.cs`
Função:
- tela e lógica de troca de senha.

Pontos importantes:
- textos e validações em português;
- mantém fluxo oficial do Identity para segurança.

## `Areas/Identity/Pages/Account/Manage/_Layout.cshtml`
## `Areas/Identity/Pages/Account/Manage/_ManageNav.cshtml`
Função:
- estrutura e menu da área “Gerenciar conta”.

Pontos importantes:
- menu traduzido para português;
- visual melhorado com organização e ícones.

## `Areas/Identity/Pages/Account/Login.cshtml` e `Register.cshtml`
Função:
- telas de entrada e registro.

Ponto importante:
- remoção de mensagens técnicas sobre provedores externos quando não configurados.

---

## 7) Estilos (CSS) usados nas melhorias

## `wwwroot/css/site.css`
Função:
- estilo global da aplicação.

Pontos importantes:
- estilos do layout principal (shell/sidebar/topbar);
- classes específicas do menu de conta (`wc-manage-*`);
- ajustes visuais dos botões e da navegação.

Atenção na manutenção:
- mudanças nesse arquivo impactam várias telas ao mesmo tempo.

---

## 8) Dica prática para continuidade
Quando for alterar algo no projeto, siga esta ordem mental:
1. Regra de negócio: qual controller é responsável?
2. Dados: qual contexto/tabela é impactado?
3. Interface: qual view precisa refletir a mudança?
4. Segurança: a role correta está protegendo a ação?
5. Auditoria: essa ação precisa ser registrada?

Esse roteiro evita regressões e mantém o sistema organizado.

