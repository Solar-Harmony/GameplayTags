using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace BandoWare.GameplayTags.Editor
{
   [CustomPropertyDrawer(typeof(GameplayTag))]
   public class GameplayTagPropertyDrawer : PropertyDrawer
   {
      public override VisualElement CreatePropertyGUI(SerializedProperty property)
      {
         TagFilterAttribute tagFilter = TagPickerUi.GetTagFilter(fieldInfo);
         SerializedProperty nameProperty = property.FindPropertyRelative(TagPickerUi.TagNameProperty);
         TemplateContainer root = TagPickerUi.CreateRoot("GameplayTagField.uxml");
         root.Q<Label>("label").text = property.displayName;
         Button button = root.Q<Button>("tag-button");

         void Refresh()
         {
            if (nameProperty.hasMultipleDifferentValues)
            {
               button.text = "Multiple Values";
               button.tooltip = "Tags have different values.";
               return;
            }

            GameplayTag tag = GameplayTagManager.RequestTag(nameProperty.stringValue, false);

            if (!tag.IsValid)
            {
               button.text = $"Invalid Tag: {nameProperty.stringValue}";
               button.tooltip = "The tag is not valid. It may have been deleted or renamed.";
            }
            else if (tag != GameplayTag.None)
            {
               button.text = tag.Name;
               button.tooltip = tag.Description;
            }
            else
            {
               button.text = "Select...";
               button.tooltip = "No tag selected.";
            }
         }

         Refresh();
         root.TrackPropertyValue(property, _ => Refresh());

         button.clicked += () =>
         {
            TagPickerUi.ShowPopup(button, TagPickerPopupContent.ForTag(property, tagFilter, Refresh));
         };

         return root;
      }
   }
}
