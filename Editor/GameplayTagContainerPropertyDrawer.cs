using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace BandoWare.GameplayTags.Editor
{
   [CustomPropertyDrawer(typeof(GameplayTagContainer))]
   public class GameplayTagContainerPropertyDrawer : PropertyDrawer
   {
      public override VisualElement CreatePropertyGUI(SerializedProperty property)
      {
         TagFilterAttribute tagFilter = TagPickerUi.GetTagFilter(fieldInfo);
         SerializedProperty explicitTagsProperty = property.FindPropertyRelative(TagPickerUi.ExplicitTagsProperty);
         TemplateContainer root = TagPickerUi.CreateRoot("GameplayTagContainerField.uxml");
         root.Q<Label>("label").text = property.displayName;
         Button editButton = root.Q<Button>("edit-button");
         Button clearButton = root.Q<Button>("clear-button");
         Label emptyLabel = root.Q<Label>("empty-label");
         VisualElement items = root.Q<VisualElement>("items");

         void Refresh()
         {
            items.Clear();

            if (explicitTagsProperty == null || explicitTagsProperty.hasMultipleDifferentValues)
            {
               editButton.SetEnabled(false);
               clearButton.SetEnabled(false);
               emptyLabel.text = "Tags have different values.";
               emptyLabel.RemoveFromClassList("tag-picker-hidden");
               return;
            }

            editButton.SetEnabled(true);
            bool isEmpty = explicitTagsProperty.arraySize == 0;
            clearButton.SetEnabled(!isEmpty);

            if (isEmpty)
            {
               emptyLabel.text = "No tags added.";
               emptyLabel.RemoveFromClassList("tag-picker-hidden");
               return;
            }

            emptyLabel.AddToClassList("tag-picker-hidden");

            for (int i = 0; i < explicitTagsProperty.arraySize; i++)
            {
               int index = i;
               SerializedProperty element = explicitTagsProperty.GetArrayElementAtIndex(i);
               string tagName = element.stringValue;
               GameplayTag tag = GameplayTagManager.RequestTag(tagName, false);
               bool isValid = tag.IsValid;

               TemplateContainer item = TagPickerUi.Clone("GameplayTagContainerItem.uxml");
               Button removeButton = item.Q<Button>("remove");
               Label nameLabel = item.Q<Label>("name");

               removeButton.tooltip = "Remove this tag.";
               removeButton.clicked += () =>
               {
                  explicitTagsProperty.DeleteArrayElementAtIndex(index);
                  TagPickerUi.ApplyChange(explicitTagsProperty, Refresh);
               };

               nameLabel.text = isValid ? tagName : $"{tagName} (Invalid)";
               nameLabel.tooltip = tag.Description ?? string.Empty;
               nameLabel.EnableInClassList("tag-container-item__name--invalid", !isValid);

               items.Add(item);
            }
         }

         Refresh();
         root.TrackPropertyValue(property, _ => Refresh());

         editButton.clicked += () =>
         {
            TagPickerUi.ShowPopup(editButton, TagPickerPopupContent.ForContainer(property, tagFilter, Refresh));
         };

         clearButton.clicked += () =>
         {
            if (explicitTagsProperty == null || explicitTagsProperty.arraySize == 0)
               return;

            explicitTagsProperty.arraySize = 0;
            TagPickerUi.ApplyChange(explicitTagsProperty, Refresh);
         };

         return root;
      }
   }
}
