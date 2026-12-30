using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BandoWare.GameplayTags.Editor
{
   internal static class TagPickerUiAssets
   {
      private const string k_UiRoot = "Packages/com.bandoware.gameplaytags/Editor/UI";
      private static readonly Dictionary<string, UnityEngine.Object> s_Cache = new();

      public static T Load<T>(string fileName) where T : UnityEngine.Object
      {
         if (s_Cache.TryGetValue(fileName, out UnityEngine.Object cached))
            return (T)cached;

         string path = $"{k_UiRoot}/{fileName}";
         T asset = AssetDatabase.LoadAssetAtPath<T>(path);

         if (asset == null)
            throw new InvalidOperationException($"Failed to load gameplay tags editor asset '{path}'.");

         s_Cache[fileName] = asset;
         return asset;
      }
   }
}
