using System.Collections.Generic;
using System.Reflection;
using DuiNative.Host.Unity;
using HarmonyLib;
using UnityEngine;

namespace DuiNative.ADOFAI.Showcase;

internal static class AdoFaiInputPatches
{
    private const string HarmonyId = "memsys-lizi.DuiNative.ADOFAI.InputBlock";
    private static bool _installed;

    public static void Install()
    {
        if (_installed) return;
        new Harmony(HarmonyId).PatchAll(typeof(AdoFaiInputPatches).Assembly);
        _installed = true;
    }

    internal static bool ShouldBlock => DuiUnityHostBehaviour.Instance?.BlocksGameInput == true;

    private static IEnumerable<MethodInfo> InputMethods()
    {
        var input = AccessTools.TypeByName("RDInput");
        if (input == null) yield break;
        foreach (var method in input.GetMethods(BindingFlags.Public | BindingFlags.Static)) yield return method;
    }

    [HarmonyPatch]
    private static class BooleanQueries
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var method in InputMethods())
                if (method.ReturnType == typeof(bool)) yield return method;
        }

        private static bool Prefix(ref bool __result)
        {
            if (!ShouldBlock) return true;
            __result = false;
            return false;
        }
    }

    [HarmonyPatch]
    private static class IntegerQueries
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var method in InputMethods())
                if (method.ReturnType == typeof(int)) yield return method;
        }

        private static bool Prefix(ref int __result)
        {
            if (!ShouldBlock) return true;
            __result = 0;
            return false;
        }
    }

    [HarmonyPatch]
    private static class PositionQueries
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var method in InputMethods())
                if (method.ReturnType == typeof(Vector2)) yield return method;
        }

        private static bool Prefix(ref Vector2 __result)
        {
            if (!ShouldBlock) return true;
            __result = Vector2.zero;
            return false;
        }
    }

}
