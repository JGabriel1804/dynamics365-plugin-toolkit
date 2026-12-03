![JG Engineering Solutions](assets/banner.svg)

# Dynamics 365 Plugin Toolkit

[Read in English](README.md)

Projeto educacional em C# para Dynamics 365 CRM e Microsoft Dataverse. O cenário fictício de aprovação de propostas demonstra escolha de estágio do pipeline, separação de regras e controle de efeitos colaterais. A biblioteca usa `Microsoft.CrmSdk.CoreAssemblies` e compila para .NET Framework 4.8. Os testes locais usam xUnit e Moq.

```mermaid
flowchart LR
    Event["Evento do Dataverse"] --> Plugin["IPlugin: estágio do pipeline"]
    Plugin --> Model["Target e PreImage"]
    Plugin --> Rules["Regras e serviço de aprovação"]
    Rules --> Read["Repositório de revisores"]
    Plugin --> Write["Repositório de aprovações"]
    Read --> SDK["IOrganizationService"]
    Write --> SDK
    Tests["Testes xUnit com simulações do SDK"] -.-> Rules
    Tests -.-> Plugin
```

## Estrutura

```text
Dynamics365.PluginToolkit.sln
src/Dynamics365.PluginToolkit/
├── Constants/       # Nomes lógicos e estágios do pipeline
├── Models/          # Estados, erros de negócio e dados da alteração
├── Plugins/         # Adaptadores de eventos do Dataverse
├── Repositories/    # Consultas e gravações com o SDK
└── Services/        # Regras de validação e aprovação
tests/Dynamics365.PluginToolkit.Tests/
```

## Como apresentar os exemplos

| Etapa | Cenário | Ponto para explicar na entrevista |
| --- | --- | --- |
| 1. `ValidateProposalPlugin` | `Create` síncrono em PreValidation | Rejeita título em branco, valor ausente ou não positivo e status inicial diferente de Rascunho. Em uma operação de primeiro nível, a validação normalmente antecede a transação principal. Uma execução aninhada pode já estar em uma transação. |
| 2. `PrepareProposalPlugin` | `Create` síncrono em PreOperation | Limpa os espaços nas extremidades do título e define Rascunho no próprio `Target`. O Dataverse grava os campos na operação original, sem outra chamada de atualização. |
| 3. `PrepareProposalPlugin` | `Update` síncrono em PreOperation | Compara a Choice anterior em `Before` com a solicitação no `Target`. Um nulo explícito representa campo limpo. Valida a transição e a elegibilidade antes de gravar a aprovação. |
| 4. `RecordApprovalPlugin` | `Update` síncrono em PostOperation | Em Enviada → Aprovada, grava a aprovação em uma tabela separada com upsert. Como o passo é síncrono, uma falha chega ao usuário e pode reverter a aprovação. |

Rascunho pode avançar para Enviada. Enviada pode avançar para Aprovada ou Rejeitada. Aprovada e Rejeitada são estados finais neste fluxo. Reenviar o mesmo status não produz efeito de transição. O status é uma Choice personalizada com valores numéricos explícitos e independente dos campos padrão de status do Dataverse.

O serviço depende de `IReviewerRepository`. O adaptador usa uma `QueryExpression` com `TopCount = 1`, poucas colunas e filtros para localizar o revisor atribuído e habilitado. A junção interna com `LinkEntity` exige um departamento habilitado. O lookup modela a elegibilidade do revisor. As permissões para executar a atualização são controladas pelo Dataverse. Autorização específica do aprovador e bloqueio de edição após aprovação ficam fora do exemplo.

O PostOperation grava em outra tabela, evitando disparar um novo `Update` na proposta de origem. Um marcador por proposta em `SharedVariables` protege a execução atual e seus ancestrais, mantendo outras propostas elegíveis em chamadas aninhadas. O upsert por chave alternativa evita linhas duplicadas. Uma repetição ainda pode atualizar a linha de aprovação, que representa o registro atual. O tracing inclui metadados do pipeline e identificador de correlação. As falhas usam `InvalidPluginExecutionException`, com mensagem de negócio ou mensagem segura para erros inesperados.

## Compilação e testes locais

**Validação:** build e testes locais com serviços do SDK simulados. Ainda não houve validação em um ambiente Dataverse real.

Use Windows com SDK .NET 8 e runtime .NET Framework 4.8 ou um runtime 4.x posterior compatível. Os assemblies de referência e as bibliotecas do SDK são restaurados pelo NuGet. Os comandos não exigem conexão Dataverse.

```sh
dotnet restore
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
```

Os testes cobrem regras de serviço, execução dos adaptadores com SDK simulado, estrutura da consulta e da junção, chave alternativa no upsert e proteção contra reentrada. Execução real de consultas, metadados das Choices, permissões, rollback, propagação do contexto e ativação da chave devem ser verificados em sandbox.

## Preparação do sandbox

