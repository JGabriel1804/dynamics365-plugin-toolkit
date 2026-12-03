![JG Engineering Solutions](assets/banner.svg)

# Dynamics 365 Plugin Toolkit

[Leia em português](README.pt-BR.md)

An educational C# project for Dynamics 365 CRM and Microsoft Dataverse. It models a fictional proposal approval process and shows how to choose a pipeline stage, isolate business rules and control side effects. It uses the official `Microsoft.CrmSdk.CoreAssemblies` package, targets .NET Framework 4.8 for the plug-in assembly, and uses xUnit and Moq for offline tests.

```mermaid
flowchart LR
    Event["Dataverse event"] --> Plugin["IPlugin: pipeline stage"]
    Plugin --> Model["Target and PreImage"]
    Plugin --> Rules["Proposal rules and approval service"]
    Rules --> Read["Reviewer repository"]
    Plugin --> Write["Approval repository"]
    Read --> SDK["IOrganizationService"]
    Write --> SDK
    Tests["xUnit tests with SDK mocks"] -.-> Rules
    Tests -.-> Plugin
```

## Project layout

```text
Dynamics365.PluginToolkit.sln
src/Dynamics365.PluginToolkit/
├── Constants/       # Logical names and pipeline stages
├── Models/          # Approval states, business errors, and change snapshots
├── Plugins/         # Dataverse event adapters
├── Repositories/    # SDK queries and writes
└── Services/        # Proposal validation and approval rules
tests/Dynamics365.PluginToolkit.Tests/
```

## Walk through the examples

| Step | Scenario | What to explain in an interview |
| --- | --- | --- |
| 1. `ValidateProposalPlugin` | Synchronous `Create` / PreValidation | Reject a blank title, a missing or nonpositive amount, or a starting Choice other than Draft. Early rejection typically avoids the main transaction for a top-level request. Nested PreValidation can already be in a transaction. |
| 2. `PrepareProposalPlugin` | Synchronous `Create` / PreOperation | Trim the title and set Draft on the same `Target`. Dataverse persists those fields with the original operation. No additional update call is needed. |
| 3. `PrepareProposalPlugin` | Synchronous `Update` / PreOperation | Read the old Choice from `Before` and overlay the fields present in `Target`. An explicit null means a cleared field. Validate the transition and confirm eligibility before saving an approval. |
| 4. `RecordApprovalPlugin` | Synchronous `Update` / PostOperation | React to Submitted → Approved and upsert an approval record in a separate table. The synchronous step participates in the transaction, so a failure surfaces to the caller and can roll back the approval. |

Draft can move to Submitted. Submitted can move to Approved or Rejected. Approved and Rejected are terminal in this workflow. Resending the current status has no transition side effect. The status is a custom Choice with explicit numeric values, separate from Dataverse's built-in status fields.

The approval service depends on `IReviewerRepository`. Its Dataverse adapter issues one `QueryExpression` with `TopCount = 1`, a narrow projection and filters for the assigned and enabled reviewer. A `LinkEntity` inner join requires an enabled department. The reviewer lookup models eligibility, while Dataverse security controls who can execute the update. The sample leaves caller-specific approval authorization and editing restrictions outside its scope.

The PostOperation step never updates the source proposal. A record-specific marker in `SharedVariables` guards the current execution and its ancestors, leaving unrelated proposals eligible even at greater depth. The approval's alternate key prevents duplicate rows on replay through an upsert. Replays can still issue an update on the approval row. This is a current approval record, rather than an append-only audit trail. Traces include pipeline metadata and correlation IDs, and unexpected errors return a safe message. Business rejections are surfaced as `InvalidPluginExecutionException`.

## Build and test locally

**Validation status:** compiled and tested locally with simulated SDK services. No real Dataverse environment has been used.

Use Windows with the .NET 8 SDK and the .NET Framework 4.8 runtime or later compatible 4.x runtime. NuGet supplies the framework reference assemblies and SDK packages. The commands require access to NuGet and do not require a Dataverse connection.

```sh
dotnet restore
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
```

The tests cover service rules, the stage adapters with mocked SDK services, the generated query and join, the alternate key on the upsert, and re-entry isolation. They validate the application's behavior and SDK request construction. Actual query execution, Choice metadata, permissions, transaction rollback, context propagation, and key activation need a Dataverse sandbox.

## Sandbox setup

Create an unmanaged solution with publisher prefix `dpt`. Use standard Dataverse tables and confirm logical names after creation.

