# 📊 Executive Report: Orchard CMS 1.x Upgrade from .NET Framework 4.8 to .NET 10 (Iteration 6)  

> ⚠️ **Post-upgrade build failed.** The upgraded code does not build: the post-upgrade verification build failed (see post-upgrade-verification.log). Fix the build errors before you validate or merge the pull request.

> ⚠ **Baseline build skipped.** The solution contains .NET Framework projects, which build and run their tests only on Windows and cannot be built in the Linux upgrade container, so the original code was not built or tested before the upgrade. The original code was not confirmed to build or pass its tests before the upgrade, so a build or test failure after the upgrade may already have existed. To tell the two apart, build and test the original code on Windows.

  
## 1. 🧭 Executive Summary  
  
Orchard CMS 1.x has 89 C# projects, about 3,760 `.cs` files and 876 Razor views. This iteration moved it from .NET Framework 4.8 / ASP.NET MVC 5 to `net10.0` / ASP.NET Core MVC as a real port. It did not use System.Web stubs, SystemWebAdapters or assembly patching, which were the approaches rejected in earlier iterations. Microsoft Upgrade Assistant ran over all 89 projects first. It could not load 74 of them on Linux because `Microsoft.WebApplication.targets` is missing, so Kiro CLI regenerated every project file as SDK-style and ported the code by hand.  
  
**Outcome: partial. The solution does not build with zero errors yet.**  
- ✅ All 89 projects now target .NET 10. 87 use `net10.0` and 2 libraries use `net10.0;netstandard2.0`. No `packages.config` files remain.  
- ✅ 42 of the 88 projects in `Orchard.sln` compile. They include the Orchard.Framework core, Orchard.Core, WarmupStarter, NHibernate.Linq, and first-layer modules such as Packaging, Lucene, Azure, Email, Rules, Workflows, Scripting and Media.  
- ❌ The last full solution build reported **132 errors in 6 projects**: Orchard.Framework.Tests 105, Orchard.Profile 12, Tools/Orchard 7, Orchard.Azure.Tests 5, Orchard.Themes 2 and Orchard.Users 1.  
- ⏸️ 40 more projects were not compiled because a project they depend on failed. These include Orchard.Web, Roles, Setup, Blogs, Layouts, OpenId and most test projects. Their own error counts are not known yet.  
- ⚠️ No tests have run. The original code could not be built or tested on Linux before the upgrade, so the "before" test inventory is empty (0 test cases).  
- ℹ️ `progress.json` reports `code_upgrade: success`. That only means the upgrade step finished. It does not mean the build is clean.  
  
## 2. 🏗️ Application Changes  
  
- 🔁 **Web stack:** System.Web / MVC 5 was replaced by ASP.NET Core MVC.  
  - Routing uses `IRouter`: `UseMvc` with endpoint routing turned off.  
  - Request handling uses the core `HttpContext`, and HTML output uses `IHtmlContent`.  
