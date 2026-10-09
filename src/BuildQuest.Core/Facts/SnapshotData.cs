namespace BuildQuest.Core.Facts;

/// <summary>
/// 題材フォルダが無い PC 向けの控え。2026-10-09 に expense-accounting-system から読み取った値。
/// 手で直さず、tests の --dump-snapshot で作り直す。
/// </summary>
internal static class SnapshotData
{
    public static readonly IReadOnlyList<ProjectInfo> Projects =
    [
        new("ExpenseAccounting.App", "src", "WinExe", "net10.0-windows", 119, 45734,
            [], ["ExpenseAccounting.Core"]),
        new("ExpenseAccounting.Core", "src", "Library", "net10.0-windows", 104, 42813,
            ["Microsoft.Data.SqlClient 7.0.2", "Microsoft.Identity.Client 4.88.0"], []),
        new("ExpenseAccounting.DbSetup", "src", "Exe", "net10.0-windows", 3, 3336,
            [], ["ExpenseAccounting.Core"]),
        new("ExpenseAccounting.EdiRunner", "src", "Exe", "net10.0-windows", 1, 256,
            [], ["ExpenseAccounting.Core"]),
        new("ExpenseAccounting.Web", "src", "Exe", "net10.0-windows", 146, 26544,
            ["Microsoft.AspNetCore.Authentication.OpenIdConnect 10.0.0"], ["ExpenseAccounting.Core"]),
        new("ExpenseAccounting.Tests", "tests", "Library", "net10.0-windows", 25, 11433,
            ["coverlet.collector 6.0.4", "Microsoft.NET.Test.Sdk 17.14.1", "xunit 2.9.3", "xunit.runner.visualstudio 3.1.4", "Xunit.SkippableFact 1.5.85"], ["ExpenseAccounting.Core"]),
        new("ExpenseAccounting.Web.Tests", "tests", "Library", "net10.0-windows", 7, 1216,
            ["coverlet.collector 6.0.4", "Microsoft.AspNetCore.Mvc.Testing 10.0.0", "Microsoft.NET.Test.Sdk 17.14.1", "xunit 2.9.3", "xunit.runner.visualstudio 3.1.4", "Xunit.SkippableFact 1.5.85"], ["ExpenseAccounting.Web"]),
    ];

    public const int Tables = 160;
    public const int Views = 4;
    public const int SqlFiles = 13;

    public static readonly IReadOnlyList<string> Source =
    [
        "using System.Security.Cryptography;",
        "using System.Text;",
        "",
        "namespace ExpenseAccounting.Core.Services;",
        "",
        "/// <summary>",
        "/// PBKDF2-HMAC-SHA256 によるパスワードハッシュ。",
        "/// ソルト 16 バイト / 鍵長 32 バイト / 反復 100,000 回。",
        "/// </summary>",
        "public static class PasswordHasher",
        "{",
        "    public const int Iterations = 100_000;",
        "    public const int SaltSize = 16;",
        "    public const int KeySize = 32;",
        "",
        "    public static (byte[] Hash, byte[] Salt) Create(string password)",
        "    {",
        "        var salt = RandomNumberGenerator.GetBytes(SaltSize);",
        "        return (Derive(password, salt), salt);",
        "    }",
    ];

    public static readonly IReadOnlyList<string> Il =
    [
        "IL_0000: ldarg.1",
        "IL_0001: brfalse.s IL_0006",
        "IL_0003: ldarg.2",
        "IL_0004: brtrue.s IL_0008",
        "IL_0006: ldc.i4.0",
        "IL_0007: ret",
        "IL_0008: ldarg.0",
        "IL_0009: ldarg.2",
        "IL_000a: call PasswordHasher::Derive",
        "IL_000f: call ReadOnlySpan<byte>::op_Implicit",
        "IL_0014: ldarg.1",
        "IL_0015: call ReadOnlySpan<byte>::op_Implicit",
        "IL_001a: call CryptographicOperations::FixedTimeEquals",
        "IL_001f: ret",
    ];

