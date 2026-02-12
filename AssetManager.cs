using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker.Actions;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace ThreadspunWraithPhantomOverhaul;

/// <summary>
/// Manages the loading of altered textures. 
/// This is a truncated version of Lost Sinner's AssetManager at https://github.com/jngo102/Silksong.LostSinner/blob/main/Source/AssetManager.cs
/// </summary>
internal static class AssetManager
{
    private static readonly Dictionary<Type, Dictionary<string, Object>> Assets = new();


    private static void TryAdd<T>(T asset) where T : Object
    {
        var assetName = asset.name;
        if (Has(assetName))
        {
            return;
        }

        var assetType = asset.GetType();
        if (Assets.ContainsKey(assetType))
        {
            var existingAssetSubDict = Assets[assetType];
            if (existingAssetSubDict != null)
            {
                if (existingAssetSubDict.ContainsKey(assetName))
                {
                    var existingAsset = existingAssetSubDict[assetName];
                    if (existingAsset != null)
                    {
                    }
                    else
                    {
                        Assets[assetType][assetName] = asset;
                    }
                }
                else
                {
                    Assets[assetType].Add(assetName, asset);
                }
            }
            else
            {
                Assets.Add(assetType, new Dictionary<string, Object>());
            }
        }
        else
        {
            Assets.Add(assetType, new Dictionary<string, Object> { [assetName] = asset });
        }
    }

    /// <summary>
    /// Load textures embedded in the assembly.
    /// </summary>
    internal static void LoadTextures()
    {
        var assembly = Assembly.GetExecutingAssembly();
        foreach (string resourceName in assembly.GetManifestResourceNames())
        {
            using Stream? stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null) continue;


            var buffer = new byte[stream.Length];
            int bytesRead = 0;
            int totalRead = 0;
            while (totalRead < buffer.Length)
            {
                bytesRead = stream.Read(buffer.AsSpan(totalRead));
                if (bytesRead == 0) break;
                totalRead += bytesRead;
            }

            var atlasTex = new Texture2D(2, 2);
            string texName = resourceName.Split('.')[^2];
            atlasTex.name = texName; 
            atlasTex.LoadImage(buffer);
            TryAdd(atlasTex);
        }
    }

    /// <summary>
    /// Whether an asset with a specified name is already loaded.
    /// </summary>
    /// <param name="assetName">The name of the asset to check.</param>
    /// <returns></returns>
    private static bool Has(string assetName)
    {
        foreach (var (_, subDict) in Assets)
        {
            foreach (var (name, existingAsset) in subDict)
            {
                if (assetName == name && existingAsset)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Fetch an asset.
    /// </summary>
    /// <param name="assetName">The name of the asset to fetch.</param>
    /// <typeparam name="T">The type of asset to fetch.</typeparam>
    /// <returns>The fetched object if it exists, otherwise returns null.</returns>
    internal static T? Get<T>(string assetName) where T : Object
    {
        Type assetType = typeof(T);
        if (Assets.ContainsKey(assetType))
        {
            var subDict = Assets[assetType];
            if (subDict != null)
            {
                if (subDict.ContainsKey(assetName))
                {
                    var assetObj = subDict[assetName];
                    if (assetObj != null)
                    {
                        return assetObj as T;
                    }

                    return null;
                }

                return null;
            }

            return null;
        }

        return null;
    }
}