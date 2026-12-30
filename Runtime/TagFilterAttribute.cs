using System;
using System.Collections.Generic;

namespace BandoWare.GameplayTags
{
   /// <summary>
   /// Restricts a <see cref="GameplayTag"/> or <see cref="GameplayTagContainer"/> picker to the given tag namespaces.
   /// Multiple filters can be provided separated by commas (for example, "A.B,C,D.Z").
   /// A filter matches the namespace itself and all of its descendants ("A.B" matches "A.B" and "A.B.*").
   /// </summary>
   [AttributeUsage(AttributeTargets.Field)]
   public sealed class TagFilterAttribute : Attribute
   {
      public string Filter { get; }

      public bool ExcludeSelf { get; set; }

      public bool excludeSelf
      {
         get => ExcludeSelf;
         set => ExcludeSelf = value;
      }

      private string[] m_Filters;

      public TagFilterAttribute(string filter, bool excludeSelf = false)
      {
         Filter = filter ?? string.Empty;
         ExcludeSelf = excludeSelf;
      }

      public string[] GetFilters()
      {
         if (m_Filters == null)
         {
            if (string.IsNullOrEmpty(Filter))
            {
               m_Filters = Array.Empty<string>();
            }
            else
            {
               string[] parts = Filter.Split(',');
               List<string> filters = new(parts.Length);

               foreach (string part in parts)
               {
                  string trimmed = part.Trim().TrimEnd('.');
                  if (trimmed.Length > 0)
                     filters.Add(trimmed);
               }

               m_Filters = filters.ToArray();
            }
         }

         return m_Filters;
      }

      public bool Matches(GameplayTag tag)
      {
         string[] filters = GetFilters();
         if (filters.Length == 0)
            return true;

         string name = tag.Name;

         foreach (string filter in filters)
         {
            if (name == filter)
               return !ExcludeSelf;

            if (name.Length > filter.Length &&
                name.StartsWith(filter, StringComparison.Ordinal) &&
                name[filter.Length] == '.')
            {
               return true;
            }
         }

         return false;
      }
   }
}
