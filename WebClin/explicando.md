# WebClin explicado de forma simples

## Visão geral
Este sistema foi melhorado para ficar mais seguro, mais organizado e mais fácil de usar no dia a dia da clínica.  
A ideia principal foi: **cada pessoa vê só o que precisa**, **os dados ficam consistentes** e **as ações importantes ficam registradas**.

Mesmo para quem não programa, dá para imaginar assim:
- o sistema é como uma empresa com setores;
- cada setor tem permissões diferentes;
- tudo o que acontece de importante é anotado em um “livro de ocorrências” (auditoria).

---

## O que fizemos, etapa por etapa, e por quê

## 1) Corrigimos o problema de recadastro de profissional
**Problema:** quando um médico era excluído, depois não dava para cadastrar de novo com o mesmo e-mail.  
**Por que acontecia:** o cadastro principal era removido, mas o “usuário de login” ainda ficava guardado no sistema de autenticação.  
**O que foi feito:** ao excluir o profissional, agora também excluímos o usuário de login vinculado.  
**Resultado:** o e-mail fica realmente liberado para novo cadastro.

Comentário de programação:
- isso é comum quando existem dois conjuntos de dados relacionados;
- se apagar só um lado e esquecer o outro, sobra “registro órfão”.

---

## 2) Padronizamos o campo de etnia dos pacientes
**Problema:** o banco esperava número inteiro, mas o campo permitia entrada livre.  
**O que foi feito:** transformamos em lista de seleção com opções fixas:
- 1 Branco
- 2 Preto
- 3 Pardo
- 4 Indígena
- 5 Amarelo

Também foi adicionada validação para impedir valores inválidos.  
**Resultado:** evita erro de gravação e melhora a qualidade dos dados.

Comentário de programação:
- quando o sistema aceita apenas valores definidos, usamos lista fechada + validação;
- isso reduz erros humanos e facilita relatórios no futuro.

---

## 3) Mostramos quem cadastrou o paciente
**Necessidade:** no detalhe do paciente, era importante saber qual profissional criou o vínculo inicial.  
**O que foi feito:** passamos a buscar o primeiro vínculo do paciente com profissional e exibir o nome.  
**Resultado:** melhora rastreabilidade e responsabilidade do atendimento.

---

## 4) Organizamos os botões da tela inicial
**Problema:** botões estavam desorganizados visualmente.  
**O que foi feito:** alinhamos e padronizamos a ordem na interface (`Tema`, `Registrar`, `Entrar`).  
**Resultado:** tela mais clara e experiência melhor para o usuário.

Comentário de programação:
- organização visual também é parte da qualidade do sistema;
- pequenas melhorias de layout reduzem confusão no uso diário.

---

## 5) Limpamos mensagens técnicas desnecessárias no login e registro
**Problema:** apareciam mensagens sobre autenticação externa não configurada, que só confundiam o usuário final.  
**O que foi feito:** essas mensagens só aparecem se realmente houver login externo configurado.  
**Resultado:** telas mais limpas e mais profissionais.

---

## 6) Melhoramos a criação de gerentes
**Necessidade:** quando o Gerente Geral cria Gerente Médico ou Nutricionista, eles já precisam conseguir entrar no sistema.  
**O que foi feito:** o sistema passou a gerar senha temporária automática no momento da criação.  
**Resultado:** o gerente criado já recebe acesso sem depender de processo manual.

Comentário de programação:
- a senha foi gerada com regras de segurança (maiúscula, minúscula, número e símbolo);
- isso reduz risco de senhas fracas.

---

## 7) Permitimos excluir gerentes criados
**Necessidade:** o Gerente Geral precisava gerenciar o ciclo completo (inclusive remoção).  
**O que foi feito:** criamos opção para excluir gerentes setoriais com validações de segurança.  
**Resultado:** administração mais completa e controlada.

---

## 8) Permitimos redefinir/trocar senha
Foram feitos dois pontos importantes:
- o próprio gerente pode trocar a senha pela área da conta;
- o Gerente Geral pode redefinir senha de gerentes quando necessário.

**Resultado:** mais autonomia e menos bloqueio operacional.

---

## 9) Traduzimos telas para português
**Necessidade:** deixar o sistema mais natural para o público da clínica.  
**O que foi feito:** traduzimos textos da troca de senha e itens do menu de gerenciamento de conta.  
**Resultado:** comunicação mais clara para usuários não técnicos.

---

## 10) Deixamos o menu mais bonito e moderno
**O que foi feito:** melhoria visual com ícones, destaque do item ativo, melhor espaçamento e organização do menu de conta.  
**Resultado:** navegação mais agradável e com cara de produto profissional.

---

## 11) Reforçamos a auditoria (rastreabilidade)
A auditoria registra ações como criar, editar, excluir, vincular e migrar.  
Ela guarda informações como:
- quem fez;
- quando fez (UTC);
- em qual entidade;
- detalhes da ação;
- IP e user-agent (informações técnicas de origem).

**Resultado:** histórico confiável para gestão, controle e análise de incidentes.

Comentário de programação:
- auditoria é como “caixa-preta” do sistema;
- ajuda muito em suporte, segurança e governança.

---

## Explicação simples do funcionamento geral da aplicação
1. A pessoa entra com usuário e senha.  
2. O sistema identifica o perfil dela (role).  
3. Com base nesse perfil, libera apenas os menus e ações permitidas.  
4. Ao criar/editar/excluir dados, o sistema valida regras para manter consistência.  
5. Ações importantes são registradas na auditoria.

Em resumo:  
**controle de acesso + validação de dados + histórico de ações = sistema mais seguro e confiável**.

---

## Conclusão para apresentar a alguém
Você pode explicar assim, de forma direta:

> “Nós evoluímos o WebClin para resolver problemas reais de operação da clínica: corrigimos falhas de cadastro, padronizamos dados, melhoramos segurança de acesso por perfil, criamos fluxo de senha para gerentes, traduzimos e organizamos a interface e implementamos rastreabilidade das ações. Com isso, o sistema ficou mais estável, mais seguro e mais fácil de usar.”

