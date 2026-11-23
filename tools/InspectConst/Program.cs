using Mono.Cecil;

var path = args.Length > 0 ? args[0] : @"D:\steam\steamapps\common\Worst Class Ever\Worst Class Ever_Data\Managed\Assembly-CSharp.dll";
var typeName = args.Length > 1 ? args[1] : "SmokeComponent";

using var asm = AssemblyDefinition.ReadAssembly(path);
var type = asm.MainModule.GetType(typeName);
if (type == null)
{
    Console.WriteLine("type not found: " + typeName);
    return;
}

foreach (var f in type.Fields)
{
    if (f.HasConstant)
        Console.WriteLine($"{f.Name} = {f.Constant}");
}