    public static readonly IReadOnlyList<string> Assets =
    [
        "{",
        "  \"version\": 4,",
        "  \"targets\": {",
        "    \"net10.0-windows\": {",
        "      \"Microsoft.Bcl.Cryptography/9.0.13\": {",
        "        \"type\": \"package\",",
        "        \"compile\": {",
        "          \"lib/net9.0/Microsoft.Bcl.Cryptography.dll\": {",
        "            \"related\": \".xml\"",
        "          }",
        "        },",
        "        \"runtime\": {",
        "          \"lib/net9.0/Microsoft.Bcl.Cryptography.dll\": {",
        "            \"related\": \".xml\"",
        "          }",
        "        },",
        "        \"build\": {",
        "          \"buildTransitive/net8.0/_._\": {}",
        "        }",
        "      },",
        "      \"Microsoft.Data.SqlClient/7.0.2\": {",
        "        \"type\": \"package\",",
        "        \"dependencies\": {",
        "          \"Microsoft.Bcl.Cryptography\": \"9.0.13\",",
        "          \"Microsoft.Data.SqlClient.Extensions.Abstractions\": \"[7.0.2, 8.0.0)\",",
        "          \"Microsoft.Data.SqlClient.Internal.Logging\": \"[7.0.2, 8.0.0)\",",
        "          \"Microsoft.Data.SqlClient.SNI.runtime\": \"[6.0.2, 7.0.0)\",",
        "          \"Microsoft.Extensions.Caching.Memory\": \"9.0.13\",",
        "          \"Microsoft.IdentityModel.JsonWebTokens\": \"8.16.0\",",
        "          \"Microsoft.IdentityModel.Protocols.OpenIdConnect\": \"8.16.0\",",
        "          \"Microsoft.SqlServer.Server\": \"[1.0.0, 2.0.0)\",",
        "          \"System.Configuration.ConfigurationManager\": \"9.0.13\",",
        "          \"System.Security.Cryptography.Pkcs\": \"9.0.13\"",
        "        },",
        "        \"compile\": {",
        "          \"ref/net9.0/Microsoft.Data.SqlClient.dll\": {",
        "            \"related\": \".xml\"",
        "          }",
        "        },",
        "        \"runtime\": {",
    ];

    public static readonly IReadOnlyList<string> Closure =
    [
        "Microsoft.Bcl.Cryptography/9.0.13",
        "Microsoft.Data.SqlClient/7.0.2",
        "Microsoft.Data.SqlClient.Extensions.Abstractions/7.0.2",
        "Microsoft.Data.SqlClient.Internal.Logging/7.0.2",
        "Microsoft.Data.SqlClient.SNI.runtime/6.0.2",
        "Microsoft.Extensions.Caching.Abstractions/9.0.13",
        "Microsoft.Extensions.Caching.Memory/9.0.13",
        "Microsoft.Extensions.DependencyInjection.Abstractions/10.0.0",
        "Microsoft.Extensions.Logging.Abstractions/10.0.0",
        "Microsoft.Extensions.Options/9.0.13",
        "Microsoft.Extensions.Primitives/9.0.13",
        "Microsoft.Identity.Client/4.88.0",
        "Microsoft.IdentityModel.Abstractions/8.16.0",
        "Microsoft.IdentityModel.JsonWebTokens/8.16.0",
        "Microsoft.IdentityModel.Logging/8.16.0",
        "Microsoft.IdentityModel.Protocols/8.16.0",
        "Microsoft.IdentityModel.Protocols.OpenIdConnect/8.16.0",
        "Microsoft.IdentityModel.Tokens/8.16.0",
        "Microsoft.SqlServer.Server/1.0.0",
        "System.Configuration.ConfigurationManager/9.0.13",
        "System.Diagnostics.EventLog/9.0.13",
        "System.IdentityModel.Tokens.Jwt/8.16.0",
        "System.Security.Cryptography.Pkcs/9.0.13",
        "System.Security.Cryptography.ProtectedData/9.0.13",
    ];

    public static readonly IReadOnlyList<string> Output =
    [
        "appsettings.json",
        "ExpenseAccounting.App.deps.json",
        "ExpenseAccounting.App.dll",
        "ExpenseAccounting.App.exe",
        "ExpenseAccounting.App.pdb",
        "ExpenseAccounting.App.runtimeconfig.json",
        "ExpenseAccounting.Core.dll",
        "ExpenseAccounting.Core.pdb",
        "Microsoft.Bcl.Cryptography.dll",
        "Microsoft.Data.SqlClient.dll",
        "Microsoft.Data.SqlClient.Extensions.Abstractions.dll",
        "Microsoft.Data.SqlClient.Internal.Logging.dll",
        "Microsoft.Extensions.Caching.Abstractions.dll",
        "Microsoft.Extensions.Caching.Memory.dll",
        "Microsoft.Extensions.DependencyInjection.Abstractions.dll",
        "Microsoft.Extensions.Logging.Abstractions.dll",
        "Microsoft.Extensions.Options.dll",
        "Microsoft.Extensions.Primitives.dll",
        "Microsoft.Identity.Client.dll",
        "Microsoft.IdentityModel.Abstractions.dll",
        "Microsoft.IdentityModel.JsonWebTokens.dll",
        "Microsoft.IdentityModel.Logging.dll",
        "Microsoft.IdentityModel.Protocols.dll",
        "Microsoft.IdentityModel.Protocols.OpenIdConnect.dll",
        "Microsoft.IdentityModel.Tokens.dll",
        "Microsoft.SqlServer.Server.dll",
        "System.IdentityModel.Tokens.Jwt.dll",
    ];
}
