using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace BuildQuest.Core.Facts;

/// <summary>
/// ビルド済み DLL からメソッド本体の IL を読み、ildasm 風の文字列にする最小の逆アセンブラ。
/// DLL はロードせず (実行せず) にメタデータとして読むだけ。
/// </summary>
public static class IlReader
{
    private static readonly Dictionary<short, OpCode> OpCodeMap = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(f => (OpCode)f.GetValue(null)!)
        .GroupBy(o => o.Value)
        .ToDictionary(g => g.Key, g => g.First());

    public static IReadOnlyList<string> Disassemble(string dllPath, string typeFullName, string methodName)
    {
        using var stream = File.OpenRead(dllPath);
        using var pe = new PEReader(stream);
        var md = pe.GetMetadataReader();

        foreach (var th in md.TypeDefinitions)
        {
            var type = md.GetTypeDefinition(th);
            var full = $"{md.GetString(type.Namespace)}.{md.GetString(type.Name)}";
            if (full != typeFullName) continue;

            foreach (var mh in type.GetMethods())
            {
                var method = md.GetMethodDefinition(mh);
                if (md.GetString(method.Name) != methodName || method.RelativeVirtualAddress == 0) continue;
                var body = pe.GetMethodBody(method.RelativeVirtualAddress);
                return Decode(body.GetILBytes() ?? [], md);
            }
        }
        throw new InvalidOperationException($"{typeFullName}.{methodName} が見つかりません。");
    }

    public static IReadOnlyList<string> Decode(byte[] il, MetadataReader? md)
    {
        var result = new List<string>();
        var i = 0;
        while (i < il.Length)
        {
            var offset = i;
            short value = il[i++];
            if (value == 0xFE && i < il.Length) value = unchecked((short)(0xFE00 | il[i++]));
            if (!OpCodeMap.TryGetValue(value, out var op))
            {
                result.Add($"IL_{offset:x4}: ??? 0x{value:x2}");
                continue;
            }

            string operand;
            switch (op.OperandType)
            {
                case OperandType.InlineNone:
                    operand = "";
                    break;
                case OperandType.ShortInlineBrTarget:
                    operand = $"IL_{i + 1 + (sbyte)il[i]:x4}";
                    i += 1;
                    break;
                case OperandType.InlineBrTarget:
                    operand = $"IL_{i + 4 + BitConverter.ToInt32(il, i):x4}";
                    i += 4;
                    break;
                case OperandType.ShortInlineI:
                    operand = ((sbyte)il[i]).ToString();
                    i += 1;
                    break;
                case OperandType.ShortInlineVar:
                    operand = il[i].ToString();
                    i += 1;
                    break;
                case OperandType.InlineVar:
                    operand = BitConverter.ToUInt16(il, i).ToString();
                    i += 2;
                    break;
                case OperandType.InlineI:
                    operand = BitConverter.ToInt32(il, i).ToString();
                    i += 4;
                    break;
                case OperandType.ShortInlineR:
                    operand = BitConverter.ToSingle(il, i).ToString();
                    i += 4;
                    break;
                case OperandType.InlineI8:
                    operand = BitConverter.ToInt64(il, i).ToString();
                    i += 8;
                    break;
                case OperandType.InlineR:
                    operand = BitConverter.ToDouble(il, i).ToString();
                    i += 8;
                    break;
                case OperandType.InlineSwitch:
                    var n = BitConverter.ToInt32(il, i);
                    i += 4 + 4 * n;
                    operand = $"({n} 分岐)";
                    break;
                case OperandType.InlineString:
                    var st = BitConverter.ToInt32(il, i);
                    i += 4;
                    operand = md is null ? $"0x{st:x8}" : "\"" + md.GetUserString(MetadataTokens.UserStringHandle(st & 0xFFFFFF)) + "\"";
                    break;
                default:
                    var token = BitConverter.ToInt32(il, i);
                    i += 4;
                    operand = md is null ? $"0x{token:x8}" : NameOf(md, token);
                    break;
            }

            result.Add($"IL_{offset:x4}: {op.Name}{(operand.Length > 0 ? " " + operand : "")}");
        }
        return result;
    }

    private static string NameOf(MetadataReader md, int token)
    {
        try
        {
            var handle = MetadataTokens.EntityHandle(token);
            return handle.Kind switch
            {
                HandleKind.MethodDefinition => MethodDefName(md, (MethodDefinitionHandle)handle),
                HandleKind.MemberReference => MemberRefName(md, (MemberReferenceHandle)handle),
                HandleKind.MethodSpecification => NameOf(md, MetadataTokens.GetToken(md.GetMethodSpecification((MethodSpecificationHandle)handle).Method)),
                HandleKind.FieldDefinition => md.GetString(md.GetFieldDefinition((FieldDefinitionHandle)handle).Name),
                HandleKind.TypeReference or HandleKind.TypeDefinition => TypeName(md, handle),
                _ => $"0x{token:x8}",
            };
        }
        catch
        {
            return $"0x{token:x8}";
        }
    }

    private static string MethodDefName(MetadataReader md, MethodDefinitionHandle h)
    {
        var m = md.GetMethodDefinition(h);
        return $"{TypeName(md, m.GetDeclaringType())}::{md.GetString(m.Name)}";
    }

    private static string MemberRefName(MetadataReader md, MemberReferenceHandle h)
    {
        var m = md.GetMemberReference(h);
        return $"{TypeName(md, m.Parent)}::{md.GetString(m.Name)}";
    }

    private static string TypeName(MetadataReader md, EntityHandle h) => h.Kind switch
    {
        HandleKind.TypeReference => md.GetString(md.GetTypeReference((TypeReferenceHandle)h).Name),
        HandleKind.TypeDefinition => md.GetString(md.GetTypeDefinition((TypeDefinitionHandle)h).Name),
        HandleKind.TypeSpecification => TypeSpecName(md, (TypeSpecificationHandle)h),
        _ => "?",
    };

    /// <summary>ジェネリック型 (ReadOnlySpan&lt;byte&gt; など) の名前を署名から組み立てる。</summary>
    private static string TypeSpecName(MetadataReader md, TypeSpecificationHandle h)
    {
        var br = md.GetBlobReader(md.GetTypeSpecification(h).Signature);
        return SigType(md, ref br);
    }

    private static string SigType(MetadataReader md, ref BlobReader br)
    {
        var code = br.ReadSignatureTypeCode();
        switch (code)
        {
            case SignatureTypeCode.GenericTypeInstance:
                br.ReadSignatureTypeCode(); // class / valuetype
                var name = TypeName(md, br.ReadTypeHandle());
                var tick = name.IndexOf('`');
                if (tick >= 0) name = name[..tick];
                var n = br.ReadCompressedInteger();
                var args = new List<string>();
                for (var i = 0; i < n; i++) args.Add(SigType(md, ref br));
                return $"{name}<{string.Join(",", args)}>";
            case SignatureTypeCode.TypeHandle:
                return TypeName(md, br.ReadTypeHandle());
            case SignatureTypeCode.SZArray:
                return SigType(md, ref br) + "[]";
            case SignatureTypeCode.Byte: return "byte";
            case SignatureTypeCode.Char: return "char";
            case SignatureTypeCode.Boolean: return "bool";
            case SignatureTypeCode.Int32: return "int";
            case SignatureTypeCode.Int64: return "long";
            case SignatureTypeCode.String: return "string";
            case SignatureTypeCode.Object: return "object";
            default: return code.ToString();
        }
    }
}
