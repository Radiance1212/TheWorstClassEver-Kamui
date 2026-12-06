using Mono.Cecil;
using System;
using System.Linq;

// Verifies that every Harmony patch target of PerfectVanish still exists with the expected shape.
// Usage: VerifyTargets <Assembly-CSharp.dll>
class VerifyTargets
{
    static int failures;

    static void Main(string[] args)
    {
        string path = args.Length > 0 ? args[0] : @"D:\steam\steamapps\common\Worst Class Ever\Worst Class Ever_Data\Managed\Assembly-CSharp.dll";
        var asm = AssemblyDefinition.ReadAssembly(path, new ReaderParameters { InMemory = true });
        var module = asm.MainModule;

        Check(module, "StudentStunComponent", "GetStun", "System.Void", "EStunType", "System.Single");
        Check(module, "StudentStunComponent", "OnResponseStunState", "System.Void", "System.Boolean", "EStunType", "System.Single");
        CheckAny(module, "StudentStunComponent", "ApplyStun", "System.Void", "System.Single", "System.Single");
        CheckAny(module, "TeacherStunComponent", "GetStun", "System.Void");
        CheckAny(module, "TeacherStunComponent", "GetSlip", "System.Void");
        CheckAny(module, "TeacherStunComponent", "ApplyStun", "System.Void", "System.Single");
        CheckAny(module, "ElevatorComponent", "DisplayButtonTip", "System.Void", "System.String");
        CheckAny(module, "UnitMessageHandler", "OnInkHit", "System.Void", "Mirror.NetworkConnectionToClient", "InkHitMessage");
        CheckAny(module, "UnitMessageHandler", "OnTaserImpact", "System.Void", "Mirror.NetworkConnectionToClient", "TaserImpact_C2S");
        Check(module, "CatchComponent", "CatchUnit", "System.Void", "Unit");
        Check(module, "BeCatchedComponent", "OnGetCatched", "System.Void", "Unit", "EUnitPartType", "System.Boolean");
        Check(module, "InkScreenComponent", "ApplyInk", "System.Void", "System.Single", "System.String", "System.Nullable`1<System.Single>");
        Check(module, "UnitMessageHandler", "OnChalkHitRequest", "System.Void", "Mirror.NetworkConnectionToClient", "ChalkHitRequest_C2S");
        Check(module, "SkillMessageHandler", "OnTeacherBindStudentMessageResponse", "System.Void", "TeacherBindStudentMessageResponse_S2C");
        Check(module, "SkillMessageHandler", "OnTeacherBindStudentMessageRequest", "System.Void", "Mirror.NetworkConnectionToClient", "TeacherBindStudentMessageRequest_C2S");
        Check(module, "UnitMessageHandler", "OnSpawnFxSyncRequest", "System.Void", "Mirror.NetworkConnectionToClient", "SpawnFxSyncRequest_C2S");
        Check(module, "InputComponent", "GetCurrentMoveSpeed", "System.Single");
        Check(module, "UnitComponent", "get_owner", "Unit");
        Check(module, "UnitManager", "GetUnitByUID", "Unit", "System.UInt64");
        Check(module, "FxManager", "SpawnFx", "System.Void",
            "System.Int32", "UnityEngine.Vector3", "UnityEngine.Vector3", "System.UInt64",
            "UnityEngine.Transform", "FxManager/OnFxCreated");
        Check(module, "FxManager", "SpawnFxSync", "System.Void",
            "System.Int32", "UnityEngine.Vector3", "UnityEngine.Vector3", "System.UInt64",
            "FxManager/OnFxCreated");

        Check(module, "LogicObject", "get_isLocalPlayer", "System.Boolean");
        CheckField(module, "RoleData", "NetData", "UnitDataNet");
        CheckField(module, "UnitDataNet", "SteamID", "System.UInt64");

        var unit = module.GetType("Unit");
        var getData = unit?.Methods.FirstOrDefault(m => m.Name == "GetData" && m.HasGenericParameters);
        if (getData == null) Fail("Unit::GetData<T>() missing");
        else Console.WriteLine("OK   Unit::GetData<T>()");

        Console.WriteLine(failures == 0 ? "\nALL TARGETS OK" : $"\n{failures} TARGET(S) MISSING");
        Environment.Exit(failures == 0 ? 0 : 1);
    }

    static void CheckAny(ModuleDefinition m, string type, string method, string ret, params string[] ps)
    {
        var t = m.GetType(type);
        if (t == null) { Fail($"type {type} missing"); return; }
        var found = t.Methods.FirstOrDefault(x =>
            x.Name == method &&
            x.ReturnType.FullName == ret &&
            x.Parameters.Count == ps.Length &&
            x.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(ps));
        if (found == null) { Fail($"{type}::{method}({string.Join(",", ps)}) -> {ret} missing"); return; }
        Console.WriteLine($"OK   {type}::{method}({string.Join(",", ps)}) -> {ret} ({(found.IsPrivate ? "private" : "public")})");
    }

    static void Check(ModuleDefinition m, string type, string method, string ret, params string[] ps)
    {
        var t = m.GetType(type);
        if (t == null) { Fail($"type {type} missing"); return; }
        var found = t.Methods.FirstOrDefault(x =>
            x.Name == method &&
            x.ReturnType.FullName == ret &&
            x.Parameters.Count == ps.Length &&
            x.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(ps));
        if (found == null) { Fail($"{type}::{method}({string.Join(",", ps)}) -> {ret} missing"); return; }
        if (found.IsStatic) { Fail($"{type}::{method} is static"); return; }
        if (found.IsPrivate) { Fail($"{type}::{method} is private"); return; }
        Console.WriteLine($"OK   {type}::{method}({string.Join(",", ps)}) -> {ret}");
    }

    static void CheckField(ModuleDefinition m, string type, string field, string fieldType)
    {
        var t = m.GetType(type);
        var f = t?.Fields.FirstOrDefault(x => x.Name == field);
        if (f == null) { Fail($"{type}::{field} missing"); return; }
        if (f.FieldType.FullName != fieldType) { Fail($"{type}::{field} has type {f.FieldType.FullName}, expected {fieldType}"); return; }
        Console.WriteLine($"OK   {type}::{field} : {fieldType}");
    }

    static void Fail(string msg)
    {
        failures++;
        Console.WriteLine("FAIL " + msg);
    }
}
