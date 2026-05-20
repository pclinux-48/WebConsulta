# WebClin - Resumo do Projeto e Funcionamento Geral

## 1) Objetivo da aplicação
O **WebClin** é um sistema web para apoio à rotina clínica, com foco em:
- cadastro e gestão de **profissionais**;
- cadastro e acompanhamento de **pacientes**;
- vínculo entre paciente e profissional;
- controle de acesso por **perfil (roles)**;
- trilha de auditoria das ações principais.

O projeto foi construído com **ASP.NET Core MVC + Razor + Entity Framework Core + Identity**.

---

## 2) Arquitetura geral
### Backend
- **ASP.NET Core MVC** com controllers para regras de negócio e views Razor para interface.
- **Entity Framework Core** para acesso a dados.
- **Identity** para autenticação, usuários e roles.

### Bancos e contextos
- `ApplicationDbContext`:
  - contexto do Identity;
  - também guarda eventos de auditoria (`AuditEvents`).
- `db_IFContext`:
  - contexto principal das tabelas de domínio (`tbPaciente`, `tbProfissional`, `tbMedicoPaciente`, etc.).

### Segurança
- Uso de `[Authorize]` e `[Authorize(Roles = "...")]` nos controllers.
- Cada perfil enxerga e executa apenas o que sua role permite.

### Auditoria
- Serviço `IAuditService` / `AuditService` registra:
  - ação (`CREATE`, `EDIT`, `DELETE`, `LINK`, `MIGRATE`, etc.);
  - entidade afetada;
  - usuário, data UTC, IP, user-agent e detalhes extras.

---

## 3) Perfis de acesso
No startup, o sistema garante a existência destas roles:
- `Gerente Geral`
- `Gerente Medico`
- `Gerente Nutricionista`
- `Medico`
- `Nutricionista`

Também cria automaticamente o usuário administrador inicial, se não existir:
- login: `admin@clinica.com`
- senha inicial: `Admin@123`
- role: `Gerente Geral`

---

## 4) Funcionamento por módulos
## 4.1) Administração de gerentes (Gerente Geral)
Fluxo principal:
- criar gerente médico/nutricionista;
- listar gerentes;
- editar dados e role;
- excluir gerente setorial;
- redefinir senha de gerente.

Regras importantes:
- senha de novos gerentes é gerada automaticamente (senha temporária forte);
- o sistema impede exclusão do próprio usuário logado;
- exclusão/redefinição nessa tela é restrita a gerente médico e gerente nutricionista.

## 4.2) Profissionais
Fluxo principal:
- criação de profissional vinculando `IdUser` (Identity) + dados clínicos;
- edição de perfil profissional;
- exclusão com tratamento de vínculos.

Regras importantes:
- gerente médico vê profissionais médicos; gerente nutricionista vê nutricionistas;
- exclusão de profissional trata vínculos e dependências;
- ao excluir profissional, o usuário do Identity vinculado também é removido (evita erro de e-mail já em uso no recadastro).

## 4.3) Pacientes
Fluxo principal:
- criar, listar, editar, detalhar e excluir pacientes.

Regras importantes:
- etnia em formato **select** com mapeamento inteiro:
  - `1 Branco`
  - `2 Preto`
  - `3 Pardo`
  - `4 Indígena`
  - `5 Amarelo`
- validação impede gravar etnia fora do intervalo válido;
- ao criar paciente, sistema gera vínculo em `tbMedicoPaciente`;
- na tela de detalhes, exibe o nome do profissional (médico) que fez o vínculo inicial;
- permissões filtram acesso do profissional apenas aos pacientes vinculados a ele.

## 4.4) Auditoria
Fluxo principal:
- tela com listagem dos últimos eventos;
- filtros por ação, entidade, usuário e intervalo de datas;
- acesso disponível para perfis de gerência.

---

## 5) Melhorias implementadas nesta fase
Nesta etapa foram concluídas as seguintes entregas:

1. Correção do erro de recadastro de médico com e-mail já usado após exclusão:
   - exclusão agora remove também usuário Identity vinculado.

2. Etnia de pacientes convertida para seleção padronizada:
   - campo deixou de ser entrada livre e passou a ser select com valores inteiros válidos.

3. Detalhes do paciente enriquecidos:
   - exibição do médico/profissional que cadastrou o vínculo inicial.

4. Organização dos botões na tela inicial:
   - `Tema`, `Registrar` e `Entrar` alinhados em sequência horizontal.

5. Limpeza de mensagens desnecessárias do Identity:
   - removidas mensagens de provedores externos ausentes em **Registrar** e **Entrar**.

6. Criação de gerentes com senha automática:
   - cadastro feito pelo Gerente Geral já retorna senha temporária de acesso.

7. Exclusão de gerentes setoriais:
   - Gerente Geral ganhou ação para excluir gerente médico/nutricionista.

8. Redefinição de senha de gerentes:
   - Gerente Geral pode gerar nova senha temporária para gerente setorial.

9. Troca de senha para usuários logados:
   - incluído botão direto no topo para acessar `ChangePassword`.

10. Tradução da tela de troca de senha:
   - títulos, labels, validações e mensagens ajustadas para português.

11. Menu de gerenciamento de conta melhorado:
   - layout em português;
   - visual mais moderno com ícones, destaque do item ativo e estilo mais limpo.

---

## 6) Interface e experiência do usuário
Principais pontos de UX:
- layout com sidebar para usuários autenticados;
- navegação por perfil (itens aparecem conforme role);
- botão de alternância de tema (claro/escuro) com persistência em `localStorage`;
- área de conta com menu mais amigável em português.

---

## 7) Fluxo de autenticação e identidade
Resumo do ciclo:
1. Usuário registra ou é criado por administrador.
2. Identity valida credenciais e aplica roles.
3. A role determina menus e permissões.
4. Usuário pode trocar senha na área de conta.
5. Ações relevantes ficam registradas na auditoria.

---

## 8) Estrutura principal de pastas
- `Controllers/`: regras de negócio e fluxos MVC.
- `Views/`: telas Razor.
- `Areas/Identity/`: páginas de autenticação e gerenciamento de conta.
- `Models/`: entidades de domínio.
- `Data/`: contextos e migrations.
- `Services/`: serviços de apoio, como auditoria.
- `wwwroot/`: CSS, JS e assets.

---

## 9) Como executar rapidamente
1. Ajustar a connection string em `appsettings.json` (se necessário).
2. Executar o projeto (`dotnet run` ou via Visual Studio).
3. O sistema aplica migrations no startup.
4. Entrar com:
   - usuário: `admin@clinica.com`
   - senha: `Admin@123`
5. A partir do painel de administração, criar os demais gerentes.

---

## 10) Observações finais
- O sistema já está com base sólida de permissões por perfil.
- Foi reforçada a consistência entre dados de domínio e Identity.
- A usabilidade foi melhorada com foco em clareza visual e idioma português.
- A trilha de auditoria ajuda em rastreabilidade e governança das ações.

