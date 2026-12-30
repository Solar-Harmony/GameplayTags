using System;

namespace BandoWare.GameplayTags
{
   /// <summary>
   /// An attribute to define gameplay tags at the assembly level.
   /// </summary>
   /// <example>
   /// The <see cref="GameplayTagAttribute"/> can be used to annotate an assembly with gameplay tags.
   /// This is useful for categorizing and identifying various conditions and states in the game.
   /// 
   /// Example usage:
   /// <code>
   /// [assembly: GameplayTag("Character.Invincible", "Indicates that a character is invincible.")]
   /// [assembly: GameplayTag("Weapon.Reloading", "Indicates that a weapon is in the process of reloading.")]
   /// [assembly: GameplayTag("Interaction.Locked", "Indicates that an interaction is currently locked.")]
   /// </code>
   /// </example>
   [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
   public class GameplayTagAttribute(string tagName, string description = null, GameplayTagFlags flags = GameplayTagFlags.None)
      : Attribute
   {
      public string TagName { get; } = tagName;
      public string Description { get; } = description;
      public GameplayTagFlags Flags { get; } = flags;
   }
}