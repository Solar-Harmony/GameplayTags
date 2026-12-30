using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine.UIElements;

namespace BandoWare.GameplayTags.Editor
{
   internal sealed class DeleteTagPanel
   {
      private readonly VisualElement m_Host;
      private readonly GameplayTag m_Tag;
      private readonly List<IGameplayTagSource> m_Sources;
      private readonly Action<GameplayTag> m_OnTagDeleted;

      public DeleteTagPanel(VisualElement host, GameplayTag tag, List<IGameplayTagSource> sources, Action<GameplayTag> onTagDeleted)
      {
         m_Host = host;
         m_Tag = tag;
         m_Sources = sources;
         m_OnTagDeleted = onTagDeleted;

         Build();
      }

      private void Build()
      {
         TemplateContainer panel = TagPickerUi.Clone("DeleteTagPanel.uxml");
         m_Host.Add(panel);

         panel.Q<Label>("title").text = $"Delete Tag: {m_Tag.Name}";

         VisualElement sourceFieldHost = panel.Q<VisualElement>("source-field-host");
         HelpBox errorBox = panel.Q<HelpBox>("error-box");
         Button deleteButton = panel.Q<Button>("delete-button");
         Button cancelButton = panel.Q<Button>("cancel-button");

         List<string> options = new();
         foreach (IGameplayTagSource source in m_Sources)
            options.Add(source.Name);

         if (m_Sources.Count > 1)
            options.Add("All Sources");

         int defaultIndex = m_Sources.Count > 1 ? options.Count - 1 : 0;
         PopupField<string> sourceField = new(options, defaultIndex, null, null);
         sourceField.AddToClassList("tag-picker-source-field");
         sourceFieldHost.Add(sourceField);

         cancelButton.clicked += () => m_Host.Clear();

         deleteButton.clicked += () =>
         {
            TagPickerUi.SetPanelError(errorBox, null);

            int index = options.IndexOf(sourceField.value);
            List<IGameplayTagSource> targets = new();

            if (m_Sources.Count > 1 && index == m_Sources.Count)
            {
               targets.AddRange(m_Sources);
            }
            else if (index >= 0 && index < m_Sources.Count)
            {
               targets.Add(m_Sources[index]);
            }
            else
            {
               TagPickerUi.SetPanelError(errorBox, "Invalid source selection.");
               return;
            }

            foreach (IGameplayTagSource source in targets)
            {
               if (source is FileGameplayTagSource fileSource && !File.Exists(fileSource.FilePath))
               {
                  TagPickerUi.SetPanelError(errorBox, "The selected source file no longer exists.");
                  return;
               }
            }

            try
            {
               foreach (IGameplayTagSource source in targets)
               {
                  if (source is IDeleteTagHandler handler)
                     handler.DeleteTag(m_Tag.Name);
               }

               GameplayTagManager.ReloadTags();
               m_Host.Clear();
               m_OnTagDeleted?.Invoke(m_Tag);
            }
            catch (Exception e)
            {
               TagPickerUi.SetPanelError(errorBox, $"Failed to delete tag: {e.Message}");
            }
         };
      }
   }
}
