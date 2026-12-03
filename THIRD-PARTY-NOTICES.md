# License scope and third-party notices

The [MIT license](LICENSE) applies to the original toolkit code and technical documentation. The JG emblem and banner in `assets/` are the author's brand assets and are excluded from that grant.

NuGet restores these packages under their respective licenses. Their code and binaries are not included in the repository.

| Package | Publisher or upstream source |
| --- | --- |
| Microsoft.CrmSdk.CoreAssemblies | [NuGet package and Microsoft license](https://www.nuget.org/packages/Microsoft.CrmSdk.CoreAssemblies/9.0.2.60) |
| Microsoft.NETFramework.ReferenceAssemblies | [NuGet package and Microsoft license](https://www.nuget.org/packages/Microsoft.NETFramework.ReferenceAssemblies/1.0.3) |
| Microsoft.NET.Test.Sdk | [NuGet package and license](https://www.nuget.org/packages/Microsoft.NET.Test.Sdk/17.11.1) |
| Moq | [NuGet package and license](https://www.nuget.org/packages/Moq/4.20.72) |
| xunit and xunit.runner.visualstudio | [xUnit project](https://github.com/xunit) and the license associated with each NuGet package |

The workflow uses GitHub's [checkout](https://github.com/actions/checkout) and [setup-dotnet](https://github.com/actions/setup-dotnet) actions at pinned commits. Dynamics 365, Dataverse and Power Platform are used descriptively.
