using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Text;
using System.Text.RegularExpressions;

// Usage:
//   IlDump <assembly> <output>                  -> type/member index + string literals
//   IlDump <assembly> <output> --il <regex>     -> IL of matching TypeFull::Method
//   IlDump <assembly> <output> --ilall <regex>  -> IL of every matching method, plus members

if (args.Length < 2)
{
    Console.WriteLine("usage: IlDump <assembly> <output> [--il regex] [--ilall regex]");
    return 1;
}

string asmPath = args[0];
string outPath = args[1];
string ilRegex = null;
string ilAllRegex = null;
for (int i = 2; i + 1 < args.Length; i++)
{
    if (args[i] == "--il") ilRegex = args[i + 1];
    else if (args[i] == "--ilall") ilAllRegex = args[i + 1];
}

var resolver = new DefaultAssemblyResolver();
resolver.AddSearchDirectory(Path.GetDirectoryName(asmPath));
var rp = new ReaderParameters { AssemblyResolver = resolver, InMemory = true, ReadSymbols = false };
var asm = AssemblyDefinition.ReadAssembly(asmPath, rp);

var sb = new StringBuilder();
int typeCount = 0, methodCount = 0, fieldCount = 0;

void DumpType(TypeDefinition t, string indent)
{
    typeCount++;
    sb.AppendLine($"{indent}TYPE {t.FullName} : {t.BaseType?.FullName} [{t.Attributes}]");
    foreach (var f in t.Fields)
        sb.AppendLine($"{indent}  FIELD {f.FieldType.FullName} {f.Name} [{f.Attributes}]");
    foreach (var p in t.Properties)
        sb.AppendLine($"{indent}  PROP {p.PropertyType.FullName} {p.Name}");
    foreach (var m in t.Methods)
    {
        methodCount++;
        var ps = string.Join(", ", m.Parameters.Select(p => p.ParameterType.FullName + " " + p.Name));
        sb.AppendLine($"{indent}  METHOD {(m.IsVirtual ? "virtual " : "")}{(m.IsStatic ? "static " : "")}{m.ReturnType.FullName} {m.Name}({ps})");
    }
    foreach (var nt in t.NestedTypes)
        DumpType(nt, indent + "  ");
}

void DumpIL(MethodDefinition m, string why)
{
    sb.AppendLine();
    sb.AppendLine($"==== IL {why} {m.DeclaringType.FullName}::{m.Name} ({m.Parameters.Count} params) ====");
    if (!m.HasBody) { sb.AppendLine("(no body)"); return; }
    var body = m.Body;
    sb.AppendLine($"  locals: {string.Join(", ", body.Variables.Select(v => v.VariableType.FullName))}");
    foreach (var instr in body.Instructions)
        sb.AppendLine($"  IL_{instr.Offset:X4}: {instr.OpCode,-12} {FormatOperand(instr.Operand)}");
}

string FormatOperand(object op)
{
    switch (op)
    {
        case null: return "";
        case string s: return "\"" + s.Replace("\n", "\\n").Replace("\r", "\\r") + "\"";
        case Instruction ins: return $"IL_{ins.Offset:X4}";
        case Instruction[] arr: return string.Join(",", arr.Select(x => $"IL_{x.Offset:X4}"));
        case VariableDefinition v: return "V_" + v.Index;
        case ParameterDefinition p: return "P_" + p.Name;
        default: return op.ToString();
    }
}

sb.AppendLine($"ASSEMBLY {asm.Name.FullName}");

var typeRegex = ilRegex != null || ilAllRegex != null
    ? new Regex(ilRegex ?? ilAllRegex)
    : null;

foreach (var t in asm.MainModule.Types)
{
    DumpType(t, "");
    if (ilRegex != null)
    {
        foreach (var m in AllMethods(t))
        {
            string id = m.DeclaringType.FullName + "::" + m.Name;
            if (typeRegex.IsMatch(id))
                DumpIL(m, "MATCH");
        }
    }
}

if (ilAllRegex != null)
{
    foreach (var t in asm.MainModule.Types)
        foreach (var m in AllMethods(t))
        {
            string id = m.DeclaringType.FullName + "::" + m.Name;
            if (typeRegex.IsMatch(id))
                DumpIL(m, "MATCH");
        }
}

static IEnumerable<MethodDefinition> AllMethods(TypeDefinition t)
{
    foreach (var m in t.Methods) yield return m;
    foreach (var nt in t.NestedTypes)
        foreach (var m in AllMethods(nt)) yield return m;
}

sb.AppendLine($"\nSUMMARY types={typeCount} methods={methodCount}");

Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
Console.WriteLine($"written {outPath} ({sb.Length} chars)");
return 0;
