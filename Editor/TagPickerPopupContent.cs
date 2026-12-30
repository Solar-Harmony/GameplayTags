using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BandoWare.GameplayTags.Editor
{
   internal sealed class TagPickerPopupContent : PopupWindowContent
   {
      private const float k_PopupWidth = 420f;
      private const float k_PopupHeight = 440f;
      private const float k_RowHeight = 22f;

      private sealed class TagNode
      {
         public readonly int Id;
         public readonly GameplayTag Tag;
         public readonly string Name;
         public readonly string SourceName;
         public readonly bool CanDelete;
         public readonly List<TagNode> Children = new();

         public TagNode(int id, GameplayTag tag)
         {
            Id = id;
            Tag = tag;
            Name = tag.Name;
            SourceName = GetSourceName(tag);
            CanDelete = CanDeleteTag(tag);
         }
      }

      private readonly bool m_IsContainer;
      private readonly SerializedProperty m_TagNameProperty;
      private readonly SerializedProperty m_ExplicitTagsProperty;
      private readonly TagFilterAttribute m_TagFilter;
      private readonly Action m_OnChanged;

      private TreeView m_TreeView;
      private VisualElement m_PanelHost;
      private Label m_EmptyLabel;
      private string m_SearchText = string.Empty;
      private readonly List<TagNode> m_RootNodes = new();

      public static TagPickerPopupContent ForTag(SerializedProperty tagProperty, TagFilterAttribute tagFilter, Action onChanged)
      {
         return new TagPickerPopupContent(tagProperty, tagFilter, onChanged, false);
      }

      public static TagPickerPopupContent ForContainer(SerializedProperty containerProperty, TagFilterAttribute tagFilter, Action onChanged)
      {
         return new TagPickerPopupContent(containerProperty, tagFilter, onChanged, true);
      }

      private TagPickerPopupContent(SerializedProperty property, TagFilterAttribute tagFilter, Action onChanged, bool isContainer)
      {
         m_IsContainer = isContainer;
         m_TagFilter = tagFilter;
         m_OnChanged = onChanged;

         if (isContainer)
            m_ExplicitTagsProperty = property.FindPropertyRelative(TagPickerUi.ExplicitTagsProperty);
         else
            m_TagNameProperty = property.FindPropertyRelative(TagPickerUi.TagNameProperty);
      }

      public override Vector2 GetWindowSize()
      {
         return new Vector2(k_PopupWidth, k_PopupHeight);
      }

      public override VisualElement CreateGUI()
      {
         TemplateContainer root = TagPickerUi.CreateRoot("TagPickerPopup.uxml", true);

         Button expandAllButton = root.Q<Button>("expand-all");
         Button collapseAllButton = root.Q<Button>("collapse-all");
         Button clearAllButton = root.Q<Button>("clear-all");
         Button resetButton = root.Q<Button>("reset");
         Button addButton = root.Q<Button>("add");
         ToolbarSearchField searchField = root.Q<ToolbarSearchField>("search-field");
         m_PanelHost = root.Q<VisualElement>("panel-host");
         m_EmptyLabel = root.Q<Label>("empty-label");
         VisualElement treeHost = root.Q<VisualElement>("tree-host");

         clearAllButton.EnableInClassList("tag-picker-hidden", !m_IsContainer);
         resetButton.EnableInClassList("tag-picker-hidden", m_IsContainer);

         m_TreeView = new TreeView();
         m_TreeView.AddToClassList("tag-picker-tree");
         m_TreeView.fixedItemHeight = k_RowHeight;
         m_TreeView.selectionType = SelectionType.None;
         m_TreeView.makeItem = CreateRow;
         m_TreeView.bindItem = BindRow;
         treeHost.Add(m_TreeView);

         expandAllButton.clicked += () => m_TreeView.ExpandAll();
         collapseAllButton.clicked += () => m_TreeView.CollapseAll();
         clearAllButton.clicked += ClearAllTags;
         resetButton.clicked += ResetTag;
         addButton.clicked += ShowAddTagPanel;
         addButton.tooltip = "Add New Tag";

         searchField.RegisterValueChangedCallback(evt =>
         {
            m_SearchText = evt.newValue ?? string.Empty;
            BuildNodes();
            RebuildTree();
         });

         BuildNodes();
         RebuildTree();
         return root;
      }

      private VisualElement CreateRow()
      {
         TemplateContainer row = TagPickerUi.Clone("TagPickerRow.uxml");
         Toggle toggle = row.Q<Toggle>("toggle");
         Label nameLabel = row.Q<Label>("name");
         Button deleteButton = row.Q<Button>("delete");

         toggle.RegisterValueChangedCallback(evt =>
         {
            if (row.userData is TagNode node)
               SetContainerTag(node.Name, evt.newValue);
         });

         nameLabel.pickingMode = PickingMode.Position;
         nameLabel.RegisterCallback<ClickEvent>(_ =>
         {
            if (row.userData is not TagNode node)
               return;

            if (m_IsContainer)
            {
               bool include = !IsExplicit(node.Name);
               toggle.SetValueWithoutNotify(include);
               SetContainerTag(node.Name, include);
            }
            else
            {
               SelectTag(node.Name);
            }
         });

         deleteButton.clicked += () =>
         {
            if (row.userData is TagNode node)
               ShowDeleteTagPanel(node.Tag);
         };

         return row;
      }

      private void BindRow(VisualElement element, int index)
      {
         TagNode node = m_TreeView.GetItemDataForIndex<TagNode>(index);
         element.userData = node;

         VisualElement row = element.Q<VisualElement>("row");
         bool selected = !m_IsContainer &&
            string.Equals(m_TagNameProperty?.stringValue, node.Name, StringComparison.OrdinalIgnoreCase);
         bool ancestorOnly = !string.IsNullOrEmpty(m_SearchText) && !NodeMatchesSearch(node);

         row.EnableInClassList("tag-picker-row--single", !m_IsContainer);
         row.EnableInClassList("tag-picker-row--selected", selected);
         row.EnableInClassList("tag-picker-row--muted", ancestorOnly);

         Toggle toggle = element.Q<Toggle>("toggle");
         if (m_IsContainer)
            toggle.SetValueWithoutNotify(IsExplicit(node.Name));

         Label nameLabel = element.Q<Label>("name");
         nameLabel.text = node.Name;
         nameLabel.tooltip = GetTooltip(node);

         Label sourceLabel = element.Q<Label>("source");
         sourceLabel.text = node.SourceName ?? string.Empty;
         sourceLabel.tooltip = GetSourceTooltip(node.Tag);

         Button deleteButton = element.Q<Button>("delete");
         deleteButton.EnableInClassList("tag-picker-hidden", !node.CanDelete);
         deleteButton.tooltip = "Delete Tag";
      }

      private void BuildNodes()
      {
         m_RootNodes.Clear();

         Dictionary<string, TagNode> nodesByName = new(StringComparer.Ordinal);
         List<GameplayTag> tags = new();

         foreach (GameplayTag tag in GameplayTagManager.GetAllTags())
         {
            if (IsTestTag(tag))
               continue;

            if (m_TagFilter != null && !m_TagFilter.Matches(tag))
               continue;

            tags.Add(tag);
         }

         tags.Sort((a, b) =>
         {
            int cmp = a.HierarchyLevel.CompareTo(b.HierarchyLevel);
            return cmp != 0 ? cmp : StringComparer.Ordinal.Compare(a.Name, b.Name);
         });

         int nextId = 1;

         foreach (GameplayTag tag in tags)
         {
            TagNode node = new(nextId++, tag);

            TagNode parent = null;
            foreach (GameplayTag parentTag in tag.ParentTags)
            {
               if (nodesByName.TryGetValue(parentTag.Name, out TagNode found))
                  parent = found;
            }

            if (parent != null)
               parent.Children.Add(node);
            else
               m_RootNodes.Add(node);

            nodesByName[node.Name] = node;
         }
      }

      private void RebuildTree()
      {
         if (m_TreeView == null)
            return;

         bool searchActive = !string.IsNullOrEmpty(m_SearchText);
         List<TreeViewItemData<TagNode>> roots = new();
         AddTreeItems(m_RootNodes, searchActive, roots);

         m_TreeView.SetRootItems(roots);
         bool hasItems = roots.Count > 0;
         m_TreeView.EnableInClassList("tag-picker-hidden", !hasItems);
         m_EmptyLabel.EnableInClassList("tag-picker-hidden", hasItems);

         if (hasItems)
            m_TreeView.ExpandAll();
      }

      private void AddTreeItems(List<TagNode> nodes, bool searchActive, List<TreeViewItemData<TagNode>> target)
      {
         foreach (TagNode node in nodes)
         {
            if (searchActive && !NodeMatchesSearch(node) && !HasMatchingDescendant(node))
               continue;

            List<TreeViewItemData<TagNode>> children = new();
            if (node.Children.Count > 0)
               AddTreeItems(node.Children, searchActive, children);

            target.Add(new TreeViewItemData<TagNode>(node.Id, node, children.Count > 0 ? children : null));
         }
      }

      private void ClearAllTags()
      {
         if (m_ExplicitTagsProperty == null || m_ExplicitTagsProperty.arraySize == 0)
            return;

         m_ExplicitTagsProperty.arraySize = 0;
         TagPickerUi.ApplyChange(m_ExplicitTagsProperty, m_OnChanged);
         RebuildTree();
      }

      private void ResetTag()
      {
         if (m_TagNameProperty == null)
            return;

         m_TagNameProperty.stringValue = null;
         TagPickerUi.ApplyChange(m_TagNameProperty, m_OnChanged);
         ClosePopup();
      }

      private void SelectTag(string tagName)
      {
         if (m_TagNameProperty == null)
            return;

         m_TagNameProperty.stringValue = tagName;
         TagPickerUi.ApplyChange(m_TagNameProperty, m_OnChanged);
         ClosePopup();
      }

      private void ClosePopup()
      {
         if (editorWindow != null)
            editorWindow.Close();
      }

      private bool IsExplicit(string tagName)
      {
         if (m_ExplicitTagsProperty == null)
            return false;

         for (int i = 0; i < m_ExplicitTagsProperty.arraySize; i++)
         {
            SerializedProperty element = m_ExplicitTagsProperty.GetArrayElementAtIndex(i);
            if (string.Equals(element.stringValue, tagName, StringComparison.OrdinalIgnoreCase))
               return true;
         }

         return false;
      }

      private void SetContainerTag(string tagName, bool include)
      {
         if (m_ExplicitTagsProperty == null)
            return;

         bool changed = false;

         if (include)
         {
            if (!IsExplicit(tagName))
            {
               m_ExplicitTagsProperty.InsertArrayElementAtIndex(0);
               m_ExplicitTagsProperty.GetArrayElementAtIndex(0).stringValue = tagName;
               changed = true;
            }
         }
         else
         {
            for (int i = m_ExplicitTagsProperty.arraySize - 1; i >= 0; i--)
            {
               SerializedProperty element = m_ExplicitTagsProperty.GetArrayElementAtIndex(i);
               if (string.Equals(element.stringValue, tagName, StringComparison.OrdinalIgnoreCase))
               {
                  m_ExplicitTagsProperty.DeleteArrayElementAtIndex(i);
                  changed = true;
                  break;
               }
            }
         }

         if (!changed)
            return;

         TagPickerUi.ApplyChange(m_ExplicitTagsProperty, m_OnChanged);
      }

      private void ShowAddTagPanel()
      {
         if (m_PanelHost == null)
            return;

         _ = new AddNewTagPanel(m_PanelHost, OnTagAdded);
      }

      private void OnTagAdded(string tagName)
      {
         if (m_IsContainer)
            SetContainerTag(tagName, true);

         BuildNodes();
         RebuildTree();
      }

      private void ShowDeleteTagPanel(GameplayTag tag)
      {
         if (m_PanelHost == null)
            return;

         m_PanelHost.Clear();

         List<IGameplayTagSource> sources = new();
         foreach (IGameplayTagSource source in tag.Definition.GetAllSources())
         {
            if (source is IDeleteTagHandler)
               sources.Add(source);
         }

         if (sources.Count == 0)
            return;

         _ = new DeleteTagPanel(m_PanelHost, tag, sources, OnTagDeleted);
      }

      private void OnTagDeleted(GameplayTag tag)
      {
         if (m_IsContainer)
         {
            SetContainerTag(tag.Name, false);
         }
         else if (string.Equals(m_TagNameProperty?.stringValue, tag.Name, StringComparison.OrdinalIgnoreCase))
         {
            m_TagNameProperty.stringValue = null;
            TagPickerUi.ApplyChange(m_TagNameProperty, m_OnChanged);
         }

         BuildNodes();
         RebuildTree();
      }

      private static bool NodeMatchesSearch(TagNode node, string search)
      {
         if (string.IsNullOrEmpty(search))
            return true;

         if (node.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
            return true;

         if (!string.IsNullOrEmpty(node.SourceName) &&
             node.SourceName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
         {
            return true;
         }

         return false;
      }

      private bool NodeMatchesSearch(TagNode node)
      {
         return NodeMatchesSearch(node, m_SearchText);
      }

      private bool HasMatchingDescendant(TagNode node)
      {
         foreach (TagNode child in node.Children)
         {
            if (NodeMatchesSearch(child) || HasMatchingDescendant(child))
               return true;
         }

         return false;
      }

      private static bool IsTestTag(GameplayTag tag)
      {
         return tag.Name.StartsWith("Test.") || tag.Name.Equals("Test");
      }

      private static string GetSourceName(GameplayTag tag)
      {
         GameplayTagDefinition definition = tag.Definition;
         int count = definition.SourceCount;

         if (count == 0)
            return string.Empty;

         if (count == 1)
            return definition.GetSource(0).Name;

         return "(Multiple Sources)";
      }

      private static bool CanDeleteTag(GameplayTag tag)
      {
         foreach (IGameplayTagSource source in tag.Definition.GetAllSources())
         {
            if (source is IDeleteTagHandler)
               return true;
         }

         return false;
      }

      private static string GetTooltip(TagNode node)
      {
         if (string.IsNullOrEmpty(node.Tag.Description))
            return node.Name;

         return $"{node.Name}\n{node.Tag.Description}";
      }

      private static string GetSourceTooltip(GameplayTag tag)
      {
         StringBuilder builder = new();
         foreach (IGameplayTagSource source in tag.Definition.GetAllSources())
         {
            if (builder.Length > 0)
               builder.Append('\n');

            builder.Append(source.Name);
            if (source is not IDeleteTagHandler)
               builder.Append(" (Read-Only)");
         }

         return builder.ToString();
      }
   }
}