| Table | Custom fields |
| --- | --- |
| `dpt_proposal` | `dpt_name` (primary text), `dpt_amount` (Currency), `dpt_approvalstatus` (Choice), `dpt_reviewerid` (lookup to `dpt_reviewer`) |
| `dpt_reviewer` | `dpt_enabled` (Yes/No), `dpt_departmentid` (lookup to `dpt_department`), primary ID `dpt_reviewerid` |
| `dpt_department` | `dpt_enabled` (Yes/No), primary ID `dpt_departmentid` |
| `dpt_approval` | `dpt_name` (primary text), `dpt_proposalid` (lookup to `dpt_proposal`), `dpt_approvalkey` (text, length 32, active alternate key) |

Set Choice values to Draft = `100000000`, Submitted = `100000001`, Approved = `100000002`, Rejected = `100000003`. Initialize existing demo proposal rows to a valid status before exercising updates. Wait for the alternate key to become Active before testing the PostOperation step.

For assembly registration through the Plug-in Registration Tool, use a locally generated strong-name key (for example, `sn.exe -k toolkit.snk` from a Visual Studio Developer Command Prompt). The normal build is unsigned. Keep the key private and run the following from the repository root, replacing the path with your local key.

```powershell
dotnet build src/Dynamics365.PluginToolkit -c Release -p:SignAssembly=true "-p:AssemblyOriginatorKeyFile=C:/path/to/toolkit.snk"
```

Register only `Dynamics365.PluginToolkit.dll` from `src/Dynamics365.PluginToolkit/bin/Release/net48/` in sandbox isolation. Register these four synchronous steps on `dpt_proposal`, using the calling user by default.

| Type | Message | Stage | Filtering attributes | PreImage alias and columns |
| --- | --- | --- | --- | --- |
| `ValidateProposalPlugin` | Create | PreValidation (10) | — | — |
| `PrepareProposalPlugin` | Create | PreOperation (20) | — | — |
| `PrepareProposalPlugin` | Update | PreOperation (20) | `dpt_approvalstatus,dpt_amount` | `Before` · `dpt_approvalstatus,dpt_amount,dpt_reviewerid` |
| `RecordApprovalPlugin` | Update | PostOperation (40) | `dpt_approvalstatus` | `Before` · `dpt_approvalstatus` |

With fictional data, try an invalid draft, a valid draft with surrounding whitespace, a skipped transition, approval with a disabled department, and a valid approval. Resend Approved and verify that exactly one approval row exists. Confirm that the execution user can read the reviewer and department and has the privileges required for approval row create/update and lookup association. Test failure and rollback deliberately in sandbox, and inspect traces when troubleshooting. No solution export, connection configuration, or corporate data is included.

## A five-minute demo

1. Run the offline tests and open `PrepareProposalPlugin` in the editor.
2. Explain how a changed field in `Target` takes precedence over `Before`, even when the changed value is null.
3. Follow the approval check through the repository and inspect the inner join in `DataverseReviewerRepository`.
4. Show how a record-scoped guard and an alternate key solve different problems: nested re-entry and duplicate rows.
5. In a sandbox walkthrough, demonstrate a blocked approval and then an approval that writes exactly one approval row.

The [CI workflow](.github/workflows/ci.yml) runs the same build and tests on a Windows runner. The [successful hosted run](https://github.com/JGabriel1804/dynamics365-plugin-toolkit/actions/runs/47200419924) compiled the library and passed all 23 offline tests. Deployment and validation in a real Dataverse environment are still pending.

[Professional portfolio](https://portfolio-profissional-alpha-five.vercel.app/) · [LinkedIn](https://www.linkedin.com/in/jo%C3%A3ogabrielsouza1804/)

## References

- [Supported Dataverse customizations and framework targets](https://learn.microsoft.com/en-us/power-apps/developer/data-platform/supported-customizations)
- [Plug-in registration, pipeline stages, and entity images](https://learn.microsoft.com/en-us/power-apps/developer/data-platform/register-plug-in)
- [Join tables with QueryExpression and LinkEntity](https://learn.microsoft.com/en-us/power-apps/developer/data-platform/org-service/queryexpression/join-tables)
- [Use Upsert to create or update a row](https://learn.microsoft.com/en-us/power-apps/developer/data-platform/use-upsert-insert-update-record)

[MIT license](LICENSE) for the original code · [Third-party notices and brand asset scope](THIRD-PARTY-NOTICES.md)