- 🧩 **Project files:** all 89 csproj were regenerated as SDK-style.  
  - A shared `Directory.Build.props` was added.  
  - Modules, Core and Themes write their output to `bin\`, so Orchard's module loader still finds them.  
- 🎯 **Target frameworks:**  
  - Orchard.Framework and Orchard.WarmupStarter target only `net10.0`, because they reference the ASP.NET Core shared framework.  
  - NHibernate.Linq and MSBuild.Orchard.Tasks keep `net10.0;netstandard2.0`.  
- 🔌 **OWIN pipeline:** each tenant (shell) now gets its own ASP.NET Core `IApplicationBuilder` pipeline.  
- 🚦 **Warmup:** WarmupStarter was rewritten as ASP.NET Core middleware.  
- 🔐 **Authentication:** Forms authentication was replaced by cookie authentication, with a per-tenant cookie path. Password hashing (PBKDF2) stays compatible with existing hashes.  
- ⚙️ **Configuration:** `OrchardConfiguration` reads `IConfiguration` (appsettings / environment variables) first and falls back to `ConfigurationManager`.  
- 🗑️ **Removed because nothing used them or they have no .NET 10 equivalent:** WCF host integration, the Web API pipeline, WebForms view types, the persisted BinaryFormatter config cache, and the solution-level NuGet install.  
  
## 3. 🛠️ Tools Used  
  
- 🧰 **.NET SDK 10.0.404:** restore, build and SDK-style project evaluation.  
- 🪄 **Microsoft .NET Upgrade Assistant 1.0.518.26217:** ran in-place upgrades to `net10.0` over all 89 projects.  
  - 74 projects failed to load (`InvalidProjectFileException`: `Microsoft.WebApplication.targets` not found on Linux).  
  - The steps that did run reported 254 succeeded and 0 failed.  
- 🤖 **Kiro CLI 2.35.1, model Claude Opus 5.5 (`claude-opus-5.5`):** did the automated build fixing, code porting and report generation.  
  - It used the 34-document migration knowledge base in `/app/knowledge`.  
  - It succeeded on the first attempt.  
- 🐍 **Python helper script `/tmp/migrate.py`:** applied idempotent bulk rewrites across modules (using statements, type renames, request APIs, TagBuilder and route patterns).  
- 📦 **Main replacement packages:** Autofac 4.9.4, Autofac.Configuration 4.1.0, Microsoft.CodeAnalysis.CSharp / Scripting 4.14.0, NuGet.Packaging / NuGet.Protocol 6.14.3, Lucene.Net 4.8.0-beta00017, Azure.Storage.Blobs 12.24.0, Microsoft.Data.SqlClient 7.1.2, NHibernate.Caches.CoreMemoryCache, SkiaSharp 3.119.4, NUnit 3.14 and Moq 4.20.72.  
  
## 4. ✍️ Code Changes  
  
📈 **Scope:** 812 files changed (6,369 lines added, 32,199 removed). This includes 89 csproj rewritten, 632 `.cs` files edited, 120 files deleted and 32 files added. Most of the removed lines come from the old verbose csproj files and `packages.config`.  
  
- 🧭 **Routing:**  
  - New `MvcRoute`, `OrchardRouteCollection` and `OrchardRouting` types.  
  - HubRoute, ShellRoute, RoutePublisher and AliasRoute were ported to `IRouter`.  
- 🖼️ **Views:**  
  - `ThemeAwareViewEngine` and `LayoutAwareViewEngine` now run on `IRazorViewEngine`.  
  - `WebViewPage` is now based on `RazorPage<TModel>`.  
  - Views are compiled at runtime.  
- 🧱 **MVC compatibility helpers (new files in Orchard.Framework):**  
  - Request extensions, `ControllerModelExtensions` (synchronous `TryUpdateModel`, `GetValueProvider`, `AntiForgeryToken`) and `TagBuilderExtensions`.  
  - `ViewContextFactory`, `DictionaryValueProvider<T>`, `IsValidField` and `IFormCollection.Get` / `ToValueProvider`.  
- 🏭 **Controllers and filters:**  
  - `OrchardControllerFactory` is now an `IControllerActivator`.  
  - `OrchardFilterProvider` adds the tenant (shell) filters ahead of the MVC filters.  
  - Area names are set by `OrchardControllerAreaConvention`.  
  - The Users module's authentication redirect now uses `IAlwaysRunResultFilter`.  
- ⚡ **Dynamic module compilation:** `RoslynAssemblyBuilder` replaces BuildManager, and the project parser now understands SDK-style csproj.  
- 📦 **Packaging:** ported to NuGet.Packaging/Protocol v6. The WCF Data Services gallery client was replaced with an `HttpClient` Atom feed parser.  
- ☁️ **Azure:** `AzureFileSystem` was rewritten for `Azure.Storage.Blobs` v12 (`BlobContainerClient`, hierarchical listing). Settings are read from app configuration, replacing `CloudConfigurationManager`.  
- 🧮 **C# scripting:** the Mono.CSharp evaluator was replaced by Roslyn `CSharpScript`, which keeps script state between calls.  
- 💎 **Ruby scripting (Scripting.Dlr):** IronRuby 1.1.3 is kept as a .NET Framework-only package (warning NU1701 suppressed). It has no .NET 10 build.  
- ✉️ **Email:** the `system.net/mailSettings` section was replaced by a new `Smtp` configuration section (`SmtpConfiguration`).  
- 👤 **Users:** added `MembershipCreateStatus` and `MembershipPasswordFormat` enums and `PasswordCrypto`, which replace `System.Web.Security` and `System.Web.Helpers`.  
- #️⃣ **Stable hashing:** added `GetStableHashCode()`, so media profile folder names do not change. .NET 10 randomizes `string.GetHashCode()` per process.  
- 🔍 **Search:** Lucene was ported to 4.8. Existing indexes must be rebuilt.  
- 🗄️ **Data:** SQL Server now uses `Microsoft.Data.SqlClient`, and the NHibernate config cache is kept in memory only.  
  
## 5. ⏱️ Time Savings Estimate  
  
- 🧮 **Basis:** 89 projects, about 630 C# files hand-ported to new APIs, about 30 new framework adapter types, and replacements for 10 or more third-party libraries (NuGet v1, Lucene 3, WindowsAzure.Storage, Mono.CSharp, WCF Data Services and others).  
- 👩‍💻 **Manual effort for the work done so far:** about **8–12 engineer-weeks** for a senior .NET engineer who knows Orchard's internals.  
- 🤖 **Automated run:** about **1 hour 45 minutes** of wall-clock time (23:00 to 00:45 UTC), plus review time.  
- 💰 **Estimated saving:** about **300–450 engineer-hours** so far, roughly 90% or more of the effort for this part of the migration.  
- 📌 **Caveat:** these are judgement-based estimates. Finishing the port (the 46 remaining projects, tests and runtime validation) still needs a lot of further effort, automated or manual.  
  
## 6. 🚀 Next Steps  
  
### ✅ Validation  
- 🧱 Fix the 132 remaining compile errors:  
  - Orchard.Framework.Tests: replace System.Web mocks with `DefaultHttpContext`.  
  - Orchard.Themes: `ISession` indexer.  
  - Orchard.Users: `Url.Action` parameter name.  
  - Orchard.Azure.Tests: Blobs v12 test helpers.  
  - Orchard.Profile: SpecFlow. Plan to replace it with Reqnroll.  
  - Tools/Orchard: replace the `ApplicationHost`/Remoting command host.  
- 🔄 Rebuild to reveal errors in the 40 dependent projects that were blocked. Expected hard ones: OpenId (OWIN/ADAL), Glimpse, MediaProcessing (ImageResizer to SkiaSharp), Localization, OutputCache, Layouts and Taxonomies.  
- 🌐 Create `Orchard.Web/Program.cs` and `appsettings.json` with `AddOrchardMvc`, the Orchard host starter and `UseOrchardRoutes`. Remove `Global.asax`.  
- 🧪 Run `dotnet test` on every test project and record any failures. Do not delete or weaken tests.  
  - SqlCe has no .NET 10 provider, so tests that use it need SQLite or another substitute database.  
- 📋 Add `Orchard.Messaging.Tests.csproj` to `Orchard.sln`. It exists on disk but is not in the solution, so solution builds skip it.  
- 🖥️ Smoke-test at runtime: setup wizard, sign-in and sign-out, theme rendering, module loading and dynamic compilation, media upload and Lucene indexing.  
  - Razor views are only checked at runtime, because they use runtime compilation.  
  
### 🔧 Improvements  
- 🛡️ Upgrade vulnerable packages: `System.Security.Cryptography.Pkcs` 10.0.0 (NU1902/NU1903) and `Microsoft.Build.Utilities.Core` 17.14.8 (NU1903). Then run `dotnet list package --vulnerable` again.  
- 🧹 Reduce the 65 warnings, mainly CA2263, CS8073, CS0672 (obsolete `InitializeLifetimeService`), SYSLIB0014 (`WebRequest`), SYSLIB0051 and SYSLIB0045 (crypto factory methods), and NU1510 (redundant package references).  
- 💎 Decide whether to keep IronRuby, which only works on .NET Framework, or retire the Ruby scripting feature.  
- 📝 Document the breaking changes for operators:  
  - The Autofac XML config schema changed.  
  - The SMTP settings moved to the `Smtp` configuration section.  
  - Lucene indexes must be rebuilt.  
  - The auth cookie is still named `.ASPXAUTH`.  
  - SqlCe is not supported.  
- ⚡ Later: switch to endpoint routing, make shape rendering async (it currently blocks on async calls), and restore DisplayName localization.

## Verification results

Copied from this iteration's report.json, progress.json and runtime-validation.log after the final build. This section is not written by the AI.

- ⏭️ Initial build of the original code: SKIPPED (The solution contains .NET Framework projects, which build and run their tests only on Windows and cannot be built in the Linux upgrade container, so the original code was not built or tested before the upgrade.)
- 🛠️ Post-upgrade verification build: FAILURE
- 🧩 Remaining build errors to fix by hand: 132 distinct errors in 6 projects (CS0246 ×74, CS0234 ×43, CS0535 ×10, CS0021 ×2, CS0538 ×1, CS0738 ×1, CS1739 ×1; see post-upgrade-verification.log)
  - APIs the target framework does not provide, so the code that uses them must be migrated:
    - `System.Web.Routing` ×17 in `src/Orchard.Tests/Orchard.Framework.Tests.csproj`
    - `System.Web.Mvc` ×15 in `src/Orchard.Tests/Orchard.Framework.Tests.csproj`
    - `HttpContextBase` ×14 in `src/Orchard.Tests/Orchard.Framework.Tests.csproj`
    - `Controller` ×11 in `src/Orchard.Tests/Orchard.Framework.Tests.csproj`
    - `ActionResult` ×6 in `src/Orchard.Tests/Orchard.Framework.Tests.csproj`
    - `TechTalk` ×4 in `src/Orchard.Profile/Orchard.Profile.csproj`
    - `Autofac.Integration` ×3 in `src/Orchard.Tests/Orchard.Framework.Tests.csproj`
    - `ControllerBase` ×3 in `src/Orchard.Tests/Orchard.Framework.Tests.csproj`
    - `HttpRequestBase` ×3 in `src/Orchard.Tests/Orchard.Framework.Tests.csproj`
    - `RouteCollection` ×3 in `src/Orchard.Tests/Orchard.Framework.Tests.csproj`
    - `CloudStorageAccount` ×2 in `src/Orchard.Azure.Tests/Orchard.Azure.Tests.csproj`
    - `HttpResponseBase` ×2 in `src/Orchard.Tests/Orchard.Framework.Tests.csproj`
    - `IContainerProvider` ×2 in `src/Orchard.Tests/Orchard.Framework.Tests.csproj`
    - `IRegisteredObject` ×2 in `src/Tools/Orchard/Orchard.csproj`
    - `Microsoft.WindowsAzure` ×2 in `src/Orchard.Azure.Tests/Orchard.Azure.Tests.csproj`
    - `RequestContext` ×2 in `src/Orchard.Tests/Orchard.Framework.Tests.csproj`
    - `RouteData` ×2 in `src/Orchard.Tests/Orchard.Framework.Tests.csproj`
    - `System.Web.Hosting` ×2 in `src/Tools/Orchard/Orchard.csproj`
    - `When` ×2 in `src/Orchard.Profile/Orchard.Profile.csproj`
    - `WhenAttribute` ×2 in `src/Orchard.Profile/Orchard.Profile.csproj`
    - `ActionExecutedContext` ×1 in `src/Orchard.Tests/Orchard.Framework.Tests.csproj`
    - `AuthorizationContext` ×1 in `src/Orchard.Tests/Orchard.Framework.Tests.csproj`
    - `Binding` ×1 in `src/Orchard.Profile/Orchard.Profile.csproj`
    - `BindingAttribute` ×1 in `src/Orchard.Profile/Orchard.Profile.csproj`
    - `CloudBlobDirectory` ×1 in `src/Orchard.Azure.Tests/Orchard.Azure.Tests.csproj`
    - ... and 13 more
  - Errors by the project they are in:
    - `src/Orchard.Tests/Orchard.Framework.Tests.csproj`: 105 (CS0246 ×57, CS0234 ×37, CS0535 ×10, CS0738 ×1)
    - `src/Orchard.Profile/Orchard.Profile.csproj`: 12 (CS0246 ×12)
    - `src/Tools/Orchard/Orchard.csproj`: 7 (CS0234 ×4, CS0246 ×2, CS0538 ×1)
    - `src/Orchard.Azure.Tests/Orchard.Azure.Tests.csproj`: 5 (CS0246 ×3, CS0234 ×2)
    - `src/Orchard.Web/Modules/Orchard.Themes/Orchard.Themes.csproj`: 2 (CS0021 ×2)
    - `src/Orchard.Web/Modules/Orchard.Users/Orchard.Users.csproj`: 1 (CS1739 ×1)
- ⏱️ Transformation duration: 119 minute(s)
- ⏳ Estimated time saved: 0 minute(s)

## Kiro credit usage

💳 Kiro CLI credits used: 503.27  
Includes 1.15 for job setup (startup smoke test and knowledge-base indexing).  
