using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BandoWare.GameplayTags.Editor
{
   internal static class TagPickerUi
   {
      public const string TagNameProperty = "m_Name";
      public const string ExplicitTagsProperty = "m_SerializedExplicitTags";

      public static TemplateContainer CreateRoot(string templateFile, bool stretch = false)
      {
         TemplateContainer root = Clone(templateFile);
         root.styleSheets.Add(TagPickerUiAssets.Load<StyleSheet>("TagPickerCommon.uss"));
         if (stretch)
            root.AddToClassList("tag-picker-template-root--stretch");
         return root;
      }

      public static TemplateContainer Clone(string templateFile)
      {
         return TagPickerUiAssets.Load<VisualTreeAsset>(templateFile).CloneTree();
      }

      public static TagFilterAttribute GetTagFilter(FieldInfo fieldInfo)
      {
         return fieldInfo?.GetCustomAttribute<TagFilterAttribute>();
      }

      public static void ShowPopup(VisualElement anchor, PopupWindowContent content)
      {
         Rect worldBound = anchor.worldBound;
         Vector2 screenMin = GUIUtility.GUIToScreenPoint(worldBound.min);
         Vector2 screenMax = GUIUtility.GUIToScreenPoint(worldBound.max);
         UnityEditor.PopupWindow.Show(new Rect(screenMin, screenMax - screenMin), content);
      }

      public static void ApplyChange(SerializedProperty property, Action onChanged = null)
      {
         property.serializedObject.ApplyModifiedProperties();
         property.serializedObject.Update();
         onChanged?.Invoke();
      }

      public static void SetPanelError(HelpBox errorBox, string message)
      {
         if (string.IsNullOrEmpty(message))
         {
            errorBox.EnableInClassList("tag-picker-hidden", true);
            return;
         }

         errorBox.text = message;
         errorBox.EnableInClassList("tag-picker-hidden", false);
      }
   }
}