Crie uma solução não gerenciada com o prefixo `dpt`. Use tabelas padrão e confirme seus nomes lógicos.

| Tabela | Campos personalizados |
| --- | --- |
| `dpt_proposal` | `dpt_name` (texto primário), `dpt_amount` (Moeda), `dpt_approvalstatus` (Choice), `dpt_reviewerid` (lookup para `dpt_reviewer`) |
| `dpt_reviewer` | `dpt_enabled` (Sim/Não), `dpt_departmentid` (lookup para `dpt_department`), ID primário `dpt_reviewerid` |
| `dpt_department` | `dpt_enabled` (Sim/Não), ID primário `dpt_departmentid` |
| `dpt_approval` | `dpt_name` (texto primário), `dpt_proposalid` (lookup para `dpt_proposal`), `dpt_approvalkey` (texto de 32 caracteres, chave alternativa ativa) |

Configure os valores Rascunho = `100000000`, Enviada = `100000001`, Aprovada = `100000002`, Rejeitada = `100000003`. Inicialize propostas de teste já existentes com um status válido. Aguarde a ativação da chave antes de testar o PostOperation.

O build padrão é sem assinatura. Para registrar a DLL com o Plug-in Registration Tool, gere uma chave strong name local com `sn.exe -k toolkit.snk` no Developer Command Prompt do Visual Studio. Mantenha a chave privada e substitua o caminho pelo seu ao executar na raiz.

```powershell
dotnet build src/Dynamics365.PluginToolkit -c Release -p:SignAssembly=true "-p:AssemblyOriginatorKeyFile=C:/caminho/toolkit.snk"
```

Registre somente `Dynamics365.PluginToolkit.dll`, em `src/Dynamics365.PluginToolkit/bin/Release/net48/`, no modo sandbox. Adicione quatro passos síncronos em `dpt_proposal`, usando por padrão o usuário chamador.

| Classe | Mensagem | Estágio | Atributos de filtro | Alias e colunas da PreImage |
| --- | --- | --- | --- | --- |
| `ValidateProposalPlugin` | Create | PreValidation (10) | — | — |
| `PrepareProposalPlugin` | Create | PreOperation (20) | — | — |
| `PrepareProposalPlugin` | Update | PreOperation (20) | `dpt_approvalstatus,dpt_amount` | `Before` · `dpt_approvalstatus,dpt_amount,dpt_reviewerid` |
| `RecordApprovalPlugin` | Update | PostOperation (40) | `dpt_approvalstatus` | `Before` · `dpt_approvalstatus` |

Com dados fictícios, teste um rascunho inválido, um título com espaços extras, uma etapa pulada, uma tentativa com departamento desabilitado e uma aprovação válida. Reenvie Aprovada e confirme que existe apenas uma linha de aprovação. Verifique as permissões de leitura de revisor e departamento, criação e atualização da aprovação e associação do lookup. Para verificar o rollback, simule em sandbox uma falha na gravação da aprovação e consulte o tracing. O projeto não inclui exportação de solução, configuração de conexão nem dados corporativos.

## Demonstração em cinco minutos

1. Execute os testes locais e abra `PrepareProposalPlugin`.
2. Explique por que um campo presente no `Target` tem prioridade sobre `Before`, mesmo quando o usuário limpa o valor.
3. Acompanhe a validação da aprovação até a junção interna em `DataverseReviewerRepository`.
4. Mostre como o marcador por proposta trata a reentrada e a chave alternativa evita linhas duplicadas.
5. Em sandbox, demonstre uma aprovação bloqueada e outra que cria uma única linha de aprovação.

O [workflow de CI](.github/workflows/ci.yml) executa o mesmo build e os testes em Windows. A [execução hospedada bem-sucedida](https://github.com/JGabriel1804/dynamics365-plugin-toolkit/actions/runs/47200419924) compilou a biblioteca e aprovou os 23 testes offline. A instalação e a validação em Dataverse real continuam pendentes.

[Portfólio profissional](https://portfolio-profissional-alpha-five.vercel.app/) · [LinkedIn](https://www.linkedin.com/in/jo%C3%A3ogabrielsouza1804/)

## Referências

- [Supported Dataverse customizations and framework targets](https://learn.microsoft.com/en-us/power-apps/developer/data-platform/supported-customizations)
- [Plug-in registration, pipeline stages, and entity images](https://learn.microsoft.com/en-us/power-apps/developer/data-platform/register-plug-in)
- [Join tables with QueryExpression and LinkEntity](https://learn.microsoft.com/en-us/power-apps/developer/data-platform/org-service/queryexpression/join-tables)
- [Use Upsert to create or update a row](https://learn.microsoft.com/en-us/power-apps/developer/data-platform/use-upsert-insert-update-record)

[Licença MIT](LICENSE) para o código autoral · [Avisos de terceiros e escopo dos assets de marca](THIRD-PARTY-NOTICES.md)
