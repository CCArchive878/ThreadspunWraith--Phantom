using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using HarmonyLib.Tools;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using System;
using System.Collections;
using System.Linq;
using TeamCherry.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThreadspunWraithPhantomOverhaul;

/// <summary>
/// PhantomPatches methods for the mod.
/// </summary>
internal static class PhantomPatches
{

    /// <summary>
    /// Modify the boss behavior.
    /// </summary>
    /// <param name="__instance">The instance.</param>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayMakerFSM), "Start")]
    private static void ModifyPhantom(PlayMakerFSM __instance)
    {
        if (__instance.name == "Phantom" && __instance.FsmName == "Control" &&
            __instance.gameObject.layer == LayerMask.NameToLayer("Enemies")) {
            __instance.gameObject.AddComponent<FleetingWraith>();
            ((Component)__instance).GetComponent<tk2dSpriteAnimator>().library.GetClipByName("Jump Antic").fps = 35f;
            ((Component)__instance).GetComponent<tk2dSpriteAnimator>().library.GetClipByName("Land").fps = 30f;
            ((Component)__instance).GetComponent<tk2dSpriteAnimator>().library.GetClipByName("Parry End").fps = 26.57f;
        }
    }



        /// <summary>
        /// Change Phantom's boss title.
        /// </summary>
        /// <param name="key">The language key associated with a text value.</param>
        /// <param name="sheetTitle">The sheet title containing the language key and text value.</param>
        /// <param name="__result">The resulting localized text.</param>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Language), nameof(Language.Get), typeof(string), typeof(string))]
    private static void ChangePhantomTitle(string key, ref string __result)
    {
        __result = key switch
        {
            "PHANTOM_SUPER" => Language.CurrentLanguage() switch
            {
                LanguageCode.EN => "THREADSPUN",
                _ => __result
            },
            "PHANTOM_MAIN" => Language.CurrentLanguage() switch
            {
                LanguageCode.EN => "WRAITH",
                _ => __result
            },
            _ => __result
        };
    }

}

internal static class P3Patch
{
    /// <summary>
    /// Change Phantom's boss title for Phase 3.
    /// </summary>
    /// <param name="key">The language key associated with a text value.</param>
    /// <param name="sheetTitle">The sheet title containing the language key and text value.</param>
    /// <param name="__result">The resulting localized text.</param>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Language), nameof(Language.Get), typeof(string), typeof(string))]
    private static void ChangePhantomTitle(string key, ref string __result)
    {
        __result = key switch
        {
            "PHANTOM_SUPER" => Language.CurrentLanguage() switch
            {
                LanguageCode.EN => "FLEETING",
                _ => __result
            },
            "PHANTOM_MAIN" => Language.CurrentLanguage() switch
            {
                LanguageCode.EN => "PHANTOM",
                _ => __result
            },
            _ => __result
        };
    }
}
