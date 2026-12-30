using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine.UIElements;

namespace BandoWare.GameplayTags.Editor
{
   internal sealed class AddNewTagPanel
   {
      private readonly VisualElement m_Host;
      private readonly Action<string> m_OnTagAdded;

      public AddNewTagPanel(VisualElement host, Action<string> onTagAdded)
      {
         m_Host = host;
         m_OnTagAdded = onTagAdded;

         Build();
      }

      private void Build()
      {
         m_Host.Clear();
         TemplateContainer panel = TagPickerUi.Clone("AddTagPanel.uxml");
         m_Host.Add(panel);

         TextField nameField = panel.Q<TextField>("name-field");
         TextField commentField = panel.Q<TextField>("comment-field");
         TextField newFileNameField = panel.Q<TextField>("file-name-field");
         VisualElement sourceFieldHost = panel.Q<VisualElement>("source-field-host");
         HelpBox errorBox = panel.Q<HelpBox>("error-box");
         Button addButton = panel.Q<Button>("add-button");
         Button cancelButton = panel.Q<Button>("cancel-button");

         newFileNameField.value = "DefaultGameplayTags.json";

         List<FileGameplayTagSource> files = FileGameplayTagSource.GetAllFileSources().ToList();
         List<string> options = ["New File"];
         foreach (FileGameplayTagSource file in files)
            options.Add(file.Name);

         int defaultIndex = options.Count > 1 ? 1 : 0;
         PopupField<string> sourceField = new(options, defaultIndex, null, null);
         sourceField.AddToClassList("tag-picker-source-field");
         sourceFieldHost.Add(sourceField);

         newFileNameField.EnableInClassList("tag-picker-hidden", defaultIndex != 0);

         sourceField.RegisterValueChangedCallback(evt =>
         {
            int index = options.IndexOf(evt.newValue);
            newFileNameField.EnableInClassList("tag-picker-hidden", index != 0);
         });

         cancelButton.clicked += () => m_Host.Clear();

         addButton.clicked += () =>
         {
            TagPickerUi.SetPanelError(errorBox, null);

            string tagName = nameField.value?.Trim() ?? string.Empty;
            string comment = commentField.value;

            if (!GameplayTagUtility.IsNameValid(tagName, out string validationError))
            {
               TagPickerUi.SetPanelError(errorBox, validationError);
               return;
            }

            int sourceIndex = options.IndexOf(sourceField.value);
            FileGameplayTagSource source;

            if (sourceIndex == 0)
            {
               string fileName = newFileNameField.value?.Trim() ?? string.Empty;
               if (fileName.Length == 0)
               {
                  TagPickerUi.SetPanelError(errorBox, "Source file name cannot be empty.");
                  return;
               }

               string extension = Path.GetExtension(fileName);
               if (!string.IsNullOrEmpty(extension) && !extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
               {
                  TagPickerUi.SetPanelError(errorBox, "Invalid file extension. Must be .json or can be omitted.");
                  return;
               }

               string filePath = Path.Combine(FileGameplayTagSource.DirectoryPath, fileName);
               filePath = Path.GetFullPath(filePath);
               filePath = Path.ChangeExtension(filePath, ".json");

               if (File.Exists(filePath))
               {
                  TagPickerUi.SetPanelError(errorBox, "A source file with this name already exists.");
                  return;
               }

               if (!Directory.Exists(Path.GetDirectoryName(filePath)))
               {
                  TagPickerUi.SetPanelError(errorBox, "The specified directory does not exist.");
                  return;
               }

               if (!filePath.StartsWith(FileGameplayTagSource.DirectoryPath, StringComparison.OrdinalIgnoreCase))
               {
                  TagPickerUi.SetPanelError(errorBox, $"Source file must be created inside the '{FileGameplayTagSource.DirectoryPath}' directory.");
                  return;
               }

               source = new FileGameplayTagSource(filePath);
               if (!source.TryLoad())
               {
                  TagPickerUi.SetPanelError(errorBox, "Failed to create new source file.");
                  return;
               }
            }
            else
            {
               source = files[sourceIndex - 1];
               if (!File.Exists(source.FilePath))
               {
                  TagPickerUi.SetPanelError(errorBox, "The selected source file no longer exists.");
                  return;
               }
            }

            try
            {
               source.AddTag(tagName, comment);
               GameplayTagManager.ReloadTags();

               GameplayTag addedTag = GameplayTagManager.RequestTag(tagName, false);
               if (!addedTag.IsValid)
               {
                  TagPickerUi.SetPanelError(errorBox, "Tag was added but could not be found after reloading.");
                  return;
               }

               m_Host.Clear();
               m_OnTagAdded?.Invoke(tagName);
            }
            catch (Exception e)
            {
               TagPickerUi.SetPanelError(errorBox, $"Failed to add tag: {e.Message}");
            }
         };
      }
   }
}
